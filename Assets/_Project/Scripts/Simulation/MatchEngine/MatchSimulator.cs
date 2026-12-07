using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Tactics;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;

namespace CSManager.Simulation.MatchEngine
{
    /// <summary>
    /// Full round-by-round Counter-Strike match simulator.
    /// Produces a single MatchSimulationResult consumed by Instant, Live Commentary, and 2D Viewer modes.
    /// </summary>
    public static class MatchSimulator
    {
        public static MatchSimulationResult SimulateSeries(
            WorldState world,
            Team teamA,
            Team teamB,
            SeriesFormat format,
            GameDate date,
            IRandom rng,
            string matchId = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (teamA == null) throw new ArgumentNullException(nameof(teamA));
            if (teamB == null) throw new ArgumentNullException(nameof(teamB));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            EraRuleset rules = world.ActiveRuleset ?? HistoricalTimelineCatalog.CreateBase2012Ruleset();
            List<string> selectedMaps = MapVetoService.SelectMapsForSeries(teamA, teamB, rules.ActiveMapPool, format, rng);

            var result = new MatchSimulationResult
            {
                MatchId = string.IsNullOrEmpty(matchId) ? "mch_" + Guid.NewGuid().ToString("N").Substring(0, 12) : matchId,
                DateIso = date.ToIsoString(),
                Format = format,
                RoundsPerHalf = rules.RoundsPerHalf,
                TeamAId = teamA.Id,
                TeamAName = teamA.Name,
                TeamBId = teamB.Id,
                TeamBName = teamB.Name
            };

            int mapsToWin = ((int)format / 2) + 1;
            for (int m = 0; m < selectedMaps.Count; m++)
            {
                if (result.TeamAMapsWon >= mapsToWin || result.TeamBMapsWon >= mapsToWin)
                {
                    break;
                }

                MapMatchResult mapRes = SimulateMap(world, teamA, teamB, selectedMaps[m], rules, rng, date);
                result.Maps.Add(mapRes);

                if (string.Equals(mapRes.WinnerTeamId, teamA.Id, StringComparison.Ordinal))
                {
                    result.TeamAMapsWon++;
                }
                else
                {
                    result.TeamBMapsWon++;
                }
            }

            result.WinnerTeamId = result.TeamAMapsWon >= result.TeamBMapsWon ? teamA.Id : teamB.Id;
            return result;
        }

        public static MapMatchResult SimulateMap(
            WorldState world,
            Team teamA,
            Team teamB,
            string mapId,
            EraRuleset rules,
            IRandom rng,
            GameDate matchDate = default)
        {
            if (matchDate.Year <= 0 && world != null && !string.IsNullOrEmpty(world.CurrentDateIso))
            {
                GameDate.TryParse(world.CurrentDateIso, out matchDate);
            }
            MapGraph map = MapGraphCatalog.GetMap(mapId);
            List<MatchPlayerRuntime> playersA = BuildRuntimeRoster(world, teamA);
            List<MatchPlayerRuntime> playersB = BuildRuntimeRoster(world, teamB);

            var statsById = new Dictionary<string, PlayerMatchStats>(StringComparer.Ordinal);
            RegisterStats(statsById, playersA);
            RegisterStats(statsById, playersB);

            var ecoA = new TeamEconomyState { TeamId = teamA.Id };
            var ecoB = new TeamEconomyState { TeamId = teamB.Id };

            var mapResult = new MapMatchResult
            {
                MapId = map.MapId,
                MapDisplayName = map.DisplayName
            };

            float comfortA = MapVetoService.GetMapComfort(teamA, map.MapId);
            float comfortB = MapVetoService.GetMapComfort(teamB, map.MapId);

            // Team A starts T or CT based on coin/knife flip
            MatchSide teamAStartSide = rng.Chance(0.5) ? MatchSide.T : MatchSide.CT;
            MatchSide teamASide = teamAStartSide;

            int roundsPerHalf = rules.RoundsPerHalf; // 15 (MR15) or 12 (MR12)
            int otRoundsPerHalf = Math.Max(3, rules.OvertimeRoundsPerHalf);
            int targetToWinReg = roundsPerHalf + 1;

            int roundNumber = 0;
            bool isOvertime = false;
            int otNumber = 0;
            int otStartRound = roundsPerHalf * 2;

            RoundEconomyEngine.ResetForHalf(playersA, ecoA, RoundEconomyEngine.PistolStartMoney);
            RoundEconomyEngine.ResetForHalf(playersB, ecoB, RoundEconomyEngine.PistolStartMoney);

            while (true)
            {
                roundNumber++;

                // Check regulation halftime swap
                if (!isOvertime && roundNumber == roundsPerHalf + 1)
                {
                    teamASide = OppositeSide(teamASide);
                    RoundEconomyEngine.ResetForHalf(playersA, ecoA, RoundEconomyEngine.PistolStartMoney);
                    RoundEconomyEngine.ResetForHalf(playersB, ecoB, RoundEconomyEngine.PistolStartMoney);
                }

                // Check overtime entry or OT half transitions
                if (!isOvertime && mapResult.TeamAScore == roundsPerHalf && mapResult.TeamBScore == roundsPerHalf)
                {
                    isOvertime = true;
                    otNumber = 1;
                    mapResult.OvertimeCount = 1;
                    otStartRound = roundNumber;
                    teamASide = OppositeSide(teamASide);
                    RoundEconomyEngine.ResetForHalf(playersA, ecoA, RoundEconomyEngine.OvertimeStartMoney);
                    RoundEconomyEngine.ResetForHalf(playersB, ecoB, RoundEconomyEngine.OvertimeStartMoney);
                }
                else if (isOvertime)
                {
                    int roundInOt = roundNumber - otStartRound;
                    if (roundInOt > 0 && roundInOt % (otRoundsPerHalf * 2) == 0)
                    {
                        otNumber++;
                        mapResult.OvertimeCount = otNumber;
                        teamASide = OppositeSide(teamASide);
                        RoundEconomyEngine.ResetForHalf(playersA, ecoA, RoundEconomyEngine.OvertimeStartMoney);
                        RoundEconomyEngine.ResetForHalf(playersB, ecoB, RoundEconomyEngine.OvertimeStartMoney);
                    }
                    else if (roundInOt > 0 && roundInOt % otRoundsPerHalf == 0)
                    {
                        teamASide = OppositeSide(teamASide);
                        RoundEconomyEngine.ResetForHalf(playersA, ecoA, RoundEconomyEngine.OvertimeStartMoney);
                        RoundEconomyEngine.ResetForHalf(playersB, ecoB, RoundEconomyEngine.OvertimeStartMoney);
                    }
                }

                int halfNumber = !isOvertime
                    ? (roundNumber <= roundsPerHalf ? 1 : 2)
                    : 2 + otNumber;

                bool isPistolRound = !isOvertime && (roundNumber == 1 || roundNumber == roundsPerHalf + 1);
                bool isUrgentA = isOvertime || mapResult.TeamAScore == targetToWinReg - 1 || mapResult.TeamBScore == targetToWinReg - 1;
                bool isUrgentB = isUrgentA;

                RoundRecord round = SimulateSingleRound(
                    roundNumber,
                    halfNumber,
                    isOvertime,
                    isPistolRound,
                    isUrgentA,
                    isUrgentB,
                    map,
                    teamA,
                    teamB,
                    teamASide,
                    comfortA,
                    comfortB,
                    playersA,
                    playersB,
                    ecoA,
                    ecoB,
                    statsById,
                    rng);

                mapResult.Rounds.Add(round);

                if (string.Equals(round.WinnerTeamId, teamA.Id, StringComparison.Ordinal))
                {
                    mapResult.TeamAScore++;
                    if (halfNumber == 1) mapResult.TeamAHalf1++;
                    else if (halfNumber == 2) mapResult.TeamAHalf2++;
                }
                else
                {
                    mapResult.TeamBScore++;
                    if (halfNumber == 1) mapResult.TeamBHalf1++;
                    else if (halfNumber == 2) mapResult.TeamBHalf2++;
                }

                // Victory checks
                if (!isOvertime)
                {
                    if (mapResult.TeamAScore >= targetToWinReg || mapResult.TeamBScore >= targetToWinReg)
                    {
                        break;
                    }
                }
                else
                {
                    int otTarget = roundsPerHalf + otNumber * otRoundsPerHalf + 1;
                    if (mapResult.TeamAScore >= otTarget || mapResult.TeamBScore >= otTarget)
                    {
                        break;
                    }
                    // Safety cap to prevent hypothetical infinite OT loops
                    if (otNumber >= 12)
                    {
                        if (mapResult.TeamAScore != mapResult.TeamBScore) break;
                    }
                }
            }

            mapResult.WinnerTeamId = mapResult.TeamAScore > mapResult.TeamBScore ? teamA.Id : teamB.Id;

            foreach (PlayerMatchStats st in statsById.Values)
            {
                st.RoundsPlayed = mapResult.Rounds.Count;
                mapResult.PlayerStats.Add(st);
            }
            mapResult.PlayerStats.Sort((x, y) => y.Rating.CompareTo(x.Rating));

            ApplyPostMapPlayerImpact(playersA, playersB, statsById, teamA, teamB, mapResult, matchDate);
            return mapResult;
        }

