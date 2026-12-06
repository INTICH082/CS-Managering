using System;
using System.Collections.Generic;
using CSManager.Core.Time;
using CSManager.Domain.Competitions;
using CSManager.Domain.Organization;
using CSManager.Domain.World;

namespace CSManager.Simulation.Competitions
{
    /// <summary>
    /// Computes authentic, distinct HLTV World Rankings (Achievements + Form + LANs, 1000-pt cap, 3-man core)
    /// and Valve Regional Standings (VRS: 180-day Bounty Offered, Bounty Collected, Opponent Network, LAN Wins,
    /// and iterative Head-to-Head adjustment).
    /// </summary>
    public static class RankingService
    {
        public static void SeedInitialHistoryAndCalculate(WorldState state, GameDate startDate)
        {
            if (state == null || state.Teams == null) return;
            if (state.RankingMatchLog == null) state.RankingMatchLog = new List<RankingMatchEntry>();
            if (state.RankingEventLog == null) state.RankingEventLog = new List<RankingEventResultEntry>();

            // Record initial 5-man core for all teams
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                if (t.LastRankCorePlayerIds == null) t.LastRankCorePlayerIds = new List<string>();
                t.LastRankCorePlayerIds.Clear();
                for (int s = 0; s < t.StarterSlots.Count; s++)
                {
                    t.LastRankCorePlayerIds.Add(t.StarterSlots[s].PlayerId);
                }
                if (t.HltvRosterRetention <= 0f) t.HltvRosterRetention = 1.0f;
            }

            // Seed realistic 90-day pre-campaign circuit history if logs are empty
            if (state.RankingEventLog.Count == 0 && state.RankingMatchLog.Count == 0)
            {
                var ranked = new List<Team>();
                for (int i = 0; i < state.Teams.Count; i++)
                {
                    if (!state.Teams[i].IsAcademy) ranked.Add(state.Teams[i]);
                }
                ranked.Sort((a, b) => b.HltvPoints.CompareTo(a.HltvPoints));

                float ecoScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;

                for (int i = 0; i < ranked.Count; i++)
                {
                    Team t = ranked[i];
                    if (t.Tier == TeamTier.Tier1 || i < 16)
                    {
                        int daysAgo = 15 + (i % 6) * 14;
                        double prize = (i < 4 ? 250000 : (i < 10 ? 90000 : 35000)) * ecoScale;
                        int placement = i < 2 ? 1 : (i < 5 ? 2 : (i < 10 ? 3 : 4));
                        TournamentTier tier = i < 8 ? TournamentTier.InternationalChampionship : TournamentTier.LanEvent;
                        state.RankingEventLog.Add(new RankingEventResultEntry
                        {
                            DateIso = startDate.AddDays(-daysAgo).ToIsoString(),
                            TeamId = t.Id,
                            TournamentName = "Pre-Season Circuit LAN",
                            Tier = tier,
                            Placement = placement,
                            PrizeWon = prize,
                            IsLan = true
                        });
                    }
                    else if (t.Tier == TeamTier.Tier2)
                    {
                        state.RankingEventLog.Add(new RankingEventResultEntry
                        {
                            DateIso = startDate.AddDays(-(20 + (i % 5) * 15)).ToIsoString(),
                            TeamId = t.Id,
                            TournamentName = "Regional Qualifier / Cup",
                            Tier = TournamentTier.RegionalCup,
                            Placement = (i % 4) + 1,
                            PrizeWon = 18000 * ecoScale,
                            IsLan = i % 3 == 0
                        });
                    }

                    // Seed head-to-head match pairs between neighbors so Form & Network have baseline data
                    if (i + 1 < ranked.Count)
                    {
                        Team opponent = ranked[i + 1];
                        bool isLan = t.Tier <= TeamTier.Tier2;
                        state.RankingMatchLog.Add(new RankingMatchEntry
                        {
                            DateIso = startDate.AddDays(-(8 + (i % 25))).ToIsoString(),
                            WinnerTeamId = t.Id,
                            LoserTeamId = opponent.Id,
                            IsLan = isLan,
                            Tier = t.Tier == TeamTier.Tier1 ? TournamentTier.LanEvent : TournamentTier.OnlineLeague,
                            PrizePool = (isLan ? 150000 : 30000) * ecoScale
                        });
                    }
                }
            }

