using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Persistence;
using CSManager.Simulation.Players;

namespace CSManager.Tests.EditMode
{
    public sealed class PlayersAndRosterTests
    {
        [Test]
        public void AllTeamsIn2012And2025_HaveFiveStartersAndHistoricalAccuracy()
        {
            CampaignSession s2012 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "2012 Check",
                Seed = 2012UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2012-08-21",
                SelectedExistingOrgTemplateId = "org_nordic_ninjas"
            });

            Assert.AreEqual(60, s2012.State.Teams.Count);
            foreach (Team team in s2012.State.Teams)
            {
                Assert.AreEqual(5, team.StarterSlots.Count, $"Team {team.Name} missing 5 starters.");
            }

            Assert.IsTrue(s2012.State.Players.Exists(p => p.Id == "ply_f0xter"));
            Assert.IsFalse(s2012.State.Players.Exists(p => p.Id == "ply_d0nk"), "2023 wonderkid must not exist in 2012.");

            CampaignSession s2025 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "2025 Check",
                Seed = 2025UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_spirit_cis"
            });

            Assert.AreEqual(300, s2025.State.Teams.Count);
            Assert.GreaterOrEqual(s2025.State.Players.Count, 1550);
            Assert.IsTrue(s2025.State.Players.Exists(p => p.Id == "ply_d0nk"));
            Assert.IsTrue(s2025.State.Players.Exists(p => p.Id == "ply_zyw0x"));
        }

        [Test]
        public void HistoricalProspect_EmergesOnDebutYearRollover()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Prospect Emergence",
                Seed = 100UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2022-12-28"
            });

            Assert.IsFalse(session.State.Players.Exists(p => p.Id == "ply_d0nk"));

            session.FastForwardDays(6, respectInterruptingEvents: false);

            Assert.IsTrue(session.State.Players.Exists(p => p.Id == "ply_d0nk"));
            Assert.IsTrue(session.State.NewsFeed.Exists(n => n.Id == "news_prospect_ply_d0nk"));
        }

        [Test]
        public void PlayerProgression_YoungGrowAndVeteransAgeIndividually()
        {
            var ruleset = HistoricalTimelineCatalog.CreateBase2012Ruleset();
            var startDate = new GameDate(2020, 1, 1);
            var rng = new SeededRandom(999UL);

            Player youngStar = PlayerFactory.CreateProceduralPlayer(
                "young_1", Domain.Common.EsportsRegion.Europe, 62f, 92f, startDate, ruleset, rng, PlayerRole.Rifler, 17);
            youngStar.Status = RosterStatus.Starter;
            youngStar.Mental.Motivation = 95f;
            youngStar.Mental.Ambition = 95f;
            youngStar.Mental.Discipline = 90f;

            Player durableVetIgl = PlayerFactory.CreateProceduralPlayer(
                "vet_high", Domain.Common.EsportsRegion.Europe, 82f, 83f, startDate, ruleset, rng, PlayerRole.IGL, 31);
            durableVetIgl.Status = RosterStatus.Starter;
            durableVetIgl.LongevityFactor = 1.35f;
            durableVetIgl.Mental.Discipline = 95f;

            Player fragileVetEntry = PlayerFactory.CreateProceduralPlayer(
                "vet_low", Domain.Common.EsportsRegion.Europe, 82f, 83f, startDate, ruleset, rng, PlayerRole.EntryFragger, 31);
            fragileVetEntry.Status = RosterStatus.Starter;
            fragileVetEntry.LongevityFactor = 0.65f;
            fragileVetEntry.Mental.Discipline = 40f;

            float youngInitial = youngStar.OverallRating;
            float durableInitialReflex = durableVetIgl.Gameplay.Reflexes;
            float fragileInitialReflex = fragileVetEntry.Gameplay.Reflexes;

            var state = new WorldState
            {
                ActiveRuleset = ruleset,
                CurrentDateIso = startDate.ToIsoString(),
                Players = new List<Player> { youngStar, durableVetIgl, fragileVetEntry }
            };

            GameDate cursor = startDate;
            for (int d = 0; d < 180; d++)
            {
                cursor = cursor.AddDays(1);
                PlayerProgressionService.ProcessDay(state, cursor, rng);
            }

            Assert.Greater(youngStar.OverallRating, youngInitial, "Young high-potential starter should improve over 180 days.");
            float durableLoss = durableInitialReflex - durableVetIgl.Gameplay.Reflexes;
            float fragileLoss = fragileInitialReflex - fragileVetEntry.Gameplay.Reflexes;
            Assert.Greater(fragileLoss, durableLoss, "Aging decline must vary individually by LongevityFactor and Discipline.");
        }

        [Test]
        public void TeamEvaluation_PenalizesMissingIglOrAwper()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Role Check",
                Seed = 55UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_natus_nova"
            });

            Team playerTeam = session.State.Teams.Find(t => t.OrganizationId == session.State.PlayerOrgId);
            TeamEvaluationSummary balanced = TeamRosterService.EvaluateTeam(session.State, playerTeam);
            Assert.IsTrue(balanced.HasIgl);
            Assert.IsTrue(balanced.HasAwper);

            // Reassign IGL slot to Rifler and verify penalty applies
            TeamRoleSlot iglSlot = playerTeam.StarterSlots.Find(s => s.AssignedRole == PlayerRole.IGL);
            TeamRosterService.SetStarterRole(session.State, playerTeam.Id, iglSlot.PlayerId, PlayerRole.Rifler);
            TeamEvaluationSummary noIgl = TeamRosterService.EvaluateTeam(session.State, playerTeam);

            Assert.IsFalse(noIgl.HasIgl);
            Assert.Less(noIgl.EffectiveRating, balanced.EffectiveRating);
        }

        [Test]
        public void SaveMigration_V1ToV2_PopulatesPlayers()
        {
            var serializer = new DataContractJsonSaveSerializer();
            var v1State = new WorldState
            {
                SchemaVersion = 1,
                CampaignId = "cmp_v1",
                CampaignName = "Legacy V1",
                Seed = 123UL,
                StartDateIso = "2014-01-01",
                CurrentDateIso = "2014-02-01",
                ActiveRuleset = HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                Teams = new List<Team>
                {
                    new Team { Id = "t1", OrganizationId = "o1", Name = "Legacy Five", Tag = "L5", Tier = TeamTier.Tier2 }
                }
            };
            v1State.Players.Clear();

            var pipeline = new SaveMigrationPipeline(2, new ISaveMigration[] { new WorldStateV1ToV2Migration(serializer) });
            var envelope = new SaveEnvelope
            {
                SchemaVersion = 1,
                PayloadJson = serializer.Serialize(v1State)
            };

            SaveEnvelope upgraded = pipeline.MigrateToCurrent(envelope);
            WorldState migrated = serializer.Deserialize<WorldState>(upgraded.PayloadJson);

            Assert.AreEqual(2, upgraded.SchemaVersion);
            Assert.AreEqual(5, migrated.Teams[0].StarterSlots.Count);
            Assert.Greater(migrated.Players.Count, 5);
        }
    }
}
