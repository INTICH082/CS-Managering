using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Analytics;
using CSManager.Simulation.Players;

namespace CSManager.Tests.EditMode
{
    public sealed class AnalyticsTests
    {
        [Test]
        public void AnalyticsService_BuildOrgSnapshot_AggregatesMapsWinRateAndFinances()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Analytics Check",
                Seed = 8001UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            Team myTeam = session.GetPlayerMainTeam();
            Team opp = session.State.Teams.Find(t => t.Id != myTeam.Id);
            session.PlayMatchSeries(myTeam, opp, SeriesFormat.Bo3);

            OrgAnalyticsSnapshot snap = AnalyticsService.BuildOrgSnapshot(session.State, session.State.PlayerOrgId, session.CurrentDate);

            Assert.Greater(snap.TeamEffectiveRating, 50f);
            Assert.Greater(snap.TotalRosterMarketValue, 0);
            Assert.Greater(snap.MonthlyPayroll, 0);
            Assert.AreEqual(1, snap.RecentMatchesCount);
            Assert.AreEqual(session.CurrentRuleset.ActiveMapPool.Count, snap.MapStats.Count);
            Assert.GreaterOrEqual(snap.FinancialTrend.Count, 1);
        }

        [Test]
        public void AnalyticsService_AnalyzeOpponent_RecommendsValidVetoMapsAndStar()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Opponent Dossier",
                Seed = 8002UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_spirit_cis"
            });

            Team myTeam = session.GetPlayerMainTeam();
            Team opp = session.State.Teams.Find(t => t.Id != myTeam.Id && t.Tier == TeamTier.Tier1);
            OpponentDossier dossier = AnalyticsService.AnalyzeOpponent(session.State, myTeam, opp);

            Assert.IsFalse(string.IsNullOrEmpty(dossier.StarPlayerName));
            Assert.Greater(dossier.StarPlayerRating, 60f);
            Assert.Contains(dossier.RecommendedPickMapId, session.CurrentRuleset.ActiveMapPool);
            Assert.Contains(dossier.RecommendedBanMapId, session.CurrentRuleset.ActiveMapPool);
            Assert.IsFalse(string.IsNullOrEmpty(dossier.AiStrategyNote));
        }

        [Test]
        public void AnalyticsService_ComparePlayers_Produces14StatMetrics()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Player Compare",
                Seed = 8003UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_natus_nova"
            });

            List<Player> starters = TeamRosterService.GetTeamPlayers(session.State, session.GetPlayerMainTeam().Id);
            PlayerComparisonPair pair = AnalyticsService.ComparePlayers(starters[0], starters[1]);

            Assert.AreEqual(14, pair.StatDiffs.Count);
            Assert.AreEqual("Overall", pair.StatDiffs[0].StatName);
        }
    }
}