            RecalculateAll(state, startDate);
        }

        public static void RecordMatch(
            WorldState state,
            GameDate date,
            Team winner,
            Team loser,
            bool isLan,
            TournamentTier tier = TournamentTier.OnlineLeague,
            double prizePool = 0,
            bool recalculateNow = false)
        {
            if (state == null || winner == null || loser == null) return;
            if (state.RankingMatchLog == null) state.RankingMatchLog = new List<RankingMatchEntry>();

            SyncRosterCore(state, winner, date);
            SyncRosterCore(state, loser, date);

            state.RankingMatchLog.Add(new RankingMatchEntry
            {
                DateIso = date.ToIsoString(),
                WinnerTeamId = winner.Id,
                LoserTeamId = loser.Id,
                IsLan = isLan,
                Tier = tier,
                PrizePool = prizePool
            });

            // Playing matches gradually restores roster retention penalty
            winner.HltvRosterRetention = Math.Min(1.0f, winner.HltvRosterRetention + 0.015f);
            loser.HltvRosterRetention = Math.Min(1.0f, loser.HltvRosterRetention + 0.015f);

            if (recalculateNow)
            {
                RecalculateAll(state, date);
            }
        }

        public static void RecordTournamentPlacement(
            WorldState state,
            GameDate date,
            Tournament trn,
            Team team,
            int placement,
            double prizeWon)
        {
            if (state == null || trn == null || team == null) return;
            if (state.RankingEventLog == null) state.RankingEventLog = new List<RankingEventResultEntry>();

            bool isLan = trn.Tier == TournamentTier.LanEvent ||
                         trn.Tier == TournamentTier.InternationalChampionship ||
                         trn.Tier == TournamentTier.Major;

            state.RankingEventLog.Add(new RankingEventResultEntry
            {
                DateIso = date.ToIsoString(),
                TeamId = team.Id,
                TournamentName = trn.Name,
                Tier = trn.Tier,
                Placement = placement,
                PrizeWon = prizeWon,
                IsLan = isLan
            });
        }

        public static void SyncRosterCore(WorldState state, Team team, GameDate currentDate)
        {
            if (team == null || team.StarterSlots == null || team.StarterSlots.Count == 0) return;
            if (team.LastRankCorePlayerIds == null) team.LastRankCorePlayerIds = new List<string>();

            if (team.LastRankCorePlayerIds.Count == 0)
            {
                for (int i = 0; i < team.StarterSlots.Count; i++)
                {
                    team.LastRankCorePlayerIds.Add(team.StarterSlots[i].PlayerId);
                }
                if (team.HltvRosterRetention <= 0f) team.HltvRosterRetention = 1.0f;
                return;
            }

            int overlap = 0;
            for (int i = 0; i < team.StarterSlots.Count; i++)
            {
                if (team.LastRankCorePlayerIds.Contains(team.StarterSlots[i].PlayerId))
                {
                    overlap++;
                }
            }

            if (overlap >= team.StarterSlots.Count && overlap >= team.LastRankCorePlayerIds.Count)
            {
                return;
            }

            int changed = Math.Max(0, 5 - overlap);
            if (overlap < 3)
            {
                // 3-Man Core Broken: steep HLTV & VRS core reset!
                team.HltvRosterRetention = 0.20f;
                team.CoreResetDateIso = currentDate.ToIsoString();
            }
            else if (changed > 0)
            {
                // 1 or 2 swaps: 20% retention decay per replaced starter
                float factor = Math.Max(0.40f, 1.0f - changed * 0.20f);
                team.HltvRosterRetention = Math.Max(0.25f, team.HltvRosterRetention * factor);
            }

            team.LastRankCorePlayerIds.Clear();
            for (int i = 0; i < team.StarterSlots.Count; i++)
            {
                team.LastRankCorePlayerIds.Add(team.StarterSlots[i].PlayerId);
            }
        }