        private static RoundRecord SimulateSingleRound(
            int roundNumber,
            int halfNumber,
            bool isOvertime,
            bool isPistolRound,
            bool isUrgentA,
            bool isUrgentB,
            MapGraph map,
            Team teamA,
            Team teamB,
            MatchSide teamASide,
            float comfortA,
            float comfortB,
            List<MatchPlayerRuntime> playersA,
            List<MatchPlayerRuntime> playersB,
            TeamEconomyState ecoA,
            TeamEconomyState ecoB,
            Dictionary<string, PlayerMatchStats> statsById,
            IRandom rng)
        {
            MatchSide teamBSide = OppositeSide(teamASide);
            MapTacticConfig tacticA = FindMapTactic(teamA, map.MapId);
            MapTacticConfig tacticB = FindMapTactic(teamB, map.MapId);

            RoundBuyType buyA = RoundEconomyEngine.ExecuteBuyPhase(playersA, teamASide, isPistolRound, isUrgentA, out int startMoneyA, out int equipA, tacticA != null ? tacticA.EconomyStyle : EconomyDirective.Standard);
            RoundBuyType buyB = RoundEconomyEngine.ExecuteBuyPhase(playersB, teamBSide, isPistolRound, isUrgentB, out int startMoneyB, out int equipB, tacticB != null ? tacticB.EconomyStyle : EconomyDirective.Standard);

            List<MatchPlayerRuntime> tPlayers = teamASide == MatchSide.T ? playersA : playersB;
            List<MatchPlayerRuntime> ctPlayers = teamASide == MatchSide.CT ? playersA : playersB;
            Team tTeam = teamASide == MatchSide.T ? teamA : teamB;
            Team ctTeam = teamASide == MatchSide.CT ? teamA : teamB;
            TeamEconomyState tEco = teamASide == MatchSide.T ? ecoA : ecoB;
            TeamEconomyState ctEco = teamASide == MatchSide.CT ? ecoA : ecoB;
            RoundBuyType tBuy = teamASide == MatchSide.T ? buyA : buyB;
            RoundBuyType ctBuy = teamASide == MatchSide.CT ? buyA : buyB;
            float tComfort = teamASide == MatchSide.T ? comfortA : comfortB;
            float ctComfort = teamASide == MatchSide.CT ? comfortA : comfortB;
            MapTacticConfig tTactic = teamASide == MatchSide.T ? tacticA : tacticB;
            MapTacticConfig ctTactic = teamASide == MatchSide.CT ? tacticA : tacticB;

            MapZoneNode tSpawn = map.FindByKind(MapZoneKind.TSpawn);
            MapZoneNode ctSpawn = map.FindByKind(MapZoneKind.CTSpawn);
            ResetPlayersForRound(tPlayers, tSpawn.Id);
            ResetPlayersForRound(ctPlayers, ctSpawn.Id);

            TacticalCallT callT = PickTacticalCallT(tTactic, isPistolRound, tBuy, tEco, rng);
            TacticalCallCT callCT = PickTacticalCallCT(ctTactic, isPistolRound, ctBuy, ctEco, rng);

            var round = new RoundRecord
            {
                RoundNumber = roundNumber,
                HalfNumber = halfNumber,
                IsOvertime = isOvertime,
                TeamASide = teamASide,
                TeamABuy = buyA,
                TeamBBuy = buyB,
                TeamAStartMoney = startMoneyA,
                TeamBStartMoney = startMoneyB,
                TeamAEquipValue = equipA,
                TeamBEquipValue = equipB,
                CallT = callT,
                CallCT = callCT
            };

            round.Events.Add(new MatchEvent
            {
                RoundNumber = roundNumber,
                RoundSecondsElapsed = 0f,
                EventType = MatchEventType.RoundStart,
                ZoneId = tSpawn.Id,
                X = tSpawn.X,
                Y = tSpawn.Y,
                Description = $"Round {roundNumber} begins ({teamA.Tag}: {teamASide}/{buyA} vs {teamB.Tag}: {teamBSide}/{buyB})."
            });

            round.Events.Add(new MatchEvent
            {
                RoundNumber = roundNumber,
                RoundSecondsElapsed = 1f,
                EventType = MatchEventType.TacticalCall,
                ActorTeamId = tTeam.Id,
                ZoneId = tSpawn.Id,
                X = tSpawn.X,
                Y = tSpawn.Y,
                Description = $"{tTeam.Tag} (T) calls {callT}; {ctTeam.Tag} (CT) sets up {callCT}."
            });

            // Opening setup & zone assignments + assign T bomb carrier
            string bombCarrierId = PickBombCarrierId(tPlayers);
            AssignOpeningZones(tPlayers, ctPlayers, map, callT, callCT, round, bombCarrierId, rng);

            // Utility throw phase (12..25s)
            float clock = rng.Range(12f, 20f);
            SimulateUtilityPhase(tPlayers, ctPlayers, map, round, clock, bombCarrierId, rng);

            // Track clutch eligibility & round flow
            bool firstKillLogged = false;
            bool bombPlanted = false;
            string bombSiteZoneId = null;
            float bombPlantTime = 0f;
            string lastClutchCandidateId = null;
            int clutchStartOpponents = 0;

            // Main round skirmish loop
            int stepGuard = 0;
            while (CountAlive(tPlayers) > 0 && CountAlive(ctPlayers) > 0 && stepGuard < 24)
            {
                stepGuard++;
                clock += rng.Range(4.5f, 11.5f);

                if (!bombPlanted && clock >= 112f)
                {
                    break; // Time expired
                }

                if (bombPlanted && clock - bombPlantTime >= 40f)
                {
                    break; // Bomb exploded
                }

                // T side plants bomb if at a site (or pushes into site after getting opening picks)
                if (!bombPlanted && ShouldPlantBomb(tPlayers, ctPlayers, map, clock, callT, rng))
                {
                    MapZoneNode targetSite = PickTargetSite(map, callT, rng);
                    MatchPlayerRuntime planter = FindAliveById(tPlayers, bombCarrierId) ?? PickAlivePlayer(tPlayers, rng);
                    EmitPathMoves(map, planter, targetSite, MatchSide.T, round, clock - 2.2f, 0.7f, hasBomb: true, description: "pushes to plant");
                    planter.CurrentZoneId = targetSite.Id;
                    bombPlanted = true;
                    bombCarrierId = null;
                    bombSiteZoneId = targetSite.Id;
                    bombPlantTime = clock;
                    round.BombSiteZoneId = targetSite.Id;

                    round.Events.Add(new MatchEvent
                    {
                        RoundNumber = roundNumber,
                        RoundSecondsElapsed = clock,
                        EventType = MatchEventType.BombPlanted,
                        ActorPlayerId = planter.Player.Id,
                        ActorName = planter.Player.Nickname,
                        ActorTeamId = tTeam.Id,
                        ActorHp = planter.Health,
                        WeaponName = RoundEconomyEngine.GetWeaponDisplayName(planter.Weapon, MatchSide.T),
                        ZoneId = targetSite.Id,
                        X = targetSite.X,
                        Y = targetSite.Y,
                        Description = $"{planter.Player.Nickname} plants the bomb on {targetSite.DisplayName}!"
                    });

                    // Remaining alive players converge on the bomb site for post-plant / retake
                    MoveAliveToZone(tPlayers, MatchSide.T, map, targetSite, round, clock + 1f, null);
                    MoveAliveToZone(ctPlayers, MatchSide.CT, map, targetSite, round, clock + 2f, null);
                    continue;
                }

                // Engagement between an alive T and alive CT
                MatchPlayerRuntime tFighter = PickActiveFighter(tPlayers, rng);
                MatchPlayerRuntime ctFighter = PickActiveFighter(ctPlayers, rng);
                MapZoneNode duelZone = ResolveDuelZone(map, tFighter, ctFighter, bombPlanted ? bombSiteZoneId : null);

                float tSynergyMod = (tTeam.TeamSynergy - 50f) * 0.0018f + (tComfort - 60f) * 0.0015f;
                float ctSynergyMod = (ctTeam.TeamSynergy - 50f) * 0.0018f + (ctComfort - 60f) * 0.0015f + (map.CtBias - 0.50f) * 0.25f;

                bool isOpeningDuel = !firstKillLogged;
                double tWinProb = ComputeDuelWinProbability(
                    map,
                    tFighter,
                    ctFighter,
                    duelZone,
                    isOpeningDuel,
                    bombPlanted,
                    tSynergyMod - ctSynergyMod);

                bool tWonDuel = rng.Chance(tWinProb);
                MatchPlayerRuntime killer = tWonDuel ? tFighter : ctFighter;
                MatchPlayerRuntime victim = tWonDuel ? ctFighter : tFighter;
                MatchSide killerSide = tWonDuel ? MatchSide.T : MatchSide.CT;

                RegisterKillEvent(
                    map,
                    round,
                    clock,
                    killer,
                    victim,
                    killerSide,
                    duelZone,
                    isOpeningDuel,
                    tWonDuel ? tPlayers : ctPlayers,
                    bombCarrierId,
                    statsById,
                    rng);

                if (victim.Player.Id == bombCarrierId)
                {
                    MatchPlayerRuntime nextCarrier = PickAlivePlayer(tPlayers, rng);
                    bombCarrierId = nextCarrier != null && nextCarrier.Alive ? nextCarrier.Player.Id : null;
                }

                firstKillLogged = true;

                // Trade kill check by victim's teammate
                List<MatchPlayerRuntime> victimMates = tWonDuel ? ctPlayers : tPlayers;
                MatchPlayerRuntime trader = FindPotentialTrader(victimMates, killer, rng);
                if (trader != null && killer.Alive)
                {
                    float tradeClock = clock + rng.Range(1.0f, 2.5f);
                    double tradeProb = 0.42 + (trader.Player.Gameplay.Trading / 100.0) * 0.30;
                    if (killer.Weapon == WeaponTier.SniperAwp) tradeProb += 0.08; // AWP bolt delay
                    if (rng.Chance(tradeProb))
                    {
                        RegisterKillEvent(
                            map,
                            round,
                            tradeClock,
                            trader,
                            killer,
                            OppositeSide(killerSide),
                            duelZone,
                            isOpeningDuel: false,
                            victimMates,
                            bombCarrierId,
                            statsById,
                            rng);
                        trader.AssistedOrTradedThisRound = true;
                        statsById[victim.Player.Id].KastRounds++; // Traded counts toward KAST
                        if (killer.Player.Id == bombCarrierId)
                        {
                            MatchPlayerRuntime nextCarrier = PickAlivePlayer(tPlayers, rng);
                            bombCarrierId = nextCarrier != null && nextCarrier.Alive ? nextCarrier.Player.Id : null;
                        }
                    }
                }

                // Track 1vX clutch candidate
                int aliveT = CountAlive(tPlayers);
                int aliveCT = CountAlive(ctPlayers);
                if (lastClutchCandidateId == null)
                {
                    if (aliveT == 1 && aliveCT >= 1)
                    {
                        lastClutchCandidateId = PickAlivePlayer(tPlayers, rng).Player.Id;
                        clutchStartOpponents = aliveCT;
                    }
                    else if (aliveCT == 1 && aliveT >= 1)
                    {
                        lastClutchCandidateId = PickAlivePlayer(ctPlayers, rng).Player.Id;
                        clutchStartOpponents = aliveT;
                    }
                }
            }

            // Resolve round outcome
            int finalT = CountAlive(tPlayers);
            int finalCT = CountAlive(ctPlayers);
            RoundEndReason endReason;
            MatchSide winnerSide;

            if (bombPlanted)
            {
                if (finalT > 0 && finalCT == 0)
                {
                    winnerSide = MatchSide.T;
                    endReason = RoundEndReason.EliminationCT;
                }
                else if (finalCT > 0 && finalT == 0)
                {
                    float timeLeft = 40f - (clock - bombPlantTime);
                    float defuseNeeded = HasAliveDefuseKit(ctPlayers) ? 5f : 10f;
                    if (timeLeft >= defuseNeeded)
                    {
                        winnerSide = MatchSide.CT;
                        endReason = RoundEndReason.BombDefused;
                        MatchPlayerRuntime defuser = PickAlivePlayer(ctPlayers, rng);
                        MapZoneNode siteNode = map.FindZone(bombSiteZoneId);
                        round.Events.Add(new MatchEvent
                        {
                            RoundNumber = roundNumber,
                            RoundSecondsElapsed = clock + defuseNeeded,
                            EventType = MatchEventType.BombDefused,
                            ActorPlayerId = defuser.Player.Id,
                            ActorName = defuser.Player.Nickname,
                            ActorTeamId = ctTeam.Id,
                            ZoneId = siteNode.Id,
                            X = siteNode.X,
                            Y = siteNode.Y,
                            Description = $"{defuser.Player.Nickname} defuses the bomb on {siteNode.DisplayName}!"
                        });
                    }
                    else
                    {
                        winnerSide = MatchSide.T;
                        endReason = RoundEndReason.BombExploded;
                    }
                }
                else
                {
                    winnerSide = MatchSide.T;
                    endReason = RoundEndReason.BombExploded;
                }
            }
            else
            {
                if (finalCT == 0)
                {
                    winnerSide = MatchSide.T;
                    endReason = RoundEndReason.EliminationCT;
                }
                else if (finalT == 0)
                {
                    winnerSide = MatchSide.CT;
                    endReason = RoundEndReason.EliminationT;
                }
                else
                {
                    winnerSide = MatchSide.CT;
                    endReason = RoundEndReason.TimeExpired;
                }
            }

            if (endReason == RoundEndReason.BombExploded)
            {
                MapZoneNode siteNode = map.FindZone(bombSiteZoneId);
                round.Events.Add(new MatchEvent
                {
                    RoundNumber = roundNumber,
                    RoundSecondsElapsed = bombPlantTime + 40f,
                    EventType = MatchEventType.BombExploded,
                    ActorTeamId = tTeam.Id,
                    ZoneId = siteNode.Id,
                    X = siteNode.X,
                    Y = siteNode.Y,
                    Description = $"Bomb detonates on {siteNode.DisplayName}!"
                });
            }

            Team winnerTeam = winnerSide == MatchSide.T ? tTeam : ctTeam;
            round.WinnerTeamId = winnerTeam.Id;
            round.WinnerSide = winnerSide;
            round.EndReason = endReason;

            // Update KAST, MultiKills, Clutches
            List<MatchPlayerRuntime> winners = winnerSide == MatchSide.T ? tPlayers : ctPlayers;
            List<MatchPlayerRuntime> losers = winnerSide == MatchSide.T ? ctPlayers : tPlayers;
            AwardRoundStatsAndSurvival(playersA, playersB, lastClutchCandidateId, clutchStartOpponents, winnerSide, tPlayers, ctPlayers, statsById);

            RoundEconomyEngine.AwardRoundEndCash(
                winners,
                winnerSide == MatchSide.T ? tEco : ctEco,
                losers,
                winnerSide == MatchSide.T ? ctEco : tEco,
                endReason,
                OppositeSide(winnerSide),
                bombPlanted);

            round.Events.Add(new MatchEvent
            {
                RoundNumber = roundNumber,
                RoundSecondsElapsed = clock + 1f,
                EventType = MatchEventType.RoundEnd,
                ActorTeamId = winnerTeam.Id,
                Description = $"{winnerTeam.Tag} wins Round {roundNumber} ({endReason})."
            });

            round.Events.Sort((a, b) => a.RoundSecondsElapsed.CompareTo(b.RoundSecondsElapsed));
            return round;
        }

