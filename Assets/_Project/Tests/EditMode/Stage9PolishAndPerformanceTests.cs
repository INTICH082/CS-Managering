using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Finance;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Media;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Media;
using CSManager.Simulation.Persistence;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Tests.EditMode
{
    public sealed class Stage9PolishAndPerformanceTests
    {
        [Test]
        public void FullCareerArc_2012To2025_AllSystemsInteractAndSaveLoadRoundTrips()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Golden Road",
                Seed = 20122025UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2012-08-21",
                CustomOrgName = "Polaris Five",
                CustomOrgTag = "PLR",
                CustomRegion = EsportsRegion.Europe,
                Difficulty = StartDifficulty.ProContender
            });

            Assert.AreEqual(15, session.CurrentRuleset.RoundsPerHalf);
            Assert.AreEqual(60, session.State.Teams.Count);

            Organization org = session.GetPlayerOrganization();
            Team mainTeam = session.GetPlayerMainTeam();

            // Staff + Finance + Academy + Media + Match
            StaffMember coach = StaffService.GetFreeAgentStaff(session.State, StaffRole.HeadCoach)[0];
            Assert.IsTrue(StaffService.HireStaff(session.State, org.Id, coach.Id, out _));
            Assert.IsTrue(FinanceService.UpgradeFacility(session.State, org.Id, FacilityType.YouthAcademy, session.CurrentDate, session.Rng, out _));
            Assert.IsTrue(FinanceService.RecruitAcademyProspect(session.State, org.Id, session.CurrentDate, session.Rng, out _));

            Player junior = TeamRosterService.GetTeamPlayers(session.State, org.AcademyTeamId)[0];
            Assert.IsTrue(FinanceService.PromoteAcademyPlayerToMain(session.State, org.Id, junior.Id, out _));
            Assert.IsTrue(TeamRosterService.PromoteSubToStarter(session.State, mainTeam.Id, junior.Id, mainTeam.StarterSlots[4].PlayerId));

            MediaService.PublishPost(session.State, org.Id, SocialPostType.TransferAnnouncement, "Academy talent promoted!", session.CurrentDate, session.Rng);
            MatchSimulationResult series = session.PlayMatchSeries(mainTeam, session.State.Teams[1], SeriesFormat.Bo3);
            Assert.GreaterOrEqual(series.Maps.Count, 2);

            // Fast-forward through 2013 Major -> 2023 CS2 MR12 -> 2025 VRS
            session.FastForwardTo(new GameDate(2025, 2, 1), respectInterruptingEvents: false);

            Assert.AreEqual(12, session.CurrentRuleset.RoundsPerHalf);
            Assert.IsTrue(session.CurrentRuleset.IsCs2Engine);
            Assert.IsTrue(session.CurrentRuleset.HasMajorSystem);
            Assert.IsTrue(session.CurrentRuleset.HasVrsRanking);
            Assert.AreEqual(300, session.State.Teams.Count);
            Assert.Greater(session.State.CompletedTournaments.Count, 10);
            Assert.Greater(org.FinancialReports.Count, 10);

            // Full round-trip save & load
            string tempDir = Path.Combine(Path.GetTempPath(), "CSManagerE2E_" + Guid.NewGuid().ToString("N"));
            try
            {
                var serializer = new DataContractJsonSaveSerializer();
                var pipeline = new SaveMigrationPipeline(WorldState.CurrentSchemaVersion);
                var repo = new LocalFileSaveRepository(tempDir, serializer, pipeline);

                WorldState exported = session.ExportWorldState();
                repo.Save("e2e_2025", exported.CampaignName, exported.CurrentDateIso, false, exported);

                WorldState loaded = repo.Load<WorldState>("e2e_2025");
                CampaignSession restored = CampaignSession.LoadFromState(loaded);

                Assert.AreEqual(session.CurrentDate, restored.CurrentDate);
                Assert.AreEqual(300, restored.State.Teams.Count);
                Assert.AreEqual(12, restored.CurrentRuleset.RoundsPerHalf);
                Assert.AreEqual("Polaris Five", restored.GetPlayerOrganization().Name);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
            }
        }

        [Test]
        public void PerformanceBenchmark_OneYear300TeamWorld_CompletesQuickly()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Perf Bench",
                Seed = 90909UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2025-01-01"
            });

            var sw = Stopwatch.StartNew();
            session.FastForwardDays(365, respectInterruptingEvents: false);
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, 8000, $"365-day 300-team simulation took too long: {sw.ElapsedMilliseconds} ms.");
        }

        [Test]
        public void EndlessLoop_2026To2030_ContinuesTournamentsAcademyRetirementsAndBoundedState()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Endless 2026+",
                Seed = 20262030UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2026-01-01",
                CustomOrgName = "Future Five",
                CustomOrgTag = "FUT",
                CustomRegion = EsportsRegion.Europe,
                Difficulty = StartDifficulty.ProContender
            });

            Assert.AreEqual(300, session.State.Teams.Count);
            Assert.IsTrue(session.CurrentRuleset.HasVrsRanking);
            Assert.AreEqual(12, session.CurrentRuleset.RoundsPerHalf);

            session.FastForwardTo(new GameDate(2030, 1, 1), respectInterruptingEvents: false);

            Assert.AreEqual(new GameDate(2030, 1, 1), session.CurrentDate);
            Assert.IsTrue(session.State.TriggeredMilestoneIds.Contains("ms_2026_global_circuit"), "ms_2026_global_circuit missing");
            Assert.IsTrue(session.State.TriggeredMilestoneIds.Contains("ms_2026_endless_era"), "ms_2026_endless_era missing");
            Assert.IsTrue(session.State.ActiveRuleset.ActiveMapPool.Contains("de_anubis"), "de_anubis missing from map pool");

            Assert.AreEqual(300, session.State.Teams.Count);
            int fullStarterTeams = session.State.Teams.Count(t => t.StarterSlots.Count == 5);
            Assert.GreaterOrEqual(fullStarterTeams, 299);

            Assert.GreaterOrEqual(session.State.CompletedTournaments.Count, 20);
            Assert.IsTrue(session.State.CompletedTournaments.Any(t => t.EndDateIso.StartsWith("2029-")), "No completed tournaments in 2029");
            Assert.GreaterOrEqual(session.State.ActiveTournaments.Count, 1);

            Assert.IsTrue(session.State.Players.Any(p => p.Id.StartsWith("ply_grad_2029_")), "No 2029 academy graduates found");
            Assert.IsTrue(session.State.Players.Any(p => p.Status == RosterStatus.Retired || p.Id.StartsWith("ply_regen_")), "No retired or regen players found");

            Assert.LessOrEqual(session.State.NewsFeed.Count, 160);
            Assert.LessOrEqual(session.State.CompletedTournaments.Count, 210);
        }
    }
}
