using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.World;
using CSManager.Simulation.MatchEngine;
using CSManager.Simulation.Players;

namespace CSManager.Simulation.Competitions
{
    /// <summary>
    /// Schedules seasonal tournaments (Local, Regional, Online Leagues, Qualifiers, LANs, Majors),
    /// manages VRS/HLTV invitations, runs tournament fixtures, and distributes trophies, prizes, and MVPs.
    /// </summary>
    public static class TournamentCoordinator
    {
        public static void EnsureSeasonSchedule(WorldState state, GameDate currentDate, GameCalendar calendar, IRandom rng)
        {
            if (state == null) return;
            if (state.ActiveTournaments == null) state.ActiveTournaments = new List<Tournament>();

            // Keep a rich global circuit of at least 6 active/upcoming tournaments across tiers
            if (state.ActiveTournaments.Count >= 6) return;

            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;
            bool vrs = state.ActiveRuleset != null && state.ActiveRuleset.HasVrsRanking;
            bool hasMajor = state.ActiveRuleset != null && state.ActiveRuleset.HasMajorSystem;

            Team playerTeam = FindPlayerMainTeam(state);
            EsportsRegion playerRegion = playerTeam != null ? playerTeam.Region : EsportsRegion.Europe;
            IReadOnlyList<TournamentBlueprint> blueprints = TournamentCatalog.GetAllBlueprints();

            // 1. Accessible Local / Regional Cup in player's region (starts quickly so campaigns have immediate action)
            if (!state.ActiveTournaments.Exists(t => (t.Tier == TournamentTier.RegionalCup || t.Tier == TournamentTier.LocalCup) && t.RegionFilter == playerRegion))
            {
                TournamentBlueprint bp = PickBlueprint(blueprints, TournamentTier.RegionalCup, currentDate.Month, rng);
                ScheduleFromBlueprint(state, calendar, bp, playerRegion, vrs, currentDate.AddDays(4), eraScale);
            }

            // 2. Local Weekend Cup for underdog / Tier-3 clubs
            if (!state.ActiveTournaments.Exists(t => t.Tier == TournamentTier.LocalCup))
            {
                TournamentBlueprint bp = PickBlueprint(blueprints, TournamentTier.LocalCup, currentDate.Month, rng);
                ScheduleFromBlueprint(state, calendar, bp, playerRegion, usesVrs: false, currentDate.AddDays(8), eraScale);
            }

            // 3. Online League (Groups+Playoffs / RoundRobin / Swiss)
            if (!state.ActiveTournaments.Exists(t => t.Tier == TournamentTier.OnlineLeague))
            {
                TournamentBlueprint bp = PickBlueprint(blueprints, TournamentTier.OnlineLeague, currentDate.Month, rng);
                ScheduleFromBlueprint(state, calendar, bp, null, vrs, currentDate.AddDays(11), eraScale);
            }

            // 4. International Championship (S-Tier LAN) or A-Tier LAN Event
            if (!state.ActiveTournaments.Exists(t => t.Tier == TournamentTier.InternationalChampionship))
            {
                TournamentBlueprint bp = PickBlueprint(blueprints, TournamentTier.InternationalChampionship, currentDate.Month, rng);
                ScheduleFromBlueprint(state, calendar, bp, null, vrs, currentDate.AddDays(18), eraScale);
            }

            // 5. Major + Regional Qualifier (post-2013) or secondary LAN Event (2012-2013)
            if (hasMajor && !state.ActiveTournaments.Exists(t => t.Tier == TournamentTier.Major))
            {
                TournamentBlueprint majorBp = PickBlueprint(blueprints, TournamentTier.Major, currentDate.Month, rng);
                string majorId = ScheduleFromBlueprint(state, calendar, majorBp, null, vrs, currentDate.AddDays(28), eraScale);

                if (!state.ActiveTournaments.Exists(t => t.Tier == TournamentTier.Qualifier))
                {
                    TournamentBlueprint rmrBp = PickBlueprint(blueprints, TournamentTier.Qualifier, currentDate.Month, rng);
                    ScheduleFromBlueprint(state, calendar, rmrBp, playerRegion, vrs, currentDate.AddDays(15), eraScale, feedsIntoId: majorId);
                }
            }
            else if (!state.ActiveTournaments.Exists(t => t.Tier == TournamentTier.LanEvent))
            {
                TournamentBlueprint lanBp = PickBlueprint(blueprints, TournamentTier.LanEvent, currentDate.Month, rng);
                ScheduleFromBlueprint(state, calendar, lanBp, null, vrs, currentDate.AddDays(22), eraScale);
            }

            // 6. Another region's Regional Cup so the global circuit remains lively
            if (state.ActiveTournaments.Count < 6)
            {
                EsportsRegion otherRegion = (EsportsRegion)(((int)playerRegion + 1) % 6);
                TournamentBlueprint bp = PickBlueprint(blueprints, TournamentTier.RegionalCup, currentDate.Month, rng);
                ScheduleFromBlueprint(state, calendar, bp, otherRegion, vrs, currentDate.AddDays(9), eraScale);
            }
        }