        private static double ComputeDuelWinProbability(
            MapGraph map,
            MatchPlayerRuntime t,
            MatchPlayerRuntime ct,
            MapZoneNode zone,
            bool isOpeningDuel,
            bool bombPlanted,
            float teamTilt)
        {
            MapZoneNode tZone = map?.FindZone(t.CurrentZoneId) ?? zone;
            MapZoneNode ctZone = map?.FindZone(ct.CurrentZoneId) ?? zone;
            float elevDelta = (tZone != null ? tZone.Elevation : 0f) - (ctZone != null ? ctZone.Elevation : 0f);

            double scoreT = ScoreCombatant(t, MatchSide.T, zone, isOpeningDuel, bombPlanted) + elevDelta * 2.2;
            double scoreCT = ScoreCombatant(ct, MatchSide.CT, zone, isOpeningDuel, bombPlanted) - elevDelta * 2.2;

            double diff = (scoreT - scoreCT) * 0.045 + teamTilt;
            double prob = 1.0 / (1.0 + Math.Exp(-diff));
            return Math.Max(0.12, Math.Min(0.88, prob));
        }

        private static double ScoreCombatant(
            MatchPlayerRuntime fighter,
            MatchSide side,
            MapZoneNode zone,
            bool isOpeningDuel,
            bool bombPlanted)
        {
            Player p = fighter.Player;
            PlayerGameplayAttributes g = p.Gameplay;
            PlayerMentalAttributes m = p.Mental;

            double skill =
                g.Aim * 0.28 +
                g.Reflexes * 0.22 +
                g.CrosshairPlacement * 0.20 +
                g.Positioning * 0.16 +
                g.Movement * 0.14;

            if (isOpeningDuel)
            {
                skill = skill * 0.78 + g.EntryFragging * 0.22;
            }

            if (bombPlanted)
            {
                skill = skill * 0.80 + (g.Clutch * 0.12 + m.StressResistance * 0.08);
            }

            double formMod = (p.CurrentForm - 50f) * 0.10;
            double fatiguePenalty = p.Fatigue * 0.09;
            double healthFactor = fighter.Health < 100 ? -(100 - fighter.Health) * 0.10 : 0.0;
            double blindPenalty = fighter.BlindSecondsRemaining > 0f ? -14.0 : 0.0;

            double weaponPower;
            switch (fighter.Weapon)
            {
                case WeaponTier.SniperAwp:
                    weaponPower = 15.0 + zone.SniperSightlineWeight * 7.5;
                    break;
                case WeaponTier.MainRifle:
                    weaponPower = 12.0;
                    break;
                case WeaponTier.ForceRifle:
                    weaponPower = 7.0;
                    break;
                case WeaponTier.LightSmg:
                    weaponPower = 4.5;
                    break;
                default:
                    weaponPower = 0.0;
                    break;
            }

            double armorBonus = fighter.HasArmor ? (fighter.HasHelmet ? 4.5 : 3.0) : 0.0;
            double defenderCover = side == MatchSide.CT || bombPlanted ? zone.CoverBonus * 25.0 : 0.0;

            return skill + formMod - fatiguePenalty + healthFactor + blindPenalty + weaponPower + armorBonus + defenderCover;
        }