        public static void RecalculateAll(WorldState state, GameDate currentDate)
        {
            if (state == null || state.Teams == null || state.Teams.Count == 0) return;
            if (state.RankingMatchLog == null) state.RankingMatchLog = new List<RankingMatchEntry>();
            if (state.RankingEventLog == null) state.RankingEventLog = new List<RankingEventResultEntry>();

            PruneOldEntries(state, currentDate);

            for (int i = 0; i < state.Teams.Count; i++)
            {
                SyncRosterCore(state, state.Teams[i], currentDate);
            }

            RecalculateHltv(state, currentDate);

            if (state.ActiveRuleset != null && state.ActiveRuleset.HasVrsRanking)
            {
                RecalculateVrs(state, currentDate);
            }
            else
            {
                for (int i = 0; i < state.Teams.Count; i++)
                {
                    Team t = state.Teams[i];
                    t.VrsPoints = 0.0;
                    t.VrsBountyOfferedPts = 0.0;
                    t.VrsBountyCollectedPts = 0.0;
                    t.VrsOpponentNetworkPts = 0.0;
                    t.VrsLanWinsPts = 0.0;
                    t.VrsH2HAdjustmentPts = 0.0;
                }
            }
        }

        private static void RecalculateHltv(WorldState state, GameDate currentDate)
        {
            var teamMap = new Dictionary<string, Team>(StringComparer.Ordinal);
            var achRaw = new Dictionary<string, double>(StringComparer.Ordinal);
            var formRaw = new Dictionary<string, double>(StringComparer.Ordinal);
            var lanRaw = new Dictionary<string, double>(StringComparer.Ordinal);
            var lanCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var coreResetCache = new Dictionary<string, GameDate?>(StringComparer.Ordinal);

            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                teamMap[t.Id] = t;
                achRaw[t.Id] = BaselineTierAch(t.Tier);
                formRaw[t.Id] = 45.0; // neutral starting baseline
                lanRaw[t.Id] = 0.0;
                lanCounts[t.Id] = 0;
                coreResetCache[t.Id] = GameDate.TryParse(t.CoreResetDateIso, out GameDate cr) ? cr : (GameDate?)null;
            }

            // 1. Achievements (365d) + LAN Events (180d)
            for (int i = state.RankingEventLog.Count - 1; i >= 0; i--)
            {
                RankingEventResultEntry ev = state.RankingEventLog[i];
                if (!teamMap.TryGetValue(ev.TeamId, out Team team)) continue;
                if (!GameDate.TryParse(ev.DateIso, out GameDate evDate)) continue;

                GameDate? reset = coreResetCache[team.Id];
                if (reset.HasValue && evDate < reset.Value) continue;

                int daysAgo = Math.Max(0, evDate.DaysUntil(currentDate));
                if (daysAgo > 365) continue;

                double decay365 = HltvDecay(daysAgo, 365);
                double tierBase = EventTierWeight(ev.Tier);
                double placeMult = PlacementMultiplier(ev.Placement);
                double pts = tierBase * placeMult * decay365 * Math.Max(0.2f, team.HltvRosterRetention);

                achRaw[team.Id] = Math.Min(500.0, achRaw[team.Id] + pts);

                if (ev.IsLan && daysAgo <= 180 && lanCounts[team.Id] < 10)
                {
                    lanCounts[team.Id]++;
                    double decay180 = HltvDecay(daysAgo, 180);
                    double lanPts = tierBase * 0.72 * placeMult * decay180 * Math.Max(0.2f, team.HltvRosterRetention);
                    lanRaw[team.Id] = Math.Min(300.0, lanRaw[team.Id] + lanPts);
                }
            }

