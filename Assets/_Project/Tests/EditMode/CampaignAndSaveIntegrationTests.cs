using System;
using System.IO;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Organization;
using CSManager.Domain.World;
using CSManager.Simulation;

namespace CSManager.Tests.EditMode
{
    public sealed class CampaignAndSaveIntegrationTests
    {
        [Test]
        public void CreateCampaign_2012Vs2025_ScalesTeamCountAndRuleset()
        {
            CampaignSession session2012 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Dawn 2012",
                Seed = 20120821UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2012-08-21",
                SelectedExistingOrgTemplateId = "org_natus_nova"
            });

            Assert.AreEqual(60, session2012.State.Teams.Count);
            Assert.AreEqual(15, session2012.CurrentRuleset.RoundsPerHalf);
            Assert.IsFalse(session2012.CurrentRuleset.HasVrsRanking);
            Organization player2012 = session2012.GetPlayerOrganization();
            Assert.NotNull(player2012);
            Assert.AreEqual("Natus Nova", player2012.Name);
            Assert.AreEqual("Natus Vincere (NAVI)", player2012.InspiredBy);

            CampaignSession session2025 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Modern Custom",
                Seed = 20250101UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2025-01-01",
                CustomOrgName = "Cyber Wolves",
                CustomOrgTag = "CW",
                CustomRegion = EsportsRegion.CIS,
                Difficulty = StartDifficulty.Challenger
            });

            Assert.AreEqual(300, session2025.State.Teams.Count);
            Assert.AreEqual(12, session2025.CurrentRuleset.RoundsPerHalf);
            Assert.IsTrue(session2025.CurrentRuleset.IsCs2Engine);
            Assert.IsTrue(session2025.CurrentRuleset.HasVrsRanking);
            Assert.AreEqual("Cyber Wolves", session2025.GetPlayerOrganization().Name);
        }

        [Test]
        public void CampaignSession_FastForwardAcrossMilestones_UpdatesRulesetAndNews()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Timeline Run",
                Seed = 42UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2023-09-20",
                CustomOrgName = "Test Club",
                CustomOrgTag = "TST"
            });

            Assert.AreEqual(15, session.CurrentRuleset.RoundsPerHalf);
            Assert.IsFalse(session.CurrentRuleset.IsCs2Engine);

            // First pause hits the scheduled day-3 briefing (2023-09-23)
            FastForwardResult firstStop = session.FastForwardTo(new GameDate(2023, 10, 5));
            Assert.AreEqual(FastForwardStopReason.InterruptedByEvent, firstStop.StopReason);
            Assert.AreEqual(new GameDate(2023, 9, 23), firstStop.EndDate);

            // Resuming fast-forward hits the CS2 & MR12 milestone on 2023-09-27
            FastForwardResult secondStop = session.FastForwardTo(new GameDate(2023, 10, 5));
            Assert.AreEqual(FastForwardStopReason.InterruptedByCallback, secondStop.StopReason);
            Assert.AreEqual(new GameDate(2023, 9, 27), secondStop.EndDate);
            Assert.IsTrue(session.CurrentRuleset.IsCs2Engine);
            Assert.AreEqual(12, session.CurrentRuleset.RoundsPerHalf);
            Assert.IsTrue(session.State.NewsFeed.Exists(n => n.Id == "news_ms_ms_2023_cs2_mr12"));
        }

        [Test]
        public void LocalFileSaveRepository_RoundTrip_PreservesWorldState()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "CSManagerTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var serializer = new DataContractJsonSaveSerializer();
                var pipeline = new SaveMigrationPipeline(WorldState.CurrentSchemaVersion);
                var repo = new LocalFileSaveRepository(tempDir, serializer, pipeline);

                CampaignSession original = CampaignSession.CreateNew(new CampaignCreateConfig
                {
                    CampaignName = "Save Test",
                    Seed = 777UL,
                    StartMode = CareerStartMode.ExistingOrganization,
                    StartDateIso = "2018-01-01",
                    SelectedExistingOrgTemplateId = "org_astral_union"
                });

                original.FastForwardDays(10, respectInterruptingEvents: false);
                WorldState exported = original.ExportWorldState();

                repo.Save("slot_alpha", exported.CampaignName, exported.CurrentDateIso, false, exported);
                var slots = repo.ListSlots();
                Assert.AreEqual(1, slots.Count);
                Assert.AreEqual("Save Test", slots[0].CampaignName);

                WorldState loaded = repo.Load<WorldState>("slot_alpha");
                CampaignSession restored = CampaignSession.LoadFromState(loaded);

                Assert.AreEqual(original.CurrentDate, restored.CurrentDate);
                Assert.AreEqual(original.State.Teams.Count, restored.State.Teams.Count);
                Assert.AreEqual(original.GetPlayerOrganization().Name, restored.GetPlayerOrganization().Name);
                Assert.AreEqual(original.CurrentRuleset.RoundsPerHalf, restored.CurrentRuleset.RoundsPerHalf);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }
    }
}