        private static void RegisterKillEvent(
            MapGraph map,
            RoundRecord round,
            float clock,
            MatchPlayerRuntime killer,
            MatchPlayerRuntime victim,
            MatchSide killerSide,
            MapZoneNode zone,
            bool isOpeningDuel,
            List<MatchPlayerRuntime> killerTeam,
            string bombCarrierId,
            Dictionary<string, PlayerMatchStats> statsById,
            IRandom rng)
        {
            victim.Alive = false;
            int damageDealt = victim.Health;
            victim.Health = 0;

            // Partial damage dealt by victim before dying
            if (killer.Alive && rng.Chance(0.55))
            {
                int chip = rng.Range(14, 58);
                killer.Health = Math.Max(8, killer.Health - chip);
                statsById[victim.Player.Id].TotalDamage += chip;
            }

            bool isHeadshot = killer.Weapon != WeaponTier.SniperAwp && rng.Chance(0.32 + killer.Player.Gameplay.CrosshairPlacement * 0.003);
            bool flashAssisted = victim.BlindSecondsRemaining > 0f;
            bool throughSmoke = rng.Chance(0.08);
            string weaponName = RoundEconomyEngine.GetWeaponDisplayName(killer.Weapon, killerSide);

            killer.KillsThisRound++;
            killer.Money = Math.Min(RoundEconomyEngine.MaxMoney, killer.Money + RoundEconomyEngine.GetKillReward(killer.Weapon));

            PlayerMatchStats killerStats = statsById[killer.Player.Id];
            PlayerMatchStats victimStats = statsById[victim.Player.Id];
            killerStats.Kills++;
            if (isHeadshot) killerStats.Headshots++;
            killerStats.TotalDamage += damageDealt;
            victimStats.Deaths++;

            if (isOpeningDuel)
            {
                killerStats.FirstKills++;
                victimStats.FirstDeaths++;
            }

            // Optional assist from teammate in zone
            for (int i = 0; i < killerTeam.Count; i++)
            {
                MatchPlayerRuntime mate = killerTeam[i];
                if (mate.Alive && mate.Player.Id != killer.Player.Id && (flashAssisted || rng.Chance(0.22)))
                {
                    statsById[mate.Player.Id].Assists++;
                    mate.AssistedOrTradedThisRound = true;
                    break;
                }
            }

            MapZoneNode killerZone = map != null ? map.FindZone(killer.CurrentZoneId) : zone;
            round.Events.Add(new MatchEvent
            {
                RoundNumber = round.RoundNumber,
                RoundSecondsElapsed = clock,
                EventType = MatchEventType.Kill,
                ActorPlayerId = killer.Player.Id,
                ActorName = killer.Player.Nickname,
                ActorTeamId = killer.TeamId,
                ActorHp = killer.Health,
                HasBomb = killer.Player.Id == bombCarrierId,
                TargetPlayerId = victim.Player.Id,
                TargetName = victim.Player.Nickname,
                ZoneId = zone.Id,
                FromX = killerZone != null ? killerZone.X : zone.X,
                FromY = killerZone != null ? killerZone.Y : zone.Y,
                HasFrom = true,
                X = Clamp01(zone.X + rng.Range(-0.035f, 0.035f)),
                Y = Clamp01(zone.Y + rng.Range(-0.035f, 0.035f)),
                WeaponName = weaponName,
                IsHeadshot = isHeadshot,
                ThroughSmoke = throughSmoke,
                FlashAssisted = flashAssisted,
                Description = $"{killer.Player.Nickname} killed {victim.Player.Nickname} with {weaponName}" +
                              (isHeadshot ? " (HS)" : "") +
                              $" at {zone.DisplayName}."
            });
        }

