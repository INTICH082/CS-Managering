using System;
using System.Collections.Generic;
using CSManager.Domain.Finance;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.World;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Simulation.Analytics
{
    public sealed class MapAnalyticsRow
    {
        public string MapId { get; set; }
        public string DisplayName { get; set; }
        public float Comfort { get; set; }
        public float CtBias { get; set; }
        public int TimesPlayedInRecent { get; set; }
    }

    public sealed class OpponentDossier
    {
        public string TeamId { get; set; }
        public string TeamName { get; set; }
        public float EffectiveRating { get; set; }
        public float TeamSynergy { get; set; }
        public string StarPlayerName { get; set; }
        public float StarPlayerRating { get; set; }
        public string BestMapId { get; set; }
        public string WeakestMapId { get; set; }
        public string RecommendedBanMapId { get; set; }
        public string RecommendedPickMapId { get; set; }
        public string AiStrategyNote { get; set; }
    }

    public sealed class PlayerComparisonPair
    {
        public Player PlayerA { get; set; }
        public Player PlayerB { get; set; }
        public List<(string StatName, float ValueA, float ValueB)> StatDiffs { get; set; } = new List<(string, float, float)>();
    }

    public sealed class OrgAnalyticsSnapshot
    {
        public float TeamEffectiveRating { get; set; }
        public float AverageFatigue { get; set; }
        public float AverageMorale { get; set; }
        public float AverageAge { get; set; }
        public double TotalRosterMarketValue { get; set; }
        public double MonthlyPayroll { get; set; }
        public float TrainingEfficiencyPercent { get; set; }
        public int RecentMatchesCount { get; set; }
        public int RecentWins { get; set; }
        public List<MapAnalyticsRow> MapStats { get; set; } = new List<MapAnalyticsRow>();
        public List<MonthlyFinancialReport> FinancialTrend { get; set; } = new List<MonthlyFinancialReport>();
    }

    /// <summary>
    /// Aggregates player, team, map, opponent, training, and financial analytics from WorldState.
    /// </summary>
    public static class AnalyticsService
    {
        public static OrgAnalyticsSnapshot BuildOrgSnapshot(WorldState state, string orgId, Core.Time.GameDate currentDate)
        {
            var snap = new OrgAnalyticsSnapshot();
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null || org.TeamIds.Count == 0) return snap;

            Team mainTeam = state.Teams.Find(t => t.Id == org.TeamIds[0]);
            if (mainTeam == null) return snap;

            TeamEvaluationSummary eval = TeamRosterService.EvaluateTeam(state, mainTeam);
            snap.TeamEffectiveRating = eval.EffectiveRating;

            List<Player> roster = TeamRosterService.GetTeamPlayers(state, mainTeam.Id);
            float fatigueSum = 0f;
            float moraleSum = 0f;
            float ageSum = 0f;
            for (int i = 0; i < roster.Count; i++)
            {
                Player p = roster[i];
                fatigueSum += p.Fatigue;
                moraleSum += p.Morale;
                ageSum += currentDate.CalculateAge(Core.Time.GameDate.Parse(p.BirthDateIso));
                snap.TotalRosterMarketValue += p.MarketValue;
                if (p.Contract != null) snap.MonthlyPayroll += p.Contract.MonthlySalary;
            }

            if (roster.Count > 0)
            {
                snap.AverageFatigue = fatigueSum / roster.Count;
                snap.AverageMorale = moraleSum / roster.Count;
                snap.AverageAge = ageSum / roster.Count;
            }

            StaffModifierSummary mods = StaffService.GetModifiers(state, org.Id);
            int facilityLvl = org.Infrastructure != null ? org.Infrastructure.TrainingFacilityLevel : 1;
            snap.TrainingEfficiencyPercent = mods.TrainingEfficiencyMultiplier * (1f + (facilityLvl - 1) * 0.08f) * 100f;

            // Map pool breakdown
            List<string> pool = state.ActiveRuleset?.ActiveMapPool ?? new List<string>();
            for (int i = 0; i < pool.Count; i++)
            {
                string mapId = pool[i];
                MapGraph graph = MapGraphCatalog.GetMap(mapId);
                MapComfortEntry comfort = mainTeam.MapComforts.Find(c => c.MapId == mapId);
                int played = 0;
                for (int m = 0; m < state.RecentMatches.Count; m++)
                {
                    MatchSummaryRecord rec = state.RecentMatches[m];
                    if ((rec.TeamAId == mainTeam.Id || rec.TeamBId == mainTeam.Id) &&
                        rec.MapScoresSummary != null &&
                        rec.MapScoresSummary.IndexOf(graph.DisplayName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        played++;
                    }
                }

                snap.MapStats.Add(new MapAnalyticsRow
                {
                    MapId = mapId,
                    DisplayName = graph.DisplayName,
                    Comfort = comfort != null ? comfort.Comfort : 60f,
                    CtBias = graph.CtBias,
                    TimesPlayedInRecent = played
                });
            }
            snap.MapStats.Sort((a, b) => b.Comfort.CompareTo(a.Comfort));

            // Recent match win rate
            for (int i = 0; i < state.RecentMatches.Count; i++)
            {
                MatchSummaryRecord rec = state.RecentMatches[i];
                if (rec.TeamAId == mainTeam.Id || rec.TeamBId == mainTeam.Id)
                {
                    snap.RecentMatchesCount++;
                    if (rec.WinnerTeamId == mainTeam.Id) snap.RecentWins++;
                }
            }

            // Financial trend
            if (org.FinancialReports != null)
            {
                snap.FinancialTrend.AddRange(org.FinancialReports);
            }
            MonthlyFinancialReport forecast = FinanceService.ForecastMonthlyReport(state, org, currentDate);
            snap.FinancialTrend.Insert(0, forecast);

            return snap;
        }

        public static OpponentDossier AnalyzeOpponent(WorldState state, Team playerTeam, Team opponent)
        {
            var dossier = new OpponentDossier
            {
                TeamId = opponent.Id,
                TeamName = $"{opponent.Name} [{opponent.Tag}]",
                TeamSynergy = opponent.TeamSynergy
            };

            TeamEvaluationSummary eval = TeamRosterService.EvaluateTeam(state, opponent);
            dossier.EffectiveRating = eval.EffectiveRating;

            List<Player> players = TeamRosterService.GetTeamPlayers(state, opponent.Id);
            Player star = null;
            for (int i = 0; i < players.Count; i++)
            {
                if (star == null || players[i].OverallRating > star.OverallRating) star = players[i];
            }
            if (star != null)
            {
                dossier.StarPlayerName = $"{star.Nickname} ({star.PrimaryRole})";
                dossier.StarPlayerRating = star.OverallRating;
            }

            // Find opponent best/worst maps and recommend veto
            float bestOpp = -1f;
            float worstOpp = 999f;
            float bestAdvantage = -999f;
            float worstDisadvantage = 999f;
            List<string> pool = state.ActiveRuleset?.ActiveMapPool ?? new List<string>();

            for (int i = 0; i < pool.Count; i++)
            {
                string mapId = pool[i];
                float oppComf = GetComfort(opponent, mapId);
                float myComf = playerTeam != null ? GetComfort(playerTeam, mapId) : 60f;
                float diff = myComf - oppComf;

                if (oppComf > bestOpp) { bestOpp = oppComf; dossier.BestMapId = mapId; }
                if (oppComf < worstOpp) { worstOpp = oppComf; dossier.WeakestMapId = mapId; }
                if (diff > bestAdvantage) { bestAdvantage = diff; dossier.RecommendedPickMapId = mapId; }
                if (diff < worstDisadvantage) { worstDisadvantage = diff; dossier.RecommendedBanMapId = mapId; }
            }

            Organization oppOrg = state.Organizations.Find(o => o.Id == opponent.OrganizationId);
            dossier.AiStrategyNote = oppOrg?.AiProfile != null
                ? $"{oppOrg.AiProfile.Goal} / {oppOrg.AiProfile.TransferPolicy}"
                : "Standard Circuit Org";

            return dossier;
        }

        public static PlayerComparisonPair ComparePlayers(Player a, Player b)
        {
            var pair = new PlayerComparisonPair { PlayerA = a, PlayerB = b };
            if (a == null || b == null) return pair;

            pair.StatDiffs.Add(("Overall", a.OverallRating, b.OverallRating));
            pair.StatDiffs.Add(("Potential", a.Potential, b.Potential));
            pair.StatDiffs.Add(("Aim", a.Gameplay.Aim, b.Gameplay.Aim));
            pair.StatDiffs.Add(("Reflexes", a.Gameplay.Reflexes, b.Gameplay.Reflexes));
            pair.StatDiffs.Add(("Crosshair", a.Gameplay.CrosshairPlacement, b.Gameplay.CrosshairPlacement));
            pair.StatDiffs.Add(("Game Sense", a.Gameplay.GameSense, b.Gameplay.GameSense));
            pair.StatDiffs.Add(("Positioning", a.Gameplay.Positioning, b.Gameplay.Positioning));
            pair.StatDiffs.Add(("Utility", a.Gameplay.UtilityUsage, b.Gameplay.UtilityUsage));
            pair.StatDiffs.Add(("Clutch", a.Gameplay.Clutch, b.Gameplay.Clutch));
            pair.StatDiffs.Add(("Entry", a.Gameplay.EntryFragging, b.Gameplay.EntryFragging));
            pair.StatDiffs.Add(("Trading", a.Gameplay.Trading, b.Gameplay.Trading));
            pair.StatDiffs.Add(("Comms", a.Gameplay.Communication, b.Gameplay.Communication));
            pair.StatDiffs.Add(("Consistency", a.Gameplay.Consistency, b.Gameplay.Consistency));
            pair.StatDiffs.Add(("Stress Res.", a.Mental.StressResistance, b.Mental.StressResistance));
            return pair;
        }

        private static float GetComfort(Team team, string mapId)
        {
            MapComfortEntry entry = team.MapComforts?.Find(c => c.MapId == mapId);
            return entry != null ? entry.Comfort : 60f;
        }
    }
}
