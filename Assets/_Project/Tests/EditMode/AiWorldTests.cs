using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.AI;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Persistence;
using CSManager.Simulation.Transfers;

namespace CSManager.Tests.EditMode
{
    public sealed class AiWorldTests
    {
        [Test]
        public void AiWorld_RepairsIncompleteRosterNextDay()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "AI Repair",
                Seed = 1111UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2025-01-01"
            });

            Team aiTeam = session.State.Teams.Find(t => t.OrganizationId != session.State.PlayerOrgId && t.StarterSlots.Count == 5);
            Assert.NotNull(aiTeam);

            string removedPlayerId = aiTeam.StarterSlots[2].PlayerId;
            TransferService.ReleasePlayer(session.State, aiTeam.OrganizationId, removedPlayerId, session.CurrentDate);
            Assert.AreEqual(4, aiTeam.StarterSlots.Count);

            session.AdvanceOneDay();
            Assert.AreEqual(5, aiTeam.StarterSlots.Count, "AI must autonomously repair incomplete 5-man roster.");
        }

        [Test]
        public void AiWorld_UtilityDecisionAndMemoryEvaluation_AdaptAfterSlump()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "AI Memory",
                Seed = 2222UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2025-01-01"
            });

            // Pick a mid-tier AI org with budget that has clear upgrade candidates in free agency/market
            Organization aiOrg = session.State.Organizations.Find(
                o => !o.IsPlayerControlled && o.AiProfile != null && o.Reputation >= 400 && o.Reputation <= 720 && o.Balance > 150_000);
            Assert.NotNull(aiOrg);

            aiOrg.AiProfile.RosterConfidence = 25f;
            aiOrg.AiProfile.ConsecutivePoorWeeks = 4;
            aiOrg.AiProfile.LastMajorMoveDateIso = string.Empty;

            // Advance 75 days so staggered AI slice fires and later evaluates the 45-day memory outcome
            session.FastForwardDays(75, respectInterruptingEvents: false);

            Assert.Greater(aiOrg.AiProfile.Memory.Count, 0, "AI organization should record decisions into memory.");
            Assert.IsTrue(
                aiOrg.AiProfile.Memory.Exists(m => m.Outcome != AiDecisionOutcome.Pending),
                "AI decision memory older than 45 days must be evaluated.");
        }

        [Test]
        public void AiWorld_MultiYearSimulation_RemainsSolventAndActiveAcrossScene()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "3 Year World Sim",
                Seed = 3333UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2025-01-01"
            });

            // Simulate 3 full years (1095 days) across 300 teams & 1650+ players
            session.FastForwardDays(1095, respectInterruptingEvents: false);

            foreach (Team team in session.State.Teams)
            {
                Assert.AreEqual(5, team.StarterSlots.Count, $"Team {team.Name} lost 5-man roster after 3 years.");
            }

            foreach (Organization org in session.State.Organizations)
            {
                Assert.IsFalse(double.IsNaN(org.Balance));
                if (!org.IsPlayerControlled)
                {
                    Assert.GreaterOrEqual(org.Balance, 0.0, $"AI org {org.Name} fell below zero balance.");
                }
            }

            int freeAgents = session.State.Players.FindAll(p => p.Status == RosterStatus.FreeAgent).Count;
            Assert.GreaterOrEqual(freeAgents, 25, "Free agent pool should remain replenished.");
        }

        [Test]
        public void AiWorld_HistoricalExpansionFrom2012To2018_ActivatesNewOrgs()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Era Expansion",
                Seed = 4444UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2012-08-21"
            });

            Assert.AreEqual(60, session.State.Teams.Count);
            Assert.IsFalse(session.State.Organizations.Exists(o => o.Id == "org_astral_union"));

            // Advance into 2018 (triggers 2013, 2014, 2017 milestones raising target count and activating historical orgs)
            session.FastForwardTo(new GameDate(2018, 2, 1), respectInterruptingEvents: false);

            Assert.Greater(session.State.Teams.Count, 60);
            Assert.IsTrue(session.State.Organizations.Exists(o => o.Id == "org_astral_union"));
        }

        [Test]
        public void SaveMigration_V4ToV5_PopulatesAiProfiles()
        {
            var serializer = new DataContractJsonSaveSerializer();
            var v4State = new WorldState
            {
                SchemaVersion = 4,
                CampaignId = "cmp_v4",
                CampaignName = "Stage 4 Save",
                CurrentDateIso = "2025-01-15",
                Organizations = new List<Organization>
                {
                    new Organization { Id = "o1", Name = "Rival", Reputation = 700, Balance = 500_000, IsPlayerControlled = false, AiProfile = null }
                }
            };

            var pipeline = new SaveMigrationPipeline(
                WorldState.CurrentSchemaVersion,
                new ISaveMigration[]
                {
                    new WorldStateV1ToV2Migration(serializer),
                    new WorldStateV2ToV3Migration(serializer),
                    new WorldStateV3ToV4Migration(serializer),
                    new WorldStateV4ToV5Migration(serializer)
                });

            SaveEnvelope upgraded = pipeline.MigrateToCurrent(new SaveEnvelope
            {
                SchemaVersion = 4,
                PayloadJson = serializer.Serialize(v4State)
            });

            WorldState migrated = serializer.Deserialize<WorldState>(upgraded.PayloadJson);
            Assert.AreEqual(5, upgraded.SchemaVersion);
            Assert.NotNull(migrated.Organizations[0].AiProfile);
        }
    }
}