        private static void AssignOpeningZones(
            List<MatchPlayerRuntime> tPlayers,
            List<MatchPlayerRuntime> ctPlayers,
            MapGraph map,
            TacticalCallT callT,
            TacticalCallCT callCT,
            RoundRecord round,
            string bombCarrierId,
            IRandom rng)
        {
            IReadOnlyList<MapZoneNode> mids = map.FindAllByKind(MapZoneKind.Mid);
            IReadOnlyList<MapZoneNode> appAs = map.FindAllByKind(MapZoneKind.ApproachA);
            IReadOnlyList<MapZoneNode> appBs = map.FindAllByKind(MapZoneKind.ApproachB);
            IReadOnlyList<MapZoneNode> siteAs = map.FindAllByKind(MapZoneKind.SiteA);
            IReadOnlyList<MapZoneNode> siteBs = map.FindAllByKind(MapZoneKind.SiteB);
            IReadOnlyList<MapZoneNode> conns = map.FindAllByKind(MapZoneKind.Connector);

            MapZoneNode PickFrom(IReadOnlyList<MapZoneNode> list, MapZoneKind fallbackKind, int idx)
            {
                if (list != null && list.Count > 0) return list[Math.Abs(idx) % list.Count];
                return map.FindByKind(fallbackKind);
            }

            for (int i = 0; i < tPlayers.Count; i++)
            {
                MatchPlayerRuntime p = tPlayers[i];
                MapZoneNode dest;
                if (callT == TacticalCallT.FastExecuteA) dest = PickFrom(appAs, MapZoneKind.ApproachA, i);
                else if (callT == TacticalCallT.FastExecuteB) dest = PickFrom(appBs, MapZoneKind.ApproachB, i);
                else if (p.AssignedRole == PlayerRole.Lurker) dest = rng.Chance(0.5) ? PickFrom(appBs, MapZoneKind.ApproachB, i) : PickFrom(appAs, MapZoneKind.ApproachA, i);
                else if (p.AssignedRole == PlayerRole.AWPer) dest = PickFrom(mids, MapZoneKind.Mid, i);
                else dest = i % 2 == 0 ? PickFrom(appAs, MapZoneKind.ApproachA, i) : (i % 3 == 0 ? PickFrom(appBs, MapZoneKind.ApproachB, i) : PickFrom(mids, MapZoneKind.Mid, i));

                float startSec = rng.Range(2.0f, 4.5f);
                float stepDur = rng.Range(1.6f, 2.4f);
                EmitPathMoves(map, p, dest, MatchSide.T, round, startSec, stepDur, p.Player.Id == bombCarrierId, $"moves toward {dest.DisplayName}");
                p.CurrentZoneId = dest.Id;
            }

            for (int i = 0; i < ctPlayers.Count; i++)
            {
                MatchPlayerRuntime p = ctPlayers[i];
                MapZoneNode dest;
                if (callCT == TacticalCallCT.StackASite) dest = i < 3 ? PickFrom(siteAs, MapZoneKind.SiteA, i) : (i == 3 ? PickFrom(conns, MapZoneKind.Connector, i) : PickFrom(siteBs, MapZoneKind.SiteB, i));
                else if (callCT == TacticalCallCT.StackBSite) dest = i < 3 ? PickFrom(siteBs, MapZoneKind.SiteB, i) : (i == 3 ? PickFrom(conns, MapZoneKind.Connector, i) : PickFrom(siteAs, MapZoneKind.SiteA, i));
                else if (callCT == TacticalCallCT.AggressiveMid && i < 2) dest = PickFrom(mids, MapZoneKind.Mid, i);
                else dest = i < 2 ? PickFrom(siteAs, MapZoneKind.SiteA, i) : (i < 4 ? PickFrom(siteBs, MapZoneKind.SiteB, i) : PickFrom(conns, MapZoneKind.Connector, i));

                float startSec = rng.Range(1.8f, 3.8f);
                float stepDur = rng.Range(1.5f, 2.2f);
                EmitPathMoves(map, p, dest, MatchSide.CT, round, startSec, stepDur, hasBomb: false, $"sets up at {dest.DisplayName}");
                p.CurrentZoneId = dest.Id;
            }
        }