            // 2. Form (last 60d matches) + LAN match contribution
            for (int i = state.RankingMatchLog.Count - 1; i >= 0; i--)
            {
                RankingMatchEntry m = state.RankingMatchLog[i];
                if (!GameDate.TryParse(m.DateIso, out GameDate mDate)) continue;

                int daysAgo = Math.Max(0, mDate.DaysUntil(currentDate));
                if (daysAgo > 180) continue;

                double decay60 = daysAgo <= 60 ? HltvDecay(daysAgo, 60) : 0.0;
                double lanMult = m.IsLan ? 1.0 : 0.55;
                double tierBonus = 0.85 + (int)m.Tier * 0.12;

                if (teamMap.TryGetValue(m.WinnerTeamId, out Team w))
                {
                    GameDate? reset = coreResetCache[w.Id];
                    if (!reset.HasValue || mDate >= reset.Value)
                    {
                        if (daysAgo <= 60)
                        {
                            formRaw[w.Id] = Math.Min(200.0, formRaw[w.Id] + 15.0 * lanMult * tierBonus * decay60);
                        }
                        if (m.IsLan && lanCounts[w.Id] < 10)
                        {
                            lanRaw[w.Id] = Math.Min(300.0, lanRaw[w.Id] + 16.0 * HltvDecay(daysAgo, 180) * Math.Max(0.2f, w.HltvRosterRetention));
                        }
                    }
                }

                if (teamMap.TryGetValue(m.LoserTeamId, out Team l))
                {
                    GameDate? reset = coreResetCache[l.Id];
                    if (!reset.HasValue || mDate >= reset.Value)
                    {
                        if (daysAgo <= 60)
                        {
                            formRaw[l.Id] = Math.Max(5.0, formRaw[l.Id] - 8.5 * lanMult * decay60);
                        }
                    }
                }
            }