        private static TournamentBlueprint PickBlueprint(IReadOnlyList<TournamentBlueprint> list, TournamentTier tier, int month, IRandom rng)
        {
            var matches = new List<TournamentBlueprint>();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Tier != tier) continue;
                if (list[i].PreferredMonth == month) return list[i];
                matches.Add(list[i]);
            }

            if (matches.Count == 0) return list[0];
            int idx = rng != null ? rng.NextInt(matches.Count) : (month % matches.Count);
            return matches[idx];
        }

        private static string ScheduleFromBlueprint(
            WorldState state,
            GameCalendar calendar,
            TournamentBlueprint bp,
            EsportsRegion? region,
            bool usesVrs,
            GameDate startDate,
            float eraScale,
            string feedsIntoId = null)
        {
            string city = TournamentCatalog.PickMajorCity(startDate.Year, startDate.Month);
            int season = (startDate.Year % 100) * 2 + (startDate.Month > 6 ? 2 : 1);
            string name = bp.NamePattern
                .Replace("{REGION}", (region ?? EsportsRegion.Europe).ToString())
                .Replace("{M}", startDate.Month.ToString())
                .Replace("{Y}", startDate.Year.ToString())
                .Replace("{S}", season.ToString())
                .Replace("{CITY}", city);

            return ScheduleTournament(
                state,
                calendar,
                name,
                bp.Organizer,
                bp.InspiredBy,
                bp.Tier,
                bp.Format,
                region,
                usesVrs,
                startDate,
                bp.MaxTeams,
                Math.Round(bp.BasePrizePool2025 * eraScale, 0),
                feedsIntoId);
        }

        public static string ScheduleTournament(
            WorldState state,
            GameCalendar calendar,
            string name,
            string organizer,
            string inspiredBy,
            TournamentTier tier,
            TournamentFormat format,
            EsportsRegion? region,
            bool usesVrs,
            GameDate startDate,
            int maxTeams,
            double prizePool,
            string feedsIntoId = null)
        {
            string id = $"trn_{startDate.Year}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
            var trn = new Tournament
            {
                Id = id,
                Name = name,
                OrganizerName = organizer,
                InspiredBy = inspiredBy,
                Tier = tier,
                Format = format,
                Status = TournamentStatus.RegistrationOpen,
                RegionFilter = region,
                UsesVrsInvites = usesVrs,
                StartDateIso = startDate.ToIsoString(),
                EndDateIso = startDate.AddDays(10).ToIsoString(),
                MaxTeams = maxTeams,
                PrizePool = prizePool,
                FeedsIntoTournamentId = feedsIntoId ?? string.Empty
            };

            state.ActiveTournaments.Add(trn);
            IssueInviteIfEligible(state, trn, calendar);
            return id;
        }

        public static bool AcceptInviteOrRegister(WorldState state, string tournamentId, out string message, GameCalendar calendar = null)
        {
            Tournament trn = state?.ActiveTournaments.Find(t => t.Id == tournamentId);
            Team playerTeam = FindPlayerMainTeam(state);
            if (trn == null || playerTeam == null)
            {
                message = "Турнир или команда игрока не найдены.";
                return false;
            }

            if (trn.Status != TournamentStatus.RegistrationOpen && trn.Status != TournamentStatus.Scheduled)
            {
                message = "Регистрация на этот турнир уже закрыта.";
                return false;
            }

            if (trn.ParticipatingTeamIds.Contains(playerTeam.Id))
            {
                message = "Ваша команда уже участвует в этом турнире.";
                return false;
            }

            if (trn.ParticipatingTeamIds.Count >= trn.MaxTeams)
            {
                message = "Все слоты на турнир уже заняты.";
                return false;
            }

            trn.ParticipatingTeamIds.Add(playerTeam.Id);
            TournamentInvite invite = state.PendingInvites.Find(i => i.TournamentId == trn.Id && i.TeamId == playerTeam.Id);
            if (invite != null) invite.IsAccepted = true;

            if (calendar != null && GameDate.TryParse(trn.StartDateIso, out GameDate startDate) && startDate >= calendar.CurrentDate)
            {
                string evtId = "trnstart_" + trn.Id;
                var existing = calendar.GetEventsOn(startDate);
                bool alreadyExists = false;
                for (int e = 0; e < existing.Count; e++)
                {
                    if (existing[e].Id == evtId) { alreadyExists = true; break; }
                }
                if (!alreadyExists)
                {
                    calendar.ScheduleEvent(new CalendarEvent(
                        evtId,
                        startDate,
                        CalendarEventCategory.TournamentStart,
                        $"Tournament Kickoff: {trn.Name}",
                        interruptsFastForward: true,
                        referenceId: trn.Id));
                }
            }

            message = $"Команда [{playerTeam.Tag}] зарегистрирована на '{trn.Name}' (старт {trn.StartDateIso}).";
            return true;
        }

        public static void DeclineInvite(WorldState state, string tournamentId)
        {
            Team playerTeam = FindPlayerMainTeam(state);
            if (playerTeam == null) return;
            TournamentInvite invite = state.PendingInvites.Find(i => i.TournamentId == tournamentId && i.TeamId == playerTeam.Id);
            if (invite != null) invite.IsDeclined = true;
        }

        public static void ProcessDay(
            WorldState state,
            GameDate currentDate,
            GameCalendar calendar,
            IRandom rng,
            bool allowAutoResolvePlayerFixtures = false)
        {
            if (state == null) return;

            if (currentDate.Day == 1 || state.ActiveTournaments.Count < 6)
            {
                EnsureSeasonSchedule(state, currentDate, calendar, rng);
            }

            Team playerTeam = FindPlayerMainTeam(state);

            for (int i = state.ActiveTournaments.Count - 1; i >= 0; i--)
            {
                Tournament trn = state.ActiveTournaments[i];
                GameDate startDate = GameDate.Parse(trn.StartDateIso);

                // Start tournament when StartDate arrives
                if ((trn.Status == TournamentStatus.RegistrationOpen || trn.Status == TournamentStatus.Scheduled) && currentDate >= startDate)
                {
                    StartTournament(state, trn, currentDate, calendar, playerTeam);
                }

                if (trn.Status != TournamentStatus.InProgress) continue;

                // Execute due fixtures (never auto-resolve the player's own fixtures unless explicitly headless/requested)
                bool anyFixtureProcessed = false;
                for (int f = 0; f < trn.Fixtures.Count; f++)
                {
                    TournamentFixture fix = trn.Fixtures[f];
                    if (fix.IsCompleted) continue;

                    GameDate schedDate = GameDate.Parse(fix.ScheduledDateIso);
                    if (schedDate > currentDate) continue;

                    bool involvesPlayer = playerTeam != null && (fix.TeamAId == playerTeam.Id || fix.TeamBId == playerTeam.Id);
                    if (involvesPlayer && !allowAutoResolvePlayerFixtures)
                    {
                        continue;
                    }

                    ResolveFixture(state, trn, fix, currentDate, rng, playerTeam);
                    anyFixtureProcessed = true;
                }

                if (anyFixtureProcessed)
                {
                    bool finished = BracketGenerator.TryAdvanceTournament(trn, state.Teams, currentDate);
                    if (finished)
                    {
                        FinalizeTournament(state, trn, currentDate);
                        state.ActiveTournaments.RemoveAt(i);
                    }
                    else if (playerTeam != null)
                    {
                        SchedulePlayerFixtureAlerts(trn, playerTeam.Id, currentDate, calendar);
                    }
                }
            }
        }

        public static bool HasDuePlayerFixture(WorldState state, GameDate currentDate)
        {
            TournamentFixture nextFix = FindNextPlayerFixture(state);
            if (nextFix == null) return false;
            return GameDate.TryParse(nextFix.ScheduledDateIso, out GameDate sched) && sched <= currentDate;
        }

        public static GameDate? FindNextRegisteredStartDate(WorldState state)
        {
            Team playerTeam = FindPlayerMainTeam(state);
            if (playerTeam == null || state?.ActiveTournaments == null) return null;

            GameDate? earliest = null;
            for (int i = 0; i < state.ActiveTournaments.Count; i++)
            {
                Tournament trn = state.ActiveTournaments[i];
                if (trn.Status != TournamentStatus.RegistrationOpen && trn.Status != TournamentStatus.Scheduled) continue;
                if (!trn.ParticipatingTeamIds.Contains(playerTeam.Id)) continue;
                if (GameDate.TryParse(trn.StartDateIso, out GameDate sd))
                {
                    if (!earliest.HasValue || sd < earliest.Value) earliest = sd;
                }
            }
            return earliest;
        }

        public static TournamentFixture FindNextPlayerFixture(WorldState state)
        {
            Team playerTeam = FindPlayerMainTeam(state);
            if (playerTeam == null || state.ActiveTournaments == null) return null;

            TournamentFixture earliest = null;
            for (int i = 0; i < state.ActiveTournaments.Count; i++)
            {
                Tournament trn = state.ActiveTournaments[i];
                if (trn.Status != TournamentStatus.InProgress) continue;

                for (int f = 0; f < trn.Fixtures.Count; f++)
                {
                    TournamentFixture fix = trn.Fixtures[f];
                    if (fix.IsCompleted) continue;
                    if (fix.TeamAId != playerTeam.Id && fix.TeamBId != playerTeam.Id) continue;

                    if (earliest == null || string.Compare(fix.ScheduledDateIso, earliest.ScheduledDateIso, StringComparison.Ordinal) < 0)
                    {
                        earliest = fix;
                    }
                }
            }

            return earliest;
        }

        public static MatchSimulationResult PlayPlayerFixtureNow(
            WorldState state,
            TournamentFixture fix,
            GameDate currentDate,
            GameCalendar calendar,
            IRandom rng)
        {
            if (state == null || fix == null || fix.IsCompleted) return null;
            Tournament trn = state.ActiveTournaments.Find(t => t.Id == fix.TournamentId);
            if (trn == null) return null;

            Team teamA = state.Teams.Find(t => t.Id == fix.TeamAId);
            Team teamB = state.Teams.Find(t => t.Id == fix.TeamBId);
            if (teamA == null || teamB == null) return null;

            MatchSimulationResult result = MatchSimulator.SimulateSeries(state, teamA, teamB, fix.Format, currentDate, rng);
            ApplyMatchResultToFixture(state, trn, fix, result, teamA, teamB, currentDate);

            bool finished = BracketGenerator.TryAdvanceTournament(trn, state.Teams, currentDate);
            if (finished)
            {
                FinalizeTournament(state, trn, currentDate);
                state.ActiveTournaments.Remove(trn);
            }
            else
            {
                Team playerTeam = FindPlayerMainTeam(state);
                if (playerTeam != null) SchedulePlayerFixtureAlerts(trn, playerTeam.Id, currentDate, calendar);
            }

            return result;
        }

        private static void IssueInviteIfEligible(WorldState state, Tournament trn, GameCalendar calendar)
        {
            Team playerTeam = FindPlayerMainTeam(state);
            if (playerTeam == null) return;
            if (trn.RegionFilter.HasValue && trn.RegionFilter.Value != playerTeam.Region) return;

            int rank = GetTeamRank(state, playerTeam.Id, trn.UsesVrsInvites);
            bool invited =
                (trn.Tier == TournamentTier.LocalCup || trn.Tier == TournamentTier.RegionalCup || trn.Tier == TournamentTier.Qualifier) ||
                (trn.Tier == TournamentTier.OnlineLeague && rank <= 70) ||
                (trn.Tier == TournamentTier.LanEvent && rank <= 28) ||
                (trn.Tier == TournamentTier.InternationalChampionship && rank <= 24) ||
                (trn.Tier == TournamentTier.Major && rank <= 20);

            if (!invited) return;

            state.PendingInvites.Add(new TournamentInvite
            {
                TournamentId = trn.Id,
                TournamentName = trn.Name,
                Tier = trn.Tier,
                TeamId = playerTeam.Id,
                StartDateIso = trn.StartDateIso,
                PrizePool = trn.PrizePool
            });

            if (calendar != null)
            {
                GameDate inviteAlertDate = GameDate.Parse(trn.StartDateIso).AddDays(-2);
                if (inviteAlertDate >= calendar.CurrentDate)
                {
                    calendar.ScheduleEvent(new CalendarEvent(
                        "inv_" + trn.Id,
                        inviteAlertDate,
                        CalendarEventCategory.TournamentInvite,
                        $"Tournament Registration Closing: {trn.Name}",
                        interruptsFastForward: false,
                        referenceId: trn.Id));
                }
            }
        }

        private static void StartTournament(WorldState state, Tournament trn, GameDate currentDate, GameCalendar calendar, Team playerTeam)
        {
            trn.Status = TournamentStatus.InProgress;

            var candidates = new List<Team>();
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                if (t.StarterSlots.Count < 5) continue;
                if (trn.RegionFilter.HasValue && t.Region != trn.RegionFilter.Value) continue;
                candidates.Add(t);
            }

            candidates.Sort((a, b) =>
            {
                double pa = trn.UsesVrsInvites ? a.VrsPoints : a.HltvPoints;
                double pb = trn.UsesVrsInvites ? b.VrsPoints : b.HltvPoints;
                return pb.CompareTo(pa);
            });

            var selected = new List<Team>();
            // Include already registered/qualified teams first
            for (int i = 0; i < trn.ParticipatingTeamIds.Count; i++)
            {
                Team t = state.Teams.Find(x => x.Id == trn.ParticipatingTeamIds[i]);
                if (t != null && !selected.Contains(t)) selected.Add(t);
            }

            // Fill remaining slots with top eligible ranked teams (or lower-tier teams for Local/Regional Cups)
            int startOffset = (trn.Tier == TournamentTier.RegionalCup || trn.Tier == TournamentTier.LocalCup)
                ? Math.Min(candidates.Count / 3, 20)
                : 0;

            for (int i = startOffset; i < candidates.Count && selected.Count < trn.MaxTeams; i++)
            {
                if (playerTeam != null && candidates[i].Id == playerTeam.Id) continue;
                if (!selected.Contains(candidates[i]))
                {
                    selected.Add(candidates[i]);
                }
            }

            // Fallback if region had fewer teams
            for (int i = 0; i < candidates.Count && selected.Count < trn.MaxTeams; i++)
            {
                if (playerTeam != null && candidates[i].Id == playerTeam.Id) continue;
                if (!selected.Contains(candidates[i])) selected.Add(candidates[i]);
            }

            BracketGenerator.InitializeTournamentStage(trn, selected, currentDate);

            state.NewsFeed.Insert(0, new NewsItem
            {
                Id = "news_trn_start_" + trn.Id,
                DateIso = currentDate.ToIsoString(),
                Category = NewsCategory.Tournament,
                Headline = $"{trn.Name} Kicks Off!",
                Body = $"{selected.Count} teams compete for ${trn.PrizePool:N0} ({trn.Format}, {(trn.UsesVrsInvites ? "VRS" : "HLTV")} seeded).",
                RelatedOrgId = string.Empty
            });

            if (playerTeam != null)
            {
                SchedulePlayerFixtureAlerts(trn, playerTeam.Id, currentDate, calendar);
            }
        }

        private static void ResolveFixture(
            WorldState state,
            Tournament trn,
            TournamentFixture fix,
            GameDate currentDate,
            IRandom rng,
            Team playerTeam)
        {
            Team teamA = state.Teams.Find(t => t.Id == fix.TeamAId);
            Team teamB = state.Teams.Find(t => t.Id == fix.TeamBId);
            if (teamA == null || teamB == null)
            {
                fix.IsCompleted = true;
                fix.WinnerTeamId = teamA?.Id ?? teamB?.Id;
                return;
            }

            bool involvesPlayer = playerTeam != null && (teamA.Id == playerTeam.Id || teamB.Id == playerTeam.Id);
            bool highProfile = involvesPlayer || (trn.Tier >= TournamentTier.LanEvent && fix.Stage >= TournamentStageKind.Playoffs);

            if (highProfile)
            {
                MatchSimulationResult result = MatchSimulator.SimulateSeries(state, teamA, teamB, fix.Format, currentDate, rng);
                ApplyMatchResultToFixture(state, trn, fix, result, teamA, teamB, currentDate);
                return;
            }

            // Fast statistical LOD resolution for non-player early/regional fixtures
            TeamEvaluationSummary evalA = TeamRosterService.EvaluateTeam(state, teamA);
            TeamEvaluationSummary evalB = TeamRosterService.EvaluateTeam(state, teamB);
            double mapProbA = 1.0 / (1.0 + Math.Exp(-(evalA.EffectiveRating - evalB.EffectiveRating) * 0.14));

            int mapsToWin = ((int)fix.Format / 2) + 1;
            int winsA = 0;
            int winsB = 0;
            int roundDiffA = 0;
            int regTarget = state.ActiveRuleset != null ? state.ActiveRuleset.RoundsToWinRegulation : 13;

            while (winsA < mapsToWin && winsB < mapsToWin)
            {
                bool aWonMap = rng.Chance(mapProbA);
                int loserRounds = rng.Range(4, regTarget - 1);
                if (aWonMap)
                {
                    winsA++;
                    roundDiffA += (regTarget - loserRounds);
                }
                else
                {
                    winsB++;
                    roundDiffA -= (regTarget - loserRounds);
                }
            }

            fix.TeamAScore = winsA;
            fix.TeamBScore = winsB;
            fix.WinnerTeamId = winsA > winsB ? teamA.Id : teamB.Id;
            fix.LoserTeamId = winsA > winsB ? teamB.Id : teamA.Id;
            fix.IsCompleted = true;

            UpdateStandingsAndPoints(state, trn, teamA, teamB, winsA, winsB, roundDiffA);
        }

        private static void ApplyMatchResultToFixture(
            WorldState state,
            Tournament trn,
            TournamentFixture fix,
            MatchSimulationResult result,
            Team teamA,
            Team teamB,
            GameDate currentDate)
        {
            fix.TeamAScore = result.TeamAMapsWon;
            fix.TeamBScore = result.TeamBMapsWon;
            fix.WinnerTeamId = result.WinnerTeamId;
            fix.LoserTeamId = result.WinnerTeamId == teamA.Id ? teamB.Id : teamA.Id;
            fix.IsCompleted = true;
            fix.MatchId = result.MatchId;

            int roundDiffA = 0;
            for (int m = 0; m < result.Maps.Count; m++)
            {
                roundDiffA += (result.Maps[m].TeamAScore - result.Maps[m].TeamBScore);
            }

            MatchSummaryRecord summary = LiveCommentaryGenerator.CreateSummaryRecord(result);
            state.RecentMatches.Insert(0, summary);
            if (state.RecentMatches.Count > 100)
            {
                state.RecentMatches.RemoveRange(100, state.RecentMatches.Count - 100);
            }

            UpdateStandingsAndPoints(state, trn, teamA, teamB, result.TeamAMapsWon, result.TeamBMapsWon, roundDiffA);
        }

        private static void UpdateStandingsAndPoints(
            WorldState state,
            Tournament trn,
            Team teamA,
            Team teamB,
            int mapsA,
            int mapsB,
            int roundDiffA)
        {
            TournamentStandingRow rowA = trn.Standings.Find(s => s.TeamId == teamA.Id);
            TournamentStandingRow rowB = trn.Standings.Find(s => s.TeamId == teamB.Id);
            bool aWon = mapsA > mapsB;

            if (rowA != null)
            {
                if (aWon) rowA.Wins++; else rowA.Losses++;
                rowA.MapDiff += (mapsA - mapsB);
                rowA.RoundDiff += roundDiffA;
            }
            if (rowB != null)
            {
                if (!aWon) rowB.Wins++; else rowB.Losses++;
                rowB.MapDiff += (mapsB - mapsA);
                rowB.RoundDiff -= roundDiffA;
            }

            Team winner = aWon ? teamA : teamB;
            Team loser = aWon ? teamB : teamA;
            bool isLan = trn.Tier == TournamentTier.LanEvent ||
                         trn.Tier == TournamentTier.InternationalChampionship ||
                         trn.Tier == TournamentTier.Major;
            GameDate matchDate = GameDate.Parse(state.CurrentDateIso);
            RankingService.RecordMatch(state, matchDate, winner, loser, isLan, trn.Tier, trn.PrizePool, recalculateNow: false);
        }

        private static void FinalizeTournament(WorldState state, Tournament trn, GameDate currentDate)
        {
            trn.Status = TournamentStatus.Completed;
            trn.EndDateIso = currentDate.ToIsoString();

            Team champion = state.Teams.Find(t => t.Id == trn.ChampionTeamId);
            Team runnerUp = state.Teams.Find(t => t.Id == trn.RunnerUpTeamId);

            // Distribute prize pool (45% 1st, 22% 2nd, 33% distributed to remaining participants) and record HLTV/VRS placements
            if (champion != null)
            {
                double firstPrize = Math.Round(trn.PrizePool * 0.45, 0);
                Organization champOrg = state.Organizations.Find(o => o.Id == champion.OrganizationId);
                if (champOrg != null)
                {
                    champOrg.Balance += firstPrize;
                    if (champOrg.Media != null) champOrg.Media.MonthlyPrizeTracker += firstPrize;
                    champOrg.Reputation = Math.Min(1000, champOrg.Reputation + (trn.Tier == TournamentTier.Major ? 60 : 20));
                    champOrg.Achievements.Add($"{currentDate.Year}: Champion — {trn.Name}");
                }
                RankingService.RecordTournamentPlacement(state, currentDate, trn, champion, placement: 1, prizeWon: firstPrize);

                // Pick tournament MVP from champion's starters and award Trophies / MVP / EVP medals
                List<Player> champPlayers = TeamRosterService.GetTeamPlayers(state, champion.Id);
                Player mvp = null;
                float bestScore = -1f;
                bool isMajorOrS = trn.Tier == TournamentTier.Major || trn.Tier == TournamentTier.InternationalChampionship;
                PlayerAwardKind trophyKind = trn.Tier == TournamentTier.Major ? PlayerAwardKind.MajorTrophy : PlayerAwardKind.TournamentTrophy;

                for (int i = 0; i < champPlayers.Count; i++)
                {
                    Player cp = champPlayers[i];
                    if (cp.Awards == null) cp.Awards = new List<PlayerAwardEntry>();
                    cp.Awards.Add(new PlayerAwardEntry
                    {
                        Kind = trophyKind,
                        Title = trn.Name,
                        Year = currentDate.Year,
                        Placement = 1,
                        IsMajorOrPrestige = isMajorOrS
                    });

                    float s = cp.OverallRating + cp.CurrentForm * 0.2f;
                    if (s > bestScore)
                    {
                        bestScore = s;
                        mvp = cp;
                    }
                }
                if (mvp != null)
                {
                    trn.MvpPlayerId = mvp.Id;
                    trn.MvpPlayerNickname = mvp.Nickname;
                    mvp.Popularity = Math.Min(1000, mvp.Popularity + (trn.Tier == TournamentTier.Major ? 80 : 25));
                    mvp.Awards.Add(new PlayerAwardEntry
                    {
                        Kind = PlayerAwardKind.MvpMedal,
                        Title = $"MVP — {trn.Name}",
                        Year = currentDate.Year,
                        Placement = 1,
                        IsMajorOrPrestige = isMajorOrS
                    });
                }

                // Award EVP to champion's 2nd best + runner-up star at LAN/International/Major
                if (trn.Tier >= TournamentTier.LanEvent)
                {
                    Player champSecond = null;
                    float secScore = -1f;
                    for (int i = 0; i < champPlayers.Count; i++)
                    {
                        Player cp = champPlayers[i];
                        if (mvp != null && cp.Id == mvp.Id) continue;
                        float s = cp.OverallRating + cp.CurrentForm * 0.2f;
                        if (s > secScore) { secScore = s; champSecond = cp; }
                    }
                    if (champSecond != null)
                    {
                        champSecond.Awards.Add(new PlayerAwardEntry
                        {
                            Kind = PlayerAwardKind.EvpMedal,
                            Title = $"EVP — {trn.Name}",
                            Year = currentDate.Year,
                            Placement = 1,
                            IsMajorOrPrestige = isMajorOrS
                        });
                    }
                }
            }

            if (runnerUp != null)
            {
                double secondPrize = Math.Round(trn.PrizePool * 0.22, 0);
                Organization ruOrg = state.Organizations.Find(o => o.Id == runnerUp.OrganizationId);
                if (ruOrg != null)
                {
                    ruOrg.Balance += secondPrize;
                    if (ruOrg.Media != null) ruOrg.Media.MonthlyPrizeTracker += secondPrize;
                    ruOrg.Reputation = Math.Min(1000, ruOrg.Reputation + 10);
                }
                RankingService.RecordTournamentPlacement(state, currentDate, trn, runnerUp, placement: 2, prizeWon: secondPrize);

                if (trn.Tier >= TournamentTier.LanEvent)
                {
                    List<Player> ruPlayers = TeamRosterService.GetTeamPlayers(state, runnerUp.Id);
                    Player ruStar = null;
                    float bestRu = -1f;
                    for (int i = 0; i < ruPlayers.Count; i++)
                    {
                        float s = ruPlayers[i].OverallRating + ruPlayers[i].CurrentForm * 0.2f;
                        if (s > bestRu) { bestRu = s; ruStar = ruPlayers[i]; }
                    }
                    if (ruStar != null)
                    {
                        if (ruStar.Awards == null) ruStar.Awards = new List<PlayerAwardEntry>();
                        ruStar.Awards.Add(new PlayerAwardEntry
                        {
                            Kind = PlayerAwardKind.EvpMedal,
                            Title = $"EVP — {trn.Name}",
                            Year = currentDate.Year,
                            Placement = 2,
                            IsMajorOrPrestige = trn.Tier == TournamentTier.Major
                        });
                    }
                }
            }

            // Record Top-4 / Top-8 placements from standings
            if (trn.Standings != null && trn.Standings.Count > 2)
            {
                var rankedStandings = new List<TournamentStandingRow>(trn.Standings);
                BracketGenerator.SortStandings(rankedStandings);
                int placeIdx = 3;
                for (int s = 0; s < rankedStandings.Count && placeIdx <= 8; s++)
                {
                    string tid = rankedStandings[s].TeamId;
                    if (tid == trn.ChampionTeamId || tid == trn.RunnerUpTeamId) continue;
                    Team t = state.Teams.Find(x => x.Id == tid);
                    if (t == null) continue;
                    int placement = placeIdx <= 4 ? 3 : 4;
                    double sharePrize = Math.Round(trn.PrizePool * (placement == 3 ? 0.08 : 0.04), 0);
                    Organization org = state.Organizations.Find(o => o.Id == t.OrganizationId);
                    if (org != null) org.Balance += sharePrize;
                    RankingService.RecordTournamentPlacement(state, currentDate, trn, t, placement, sharePrize);
                    placeIdx++;
                }
            }

            RankingService.RecalculateAll(state, currentDate);

            // If this was a Qualifier, feed top 2 teams into the target Major/LAN!
            if (!string.IsNullOrEmpty(trn.FeedsIntoTournamentId))
            {
                Tournament targetEvent = state.ActiveTournaments.Find(t => t.Id == trn.FeedsIntoTournamentId);
                if (targetEvent != null)
                {
                    if (champion != null && !targetEvent.ParticipatingTeamIds.Contains(champion.Id))
                        targetEvent.ParticipatingTeamIds.Add(champion.Id);
                    if (runnerUp != null && !targetEvent.ParticipatingTeamIds.Contains(runnerUp.Id))
                        targetEvent.ParticipatingTeamIds.Add(runnerUp.Id);
                }
            }

            state.CompletedTournaments.Insert(0, new TournamentHistoryRecord
            {
                TournamentId = trn.Id,
                Name = trn.Name,
                InspiredBy = trn.InspiredBy,
                Tier = trn.Tier,
                Format = trn.Format,
                EndDateIso = currentDate.ToIsoString(),
                PrizePool = trn.PrizePool,
                ChampionTeamId = champion?.Id ?? string.Empty,
                ChampionName = champion?.Name ?? "TBD",
                RunnerUpName = runnerUp?.Name ?? "TBD",
                MvpNickname = trn.MvpPlayerNickname ?? "-"
            });

            state.PendingInvites.RemoveAll(inv => inv.TournamentId == trn.Id);

            state.NewsFeed.Insert(0, new NewsItem
            {
                Id = "news_trn_end_" + trn.Id,
                DateIso = currentDate.ToIsoString(),
                Category = NewsCategory.Tournament,
                Headline = $"{champion?.Name ?? "Champion"} Wins {trn.Name}!",
                Body = $"Defeated {runnerUp?.Name ?? "finalist"} for ${trn.PrizePool * 0.45:N0} top prize. Tournament MVP: {trn.MvpPlayerNickname}.",
                RelatedOrgId = champion?.OrganizationId ?? string.Empty
            });
        }

        private static void SchedulePlayerFixtureAlerts(Tournament trn, string playerTeamId, GameDate currentDate, GameCalendar calendar)
        {
            if (calendar == null) return;

            for (int i = 0; i < trn.Fixtures.Count; i++)
            {
                TournamentFixture fix = trn.Fixtures[i];
                if (fix.IsCompleted) continue;
                if (fix.TeamAId != playerTeamId && fix.TeamBId != playerTeamId) continue;

                GameDate matchDate = GameDate.Parse(fix.ScheduledDateIso);
                if (matchDate < currentDate) continue;

                string evtId = "tmatch_" + fix.Id;
                if (calendar.GetEventsOn(matchDate).Count > 0)
                {
                    bool exists = false;
                    var evts = calendar.GetEventsOn(matchDate);
                    for (int e = 0; e < evts.Count; e++)
                    {
                        if (evts[e].Id == evtId) { exists = true; break; }
                    }
                    if (exists) continue;
                }

                calendar.ScheduleEvent(new CalendarEvent(
                    evtId,
                    matchDate,
                    CalendarEventCategory.Match,
                    $"{trn.Name}: {fix.Label}",
                    interruptsFastForward: true,
                    referenceId: fix.Id));
            }
        }

        private static Team FindPlayerMainTeam(WorldState state)
        {
            Organization org = state?.Organizations.Find(o => o.Id == state.PlayerOrgId);
            if (org == null || org.TeamIds.Count == 0) return null;
            return state.Teams.Find(t => t.Id == org.TeamIds[0]);
        }

        private static int GetTeamRank(WorldState state, string teamId, bool useVrs)
        {
            var sorted = new List<Team>(state.Teams);
            sorted.Sort((a, b) =>
            {
                double pa = useVrs ? a.VrsPoints : a.HltvPoints;
                double pb = useVrs ? b.VrsPoints : b.HltvPoints;
                return pb.CompareTo(pa);
            });
            int idx = sorted.FindIndex(t => t.Id == teamId);
            return idx >= 0 ? idx + 1 : 999;
        }

        public static void AwardAnnualHltvTop20(WorldState state, int awardYear, GameDate currentDate)
        {
            if (state?.Players == null || awardYear < 2013) return;

            var candidates = new List<(Player P, double Score)>();
            for (int i = 0; i < state.Players.Count; i++)
            {
                Player p = state.Players[i];
                if (p.Status != RosterStatus.Starter || string.IsNullOrEmpty(p.TeamId)) continue;
                Team team = state.Teams.Find(t => t.Id == p.TeamId);
                double teamBonus = team != null ? (team.HltvPoints * 0.04) : 0.0;
                float careerRating = p.CareerStats != null && p.CareerStats.MapsPlayed > 0
                    ? p.CareerStats.Rating20
                    : (0.85f + (p.OverallRating - 65f) * 0.015f);
                int mvps = p.Awards != null ? p.Awards.FindAll(a => a.Kind == PlayerAwardKind.MvpMedal && a.Year == awardYear).Count : 0;
                int evps = p.Awards != null ? p.Awards.FindAll(a => a.Kind == PlayerAwardKind.EvpMedal && a.Year == awardYear).Count : 0;

                double score = careerRating * 100.0 + p.OverallRating * 0.65 + teamBonus + mvps * 14.0 + evps * 5.0;
                candidates.Add((p, score));
            }

            candidates.Sort((a, b) => b.Score.CompareTo(a.Score));
            int count = Math.Min(20, candidates.Count);
            for (int r = 0; r < count; r++)
            {
                Player p = candidates[r].P;
                int rank = r + 1;
                if (p.Awards == null) p.Awards = new List<PlayerAwardEntry>();
                if (!p.Awards.Exists(a => a.Kind == PlayerAwardKind.HltvTop20 && a.Year == awardYear))
                {
                    p.Awards.Add(new PlayerAwardEntry
                    {
                        Kind = PlayerAwardKind.HltvTop20,
                        Title = $"HLTV Top 20 #{rank} ({awardYear})",
                        Year = awardYear,
                        Placement = rank,
                        IsMajorOrPrestige = rank <= 5
                    });
                }
            }

            if (count > 0)
            {
                state.NewsFeed.Insert(0, new NewsItem
                {
                    Id = "news_hltv_top20_" + awardYear,
                    DateIso = currentDate.ToIsoString(),
                    Category = NewsCategory.World,
                    Headline = $"HLTV Top 20 Players of {awardYear}: #1 {candidates[0].P.Nickname}",
                    Body = $"Top 3: #1 {candidates[0].P.Nickname}, #2 {(count > 1 ? candidates[1].P.Nickname : "-")}, #3 {(count > 2 ? candidates[2].P.Nickname : "-")}.",
                    RelatedOrgId = candidates[0].P.OrganizationId ?? string.Empty
                });
            }
        }
    }
}