        private static void SimulateUtilityPhase(
            List<MatchPlayerRuntime> tPlayers,
            List<MatchPlayerRuntime> ctPlayers,
            MapGraph map,
            RoundRecord round,
            float clock,
            string bombCarrierId,
            IRandom rng)
        {
            void ThrowSideUtility(List<MatchPlayerRuntime> throwers, List<MatchPlayerRuntime> opponents, MatchSide side, float baseClock)
            {
                string[] grenades = side == MatchSide.CT
                    ? new[] { "Smoke", "Incendiary", "Flashbang", "HE Grenade" }
                    : new[] { "Smoke", "Molotov", "Flashbang", "HE Grenade" };

                for (int i = 0; i < throwers.Count; i++)
                {
                    MatchPlayerRuntime p = throwers[i];
                    if (p.UtilityCharges <= 0 || !rng.Chance(0.45 + p.Player.Gameplay.UtilityUsage * 0.004)) continue;

                    p.UtilityCharges--;
                    MapZoneNode fromZone = map.FindZone(p.CurrentZoneId);
                    MapZoneNode targetZone = fromZone;
                    if (fromZone != null && fromZone.ConnectedZoneIds.Count > 0)
                    {
                        string adjId = fromZone.ConnectedZoneIds[rng.NextInt(fromZone.ConnectedZoneIds.Count)];
                        targetZone = map.FindZone(adjId) ?? fromZone;
                    }

                    string nade = grenades[rng.NextInt(grenades.Length)];
                    if (nade == "Flashbang" && opponents.Count > 0 && rng.Chance(0.32 + p.Player.Gameplay.UtilityUsage * 0.003))
                    {
                        opponents[rng.NextInt(opponents.Count)].BlindSecondsRemaining = 2.0f;
                    }

                    round.Events.Add(new MatchEvent
                    {
                        RoundNumber = round.RoundNumber,
                        RoundSecondsElapsed = baseClock + i * 0.7f,
                        EventType = MatchEventType.UtilityThrown,
                        ActorPlayerId = p.Player.Id,
                        ActorName = p.Player.Nickname,
                        ActorTeamId = p.TeamId,
                        ActorHp = p.Health,
                        HasBomb = p.Player.Id == bombCarrierId,
                        WeaponName = nade,
                        ZoneId = targetZone.Id,
                        FromX = fromZone != null ? fromZone.X : targetZone.X,
                        FromY = fromZone != null ? fromZone.Y : targetZone.Y,
                        HasFrom = true,
                        X = Clamp01(targetZone.X + rng.Range(-0.025f, 0.025f)),
                        Y = Clamp01(targetZone.Y + rng.Range(-0.025f, 0.025f)),
                        Description = $"{p.Player.Nickname} throws {nade} toward {targetZone.DisplayName}."
                    });
                }
            }

            ThrowSideUtility(tPlayers, ctPlayers, MatchSide.T, clock);
            ThrowSideUtility(ctPlayers, tPlayers, MatchSide.CT, clock + 1.2f);
        }

        private static void AwardRoundStatsAndSurvival(
            List<MatchPlayerRuntime> playersA,
            List<MatchPlayerRuntime> playersB,
            string clutchCandidateId,
            int clutchOpponents,
            MatchSide winnerSide,
            List<MatchPlayerRuntime> tPlayers,
            List<MatchPlayerRuntime> ctPlayers,
            Dictionary<string, PlayerMatchStats> statsById)
        {
            List<MatchPlayerRuntime> winningRoster = winnerSide == MatchSide.T ? tPlayers : ctPlayers;
            if (!string.IsNullOrEmpty(clutchCandidateId) && clutchOpponents >= 1)
            {
                MatchPlayerRuntime clutchWinner = winningRoster.Find(x => x.Alive && x.Player.Id == clutchCandidateId);
                if (clutchWinner != null)
                {
                    statsById[clutchCandidateId].ClutchesWon++;
                }
            }

            void FinalizeRoster(List<MatchPlayerRuntime> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    MatchPlayerRuntime p = list[i];
                    PlayerMatchStats st = statsById[p.Player.Id];
                    if (p.KillsThisRound >= 2) st.MultiKillRounds++;
                    if (p.KillsThisRound > 0 || p.AssistedOrTradedThisRound || p.Alive)
                    {
                        st.KastRounds++;
                    }
                }
            }

            FinalizeRoster(playersA);
            FinalizeRoster(playersB);
        }