            // 3. Normalize to 1000-point HLTV cap
            double maxRaw = 820.0;
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                double total = achRaw[t.Id] + formRaw[t.Id] + lanRaw[t.Id];
                if (total > maxRaw) maxRaw = total;
            }

            double scale = 1000.0 / maxRaw;
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                double a = achRaw[t.Id] * scale;
                double f = formRaw[t.Id] * scale;
                double l = lanRaw[t.Id] * scale;
                double total = Math.Max(5.0, Math.Min(1000.0, a + f + l));

                t.HltvAchievementsPts = Math.Round(a, 1);
                t.HltvFormPts = Math.Round(f, 1);
                t.HltvLanPts = Math.Round(l, 1);
                t.HltvPoints = Math.Round(total, 1);
            }
        }

        private static void RecalculateVrs(WorldState state, GameDate currentDate)
        {
            var teamMap = new Dictionary<string, Team>(StringComparer.Ordinal);
            var bountyOffered = new Dictionary<string, double>(StringComparer.Ordinal);
            var prizeAccum = new Dictionary<string, double>(StringComparer.Ordinal);
            var bountyCollectedRaw = new Dictionary<string, double>(StringComparer.Ordinal);
            var lanWinsRaw = new Dictionary<string, double>(StringComparer.Ordinal);
            var coreResetCache = new Dictionary<string, GameDate?>(StringComparer.Ordinal);

            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                teamMap[t.Id] = t;
                prizeAccum[t.Id] = 0.0;
                bountyOffered[t.Id] = BaselineVrsTierOffered(t.Tier);
                bountyCollectedRaw[t.Id] = 0.0;
                lanWinsRaw[t.Id] = 0.0;
                coreResetCache[t.Id] = GameDate.TryParse(t.CoreResetDateIso, out GameDate cr) ? cr : (GameDate?)null;
            }

            // 1. Bounty Offered (180-day decayed prize pool earnings)
            for (int i = 0; i < state.RankingEventLog.Count; i++)
            {
                RankingEventResultEntry ev = state.RankingEventLog[i];
                if (!teamMap.TryGetValue(ev.TeamId, out Team team)) continue;
                if (!GameDate.TryParse(ev.DateIso, out GameDate evDate)) continue;

                GameDate? reset = coreResetCache[team.Id];
                if (reset.HasValue && evDate < reset.Value) continue;

                int daysAgo = Math.Max(0, evDate.DaysUntil(currentDate));
                if (daysAgo > 180) continue;

                double w = VrsDecay180(daysAgo);
                prizeAccum[team.Id] += ev.PrizeWon * w;
            }

            foreach (KeyValuePair<string, Team> pair in teamMap)
            {
                double decayedPrize = prizeAccum[pair.Key];
                double fromPrize = 210.0 * Math.Log10(1.0 + decayedPrize / 3500.0);
                bountyOffered[pair.Key] = Math.Min(650.0, bountyOffered[pair.Key] + fromPrize);
            }

            // 2. Bounty Collected + LAN Wins + Opponent Network (180d window)
            var recentMatches = new List<(RankingMatchEntry Match, int DaysAgo, double Weight)>();
            var rawBeatScore = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (string id in teamMap.Keys) rawBeatScore[id] = 0.0;

            for (int i = 0; i < state.RankingMatchLog.Count; i++)
            {
                RankingMatchEntry m = state.RankingMatchLog[i];
                if (!GameDate.TryParse(m.DateIso, out GameDate mDate)) continue;
                int daysAgo = Math.Max(0, mDate.DaysUntil(currentDate));
                if (daysAgo > 180) continue;

                double w = VrsDecay180(daysAgo);
                recentMatches.Add((m, daysAgo, w));

                if (teamMap.ContainsKey(m.WinnerTeamId) && teamMap.ContainsKey(m.LoserTeamId))
                {
                    GameDate? reset = coreResetCache[m.WinnerTeamId];
                    if (!reset.HasValue || mDate >= reset.Value)
                    {
                        double loserOffered = bountyOffered[m.LoserTeamId];
                        bountyCollectedRaw[m.WinnerTeamId] += w * loserOffered * 0.35;
                        lanWinsRaw[m.WinnerTeamId] += w * (m.IsLan ? (m.Tier == TournamentTier.Major ? 34.0 : 22.0) : 7.0);
                        rawBeatScore[m.WinnerTeamId] += w * (35.0 + loserOffered * 0.25);
                    }
                }
            }

            // 2-pass Opponent Network propagation (beating opponents who themselves beat strong opponents)
            var oppNetworkRaw = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (string id in teamMap.Keys) oppNetworkRaw[id] = 0.0;

            for (int pass = 0; pass < 2; pass++)
            {
                var nextNetwork = new Dictionary<string, double>(StringComparer.Ordinal);
                foreach (string id in teamMap.Keys) nextNetwork[id] = 0.0;

                for (int i = 0; i < recentMatches.Count; i++)
                {
                    (RankingMatchEntry m, int _, double w) = recentMatches[i];
                    if (!teamMap.ContainsKey(m.WinnerTeamId) || !teamMap.ContainsKey(m.LoserTeamId)) continue;
                    double oppStrength = pass == 0 ? rawBeatScore[m.LoserTeamId] : oppNetworkRaw[m.LoserTeamId] + rawBeatScore[m.LoserTeamId] * 0.5;
                    nextNetwork[m.WinnerTeamId] += w * Math.Min(180.0, oppStrength * 0.22);
                }

                oppNetworkRaw = nextNetwork;
            }

            // 3. Combine VRS Seed Score
            var seedScores = new Dictionary<string, double>(StringComparer.Ordinal);
            var h2hAdj = new Dictionary<string, double>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, Team> pair in teamMap)
            {
                string id = pair.Key;
                double bo = bountyOffered[id];
                double bc = 320.0 * (1.0 - Math.Exp(-bountyCollectedRaw[id] / 380.0));
                double on = 280.0 * (1.0 - Math.Exp(-oppNetworkRaw[id] / 320.0));
                double lw = 280.0 * (1.0 - Math.Exp(-lanWinsRaw[id] / 210.0));

                pair.Value.VrsBountyOfferedPts = Math.Round(bo, 1);
                pair.Value.VrsBountyCollectedPts = Math.Round(bc, 1);
                pair.Value.VrsOpponentNetworkPts = Math.Round(on, 1);
                pair.Value.VrsLanWinsPts = Math.Round(lw, 1);

                seedScores[id] = 320.0 + bo + bc + on + lw;
                h2hAdj[id] = 0.0;
            }

            // 4. Iterative Head-to-Head Adjustment (3 passes)
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < recentMatches.Count; i++)
                {
                    (RankingMatchEntry m, int _, double w) = recentMatches[i];
                    if (!seedScores.ContainsKey(m.WinnerTeamId) || !seedScores.ContainsKey(m.LoserTeamId)) continue;

                    double rW = seedScores[m.WinnerTeamId] + h2hAdj[m.WinnerTeamId];
                    double rL = seedScores[m.LoserTeamId] + h2hAdj[m.LoserTeamId];
                    double expectedW = 1.0 / (1.0 + Math.Pow(10.0, (rL - rW) / 400.0));
                    double lanScale = m.IsLan ? 1.25 : 0.70;
                    double delta = 22.0 * w * lanScale * (1.0 - expectedW);

                    h2hAdj[m.WinnerTeamId] += delta;
                    h2hAdj[m.LoserTeamId] -= delta * 0.80;
                }
            }

            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                double adj = Math.Max(-260.0, Math.Min(360.0, h2hAdj[t.Id]));
                t.VrsH2HAdjustmentPts = Math.Round(adj, 1);
                t.VrsPoints = Math.Round(Math.Max(50.0, Math.Min(2200.0, seedScores[t.Id] + adj)), 1);
            }
        }

        private static void PruneOldEntries(WorldState state, GameDate currentDate)
        {
            for (int i = state.RankingMatchLog.Count - 1; i >= 0; i--)
            {
                if (!GameDate.TryParse(state.RankingMatchLog[i].DateIso, out GameDate d) ||
                    d.DaysUntil(currentDate) > 365)
                {
                    state.RankingMatchLog.RemoveAt(i);
                }
            }

            for (int i = state.RankingEventLog.Count - 1; i >= 0; i--)
            {
                if (!GameDate.TryParse(state.RankingEventLog[i].DateIso, out GameDate d) ||
                    d.DaysUntil(currentDate) > 365)
                {
                    state.RankingEventLog.RemoveAt(i);
                }
            }
        }

        private static double HltvDecay(int daysAgo, int windowDays)
        {
            if (daysAgo <= 30) return 1.0;
            double t = Math.Min(1.0, (daysAgo - 30.0) / Math.Max(1.0, windowDays - 30.0));
            return Math.Max(0.10, Math.Pow(1.0 - t, 1.35));
        }

        private static double VrsDecay180(int daysAgo)
        {
            if (daysAgo <= 30) return 1.0;
            if (daysAgo >= 180) return 0.0;
            return Math.Max(0.0, 1.0 - (daysAgo - 30.0) / 150.0);
        }

        private static double EventTierWeight(TournamentTier tier)
        {
            switch (tier)
            {
                case TournamentTier.Major: return 340.0;
                case TournamentTier.InternationalChampionship: return 220.0;
                case TournamentTier.LanEvent: return 145.0;
                case TournamentTier.OnlineLeague: return 75.0;
                case TournamentTier.Qualifier: return 55.0;
                case TournamentTier.RegionalCup: return 45.0;
                default: return 22.0;
            }
        }

        private static double PlacementMultiplier(int placement)
        {
            switch (placement)
            {
                case 1: return 1.00;
                case 2: return 0.62;
                case 3: return 0.40;
                case 4: return 0.26;
                default: return 0.14;
            }
        }

        private static double BaselineTierAch(TeamTier tier)
        {
            switch (tier)
            {
                case TeamTier.Tier1: return 95.0;
                case TeamTier.Tier2: return 40.0;
                case TeamTier.Tier3: return 15.0;
                default: return 4.0;
            }
        }

        private static double BaselineVrsTierOffered(TeamTier tier)
        {
            switch (tier)
            {
                case TeamTier.Tier1: return 140.0;
                case TeamTier.Tier2: return 85.0;
                case TeamTier.Tier3: return 45.0;
                default: return 20.0;
            }
        }
    }
}