        private static void ApplyPostMapPlayerImpact(
            List<MatchPlayerRuntime> playersA,
            List<MatchPlayerRuntime> playersB,
            Dictionary<string, PlayerMatchStats> statsById,
            Team teamA,
            Team teamB,
            MapMatchResult mapResult,
            GameDate matchDate)
        {
            string winnerTeamId = mapResult.WinnerTeamId;
            string dateIso = matchDate.Year > 0 ? matchDate.ToIsoString() : string.Empty;

            void UpdateGroup(List<MatchPlayerRuntime> list, Team ownTeam, Team oppTeam, int ownScore, int oppScore)
            {
                string scoreStr = $"{ownScore}:{oppScore}";
                bool won = ownTeam != null && string.Equals(ownTeam.Id, winnerTeamId, StringComparison.Ordinal);

                for (int i = 0; i < list.Count; i++)
                {
                    Player p = list[i].Player;
                    PlayerMatchStats st = statsById[p.Id];
                    p.Fatigue = Math.Min(100f, p.Fatigue + 5.5f);

                    float ratingDelta = (st.Rating - 1.0f) * 8.0f + (won ? 2.0f : -1.5f);
                    p.CurrentForm = Math.Max(15f, Math.Min(99f, p.CurrentForm + ratingDelta));

                    if (p.CareerHistory != null && p.CareerHistory.Count > 0)
                    {
                        CareerHistoryEntry latest = p.CareerHistory[p.CareerHistory.Count - 1];
                        int prevMaps = latest.MapsPlayed;
                        latest.MapsPlayed = prevMaps + 1;
                        latest.AverageRating = (latest.AverageRating * prevMaps + st.Rating) / latest.MapsPlayed;
                    }

                    if (p.CareerStats == null) p.CareerStats = new PlayerCareerStats();
                    p.CareerStats.MapsPlayed++;
                    p.CareerStats.RoundsPlayed += st.RoundsPlayed;
                    p.CareerStats.Kills += st.Kills;
                    p.CareerStats.Deaths += st.Deaths;
                    p.CareerStats.Assists += st.Assists;
                    p.CareerStats.Headshots += st.Headshots;
                    p.CareerStats.TotalDamage += st.TotalDamage;
                    p.CareerStats.KastRounds += st.KastRounds;
                    p.CareerStats.ClutchesWon += st.ClutchesWon;
                    p.CareerStats.OpeningKills += st.FirstKills;
                    p.CareerStats.OpeningDeaths += st.FirstDeaths;
                    p.CareerStats.MultiKillRounds += st.MultiKillRounds;
                    p.CareerStats.RatingSum += st.Rating;

                    if (p.RecentMatches == null) p.RecentMatches = new List<PlayerRecentMatchEntry>();
                    p.RecentMatches.Insert(0, new PlayerRecentMatchEntry
                    {
                        DateIso = dateIso,
                        OpponentTag = oppTeam != null ? oppTeam.Tag : "?",
                        MapName = mapResult.MapDisplayName,
                        ScoreSummary = scoreStr,
                        Kills = st.Kills,
                        Deaths = st.Deaths,
                        Assists = st.Assists,
                        Adr = st.Adr,
                        Rating = st.Rating,
                        Won = won
                    });
                    if (p.RecentMatches.Count > 15)
                    {
                        p.RecentMatches.RemoveRange(15, p.RecentMatches.Count - 15);
                    }
                }
            }

            UpdateGroup(playersA, teamA, teamB, mapResult.TeamAScore, mapResult.TeamBScore);
            UpdateGroup(playersB, teamB, teamA, mapResult.TeamBScore, mapResult.TeamAScore);
        }

        private static List<MatchPlayerRuntime> BuildRuntimeRoster(WorldState world, Team team)
        {
            var result = new List<MatchPlayerRuntime>(5);
            for (int i = 0; i < team.StarterSlots.Count; i++)
            {
                TeamRoleSlot slot = team.StarterSlots[i];
                Player p = world.Players.Find(x => string.Equals(x.Id, slot.PlayerId, StringComparison.Ordinal));
                if (p != null)
                {
                    result.Add(new MatchPlayerRuntime
                    {
                        Player = p,
                        AssignedRole = slot.AssignedRole,
                        TeamId = team.Id
                    });
                }
            }
            return result;
        }

        private static void RegisterStats(Dictionary<string, PlayerMatchStats> dict, List<MatchPlayerRuntime> roster)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                MatchPlayerRuntime r = roster[i];
                dict[r.Player.Id] = new PlayerMatchStats
                {
                    PlayerId = r.Player.Id,
                    PlayerNickname = r.Player.Nickname,
                    TeamId = r.TeamId,
                    AssignedRole = r.AssignedRole.ToString()
                };
            }
        }

        private static void ResetPlayersForRound(List<MatchPlayerRuntime> roster, string spawnZoneId)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                MatchPlayerRuntime p = roster[i];
                if (!p.Alive)
                {
                    p.Weapon = WeaponTier.Pistol;
                    p.HasArmor = false;
                    p.HasHelmet = false;
                    p.HasDefuseKit = false;
                    p.UtilityCharges = 0;
                }

                p.Alive = true;
                p.Health = 100;
                p.BlindSecondsRemaining = 0f;
                p.CurrentZoneId = spawnZoneId;
                p.KillsThisRound = 0;
                p.AssistedOrTradedThisRound = false;
            }
        }

        private static MapTacticConfig FindMapTactic(Team team, string mapId)
        {
            if (team?.Tactics?.MapConfigs == null) return null;
            for (int i = 0; i < team.Tactics.MapConfigs.Count; i++)
            {
                if (team.Tactics.MapConfigs[i].MapId == mapId) return team.Tactics.MapConfigs[i];
            }
            return null;
        }

        private static TacticalCallT PickTacticalCallT(MapTacticConfig tactic, bool isPistolRound, RoundBuyType buy, TeamEconomyState eco, IRandom rng)
        {
            if (isPistolRound && tactic != null)
            {
                return tactic.PistolCallT;
            }

            if (buy == RoundBuyType.Eco || buy == RoundBuyType.ForceBuy)
            {
                return rng.Chance(0.5) ? TacticalCallT.FastExecuteA : TacticalCallT.FastExecuteB;
            }

            int adaptThreshold = tactic != null ? Math.Max(2, tactic.AdaptAfterLosses) : 3;
            if (eco.ConsecutiveLossesOnSide >= adaptThreshold)
            {
                return rng.Chance(0.5) ? TacticalCallT.MidSplitA : TacticalCallT.FakeAThenB;
            }

            if (tactic != null && rng.Chance(0.65))
            {
                return tactic.DefaultCallT;
            }

            var calls = (TacticalCallT[])Enum.GetValues(typeof(TacticalCallT));
            return calls[rng.NextInt(calls.Length)];
        }

        private static TacticalCallCT PickTacticalCallCT(MapTacticConfig tactic, bool isPistolRound, RoundBuyType buy, TeamEconomyState eco, IRandom rng)
        {
            if (isPistolRound && tactic != null)
            {
                return tactic.PistolCallCT;
            }

            if (buy == RoundBuyType.Eco)
            {
                return rng.Chance(0.5) ? TacticalCallCT.StackASite : TacticalCallCT.StackBSite;
            }

            int adaptThreshold = tactic != null ? Math.Max(2, tactic.AdaptAfterLosses) : 3;
            if (eco.ConsecutiveLossesOnSide >= adaptThreshold)
            {
                return TacticalCallCT.AggressiveMid;
            }

            if (tactic != null && rng.Chance(0.65))
            {
                return tactic.DefaultCallCT;
            }

            return rng.Chance(0.65) ? TacticalCallCT.Standard212 : TacticalCallCT.PassiveDefault;
        }

        private static bool ShouldPlantBomb(List<MatchPlayerRuntime> tPlayers, List<MatchPlayerRuntime> ctPlayers, MapGraph map, float clock, TacticalCallT callT, IRandom rng)
        {
            int aliveT = CountAlive(tPlayers);
            int aliveCT = CountAlive(ctPlayers);
            if (aliveT == 0) return false;
            if (clock < 25f && callT != TacticalCallT.FastExecuteA && callT != TacticalCallT.FastExecuteB) return false;
            if (aliveCT <= 1) return true;
            return clock >= 35f && rng.Chance(0.38);
        }

        private static MapZoneNode PickTargetSite(MapGraph map, TacticalCallT callT, IRandom rng)
        {
            if (callT == TacticalCallT.FastExecuteA || callT == TacticalCallT.MidSplitA)
            {
                return map.FindByKind(MapZoneKind.SiteA);
            }
            if (callT == TacticalCallT.FastExecuteB || callT == TacticalCallT.MidSplitB || callT == TacticalCallT.FakeAThenB)
            {
                return map.FindByKind(MapZoneKind.SiteB);
            }
            return rng.Chance(0.5) ? map.FindByKind(MapZoneKind.SiteA) : map.FindByKind(MapZoneKind.SiteB);
        }

        private static string PickBombCarrierId(List<MatchPlayerRuntime> tPlayers)
        {
            for (int i = 0; i < tPlayers.Count; i++)
            {
                if (tPlayers[i].AssignedRole == PlayerRole.Support || tPlayers[i].AssignedRole == PlayerRole.Rifler)
                {
                    return tPlayers[i].Player.Id;
                }
            }
            return tPlayers.Count > 0 ? tPlayers[0].Player.Id : null;
        }

        private static MatchPlayerRuntime FindAliveById(List<MatchPlayerRuntime> roster, string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return null;
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].Alive && string.Equals(roster[i].Player.Id, playerId, StringComparison.Ordinal))
                {
                    return roster[i];
                }
            }
            return null;
        }

        private static void EmitPathMoves(
            MapGraph map,
            MatchPlayerRuntime player,
            MapZoneNode dest,
            MatchSide side,
            RoundRecord round,
            float startClock,
            float stepSeconds,
            bool hasBomb,
            string description)
        {
            if (map == null || player == null || dest == null) return;

            IReadOnlyList<MapZoneNode> path = map.FindShortestPath(player.CurrentZoneId, dest.Id);
            if (path.Count == 0) path = new[] { dest };

            MapZoneNode prev = map.FindZone(player.CurrentZoneId) ?? path[0];
            string weaponName = RoundEconomyEngine.GetWeaponDisplayName(player.Weapon, side);

            for (int s = 0; s < path.Count; s++)
            {
                MapZoneNode step = path[s];
                bool isLast = s == path.Count - 1;
                round.Events.Add(new MatchEvent
                {
                    RoundNumber = round.RoundNumber,
                    RoundSecondsElapsed = startClock + s * stepSeconds,
                    EventType = MatchEventType.ZoneMove,
                    ActorPlayerId = player.Player.Id,
                    ActorName = player.Player.Nickname,
                    ActorTeamId = player.TeamId,
                    ActorHp = player.Health,
                    HasBomb = hasBomb,
                    WeaponName = weaponName,
                    ZoneId = step.Id,
                    FromX = prev.X,
                    FromY = prev.Y,
                    HasFrom = true,
                    X = step.X,
                    Y = step.Y,
                    Description = isLast ? $"{player.Player.Nickname} {description}." : null
                });
                prev = step;
            }
        }

        private static void MoveAliveToZone(
            List<MatchPlayerRuntime> roster,
            MatchSide side,
            MapGraph map,
            MapZoneNode zone,
            RoundRecord round,
            float clock,
            string bombCarrierId)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                if (!roster[i].Alive) continue;
                EmitPathMoves(
                    map,
                    roster[i],
                    zone,
                    side,
                    round,
                    clock + i * 0.15f,
                    0.95f,
                    roster[i].Player.Id == bombCarrierId,
                    $"rotates to {zone.DisplayName}");
                roster[i].CurrentZoneId = zone.Id;
            }
        }

        private static MatchPlayerRuntime PickActiveFighter(List<MatchPlayerRuntime> roster, IRandom rng)
        {
            var alive = new List<MatchPlayerRuntime>(5);
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].Alive) alive.Add(roster[i]);
            }

            if (alive.Count == 0) return roster[0];

            // Entry Fraggers and AWPers engage slightly more frequently early
            for (int i = 0; i < alive.Count; i++)
            {
                if ((alive[i].AssignedRole == PlayerRole.EntryFragger || alive[i].AssignedRole == PlayerRole.AWPer) && rng.Chance(0.35))
                {
                    return alive[i];
                }
            }

            return alive[rng.NextInt(alive.Count)];
        }

        private static MatchPlayerRuntime PickAlivePlayer(List<MatchPlayerRuntime> roster, IRandom rng)
        {
            var alive = new List<MatchPlayerRuntime>(5);
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].Alive) alive.Add(roster[i]);
            }
            return alive.Count > 0 ? alive[rng.NextInt(alive.Count)] : roster[0];
        }

        private static MatchPlayerRuntime FindPotentialTrader(List<MatchPlayerRuntime> mates, MatchPlayerRuntime killer, IRandom rng)
        {
            for (int i = 0; i < mates.Count; i++)
            {
                if (mates[i].Alive && mates[i].Player.Id != killer.Player.Id)
                {
                    if (rng.Chance(0.55)) return mates[i];
                }
            }
            return null;
        }

        private static MapZoneNode ResolveDuelZone(MapGraph map, MatchPlayerRuntime t, MatchPlayerRuntime ct, string overrideZoneId)
        {
            if (!string.IsNullOrEmpty(overrideZoneId))
            {
                return map.FindZone(overrideZoneId);
            }
            return map.FindZone(t.CurrentZoneId);
        }

        private static int CountAlive(List<MatchPlayerRuntime> roster)
        {
            int count = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster[i].Alive) count++;
            }
            return count;
        }

        private static bool HasAliveDefuseKit(List<MatchPlayerRuntime> ctPlayers)
        {
            for (int i = 0; i < ctPlayers.Count; i++)
            {
                if (ctPlayers[i].Alive && ctPlayers[i].HasDefuseKit) return true;
            }
            return false;
        }

        private static MatchSide OppositeSide(MatchSide side) => side == MatchSide.CT ? MatchSide.T : MatchSide.CT;

        private static float Clamp01(float val) => val < 0f ? 0f : (val > 1f ? 1f : val);
    }
}
