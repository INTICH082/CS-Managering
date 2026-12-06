using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.MatchEngine;
using CSManager.Simulation.Persistence;

namespace CSManager.Tests.EditMode
{
    public sealed class MatchEngineTests
    {
        [Test]
        public void SimulateMap_RespectsMr15AndMr12RulesAndValidEvents()
        {
            CampaignSession s2012 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "MR15 Test",
                Seed = 2012UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2012-08-21",
                SelectedExistingOrgTemplateId = "org_nordic_ninjas"
            });

            MapMatchResult mr15Map = MatchSimulator.SimulateMap(
                s2012.State,
                s2012.State.Teams[0],
                s2012.State.Teams[1],
                "de_dust2",
                s2012.CurrentRuleset,
                new SeededRandom(101UL));

            int max15 = Math.Max(mr15Map.TeamAScore, mr15Map.TeamBScore);
            Assert.GreaterOrEqual(max15, 16, "MR15 map must require at least 16 rounds to win.");
            Assert.AreNotEqual(mr15Map.TeamAScore, mr15Map.TeamBScore);
            Assert.AreEqual(10, mr15Map.PlayerStats.Count);

            foreach (RoundRecord r in mr15Map.Rounds)
            {
                Assert.Greater(r.Events.Count, 0);
                foreach (MatchEvent ev in r.Events)
                {
                    Assert.GreaterOrEqual(ev.X, 0f);
                    Assert.LessOrEqual(ev.X, 1f);
                    Assert.GreaterOrEqual(ev.Y, 0f);
                    Assert.LessOrEqual(ev.Y, 1f);
                }
            }

            CampaignSession s2025 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "MR12 Test",
                Seed = 2025UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            MapMatchResult mr12Map = MatchSimulator.SimulateMap(
                s2025.State,
                s2025.State.Teams[0],
                s2025.State.Teams[1],
                "de_mirage",
                s2025.CurrentRuleset,
                new SeededRandom(202UL));

            int max12 = Math.Max(mr12Map.TeamAScore, mr12Map.TeamBScore);
            Assert.GreaterOrEqual(max12, 13, "MR12 map must require at least 13 rounds to win.");
            Assert.AreNotEqual(mr12Map.TeamAScore, mr12Map.TeamBScore);
        }

        [Test]
        public void SimulateSeries_IsDeterministicForSameSeed()
        {
            var cfg = new CampaignCreateConfig
            {
                CampaignName = "Deterministic Bo3",
                Seed = 777UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_spirit_cis"
            };

            CampaignSession s1 = CampaignSession.CreateNew(cfg);
            CampaignSession s2 = CampaignSession.CreateNew(cfg);

            MatchSimulationResult res1 = MatchSimulator.SimulateSeries(
                s1.State, s1.State.Teams[0], s1.State.Teams[1], SeriesFormat.Bo3, s1.CurrentDate, new SeededRandom(555UL), "m1");
            MatchSimulationResult res2 = MatchSimulator.SimulateSeries(
                s2.State, s2.State.Teams[0], s2.State.Teams[1], SeriesFormat.Bo3, s2.CurrentDate, new SeededRandom(555UL), "m1");

            Assert.AreEqual(res1.WinnerTeamId, res2.WinnerTeamId);
            Assert.AreEqual(res1.Maps.Count, res2.Maps.Count);
            for (int i = 0; i < res1.Maps.Count; i++)
            {
                Assert.AreEqual(res1.Maps[i].MapId, res2.Maps[i].MapId);
                Assert.AreEqual(res1.Maps[i].TeamAScore, res2.Maps[i].TeamAScore);
                Assert.AreEqual(res1.Maps[i].TeamBScore, res2.Maps[i].TeamBScore);
                Assert.AreEqual(res1.Maps[i].PlayerStats[0].Kills, res2.Maps[i].PlayerStats[0].Kills);
            }
        }

        [Test]
        public void MatchEngine_Tier1DominatesAmateurOver100Maps()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Skill Balance",
                Seed = 9001UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            Team tier1 = session.State.Teams.Find(t => t.Tier == TeamTier.Tier1);
            Team amateur = session.State.Teams.Find(t => t.Tier == TeamTier.Amateur);
            Assert.NotNull(tier1);
            Assert.NotNull(amateur);

            var rng = new SeededRandom(314159UL);
            int tier1Wins = 0;
            for (int i = 0; i < 100; i++)
            {
                MapMatchResult map = MatchSimulator.SimulateMap(
                    session.State, tier1, amateur, "de_mirage", session.CurrentRuleset, rng);
                if (map.WinnerTeamId == tier1.Id) tier1Wins++;
            }

            Assert.GreaterOrEqual(tier1Wins, 85, $"Expected Tier1 to win >=85/100 against Amateur, won {tier1Wins}.");
        }

        [Test]
        public void CampaignSession_PlayMatchSeries_UpdatesHistoryAndCommentary()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Live Broadcast",
                Seed = 888UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_natus_nova"
            });

            Team myTeam = session.GetPlayerMainTeam();
            Team opponent = session.State.Teams.Find(t => t.Id != myTeam.Id && t.Tier == TeamTier.Tier1);

            MatchSimulationResult result = session.PlayMatchSeries(myTeam, opponent, SeriesFormat.Bo3);
            Assert.AreEqual(1, session.State.RecentMatches.Count);
            Assert.GreaterOrEqual(result.Maps.Count, 2);

            List<CommentaryLine> commentary = LiveCommentaryGenerator.BuildMapCommentary(result.Maps[0]);
            Assert.Greater(commentary.Count, 20);
            Assert.IsTrue(commentary.Exists(c => c.IsHighlight));
        }

        [Test]
        public void SaveMigration_V2ToV3_AddsRecentMatches()
        {
            var serializer = new DataContractJsonSaveSerializer();
            var v2State = new WorldState
            {
                SchemaVersion = 2,
                CampaignId = "cmp_v2",
                CampaignName = "Stage 2 Save",
                CurrentDateIso = "2025-01-10",
                RecentMatches = null
            };

            var pipeline = new SaveMigrationPipeline(
                WorldState.CurrentSchemaVersion,
                new ISaveMigration[]
                {
                    new WorldStateV1ToV2Migration(serializer),
                    new WorldStateV2ToV3Migration(serializer)
                });

            SaveEnvelope upgraded = pipeline.MigrateToCurrent(new SaveEnvelope
            {
                SchemaVersion = 2,
                PayloadJson = serializer.Serialize(v2State)
            });

            WorldState migrated = serializer.Deserialize<WorldState>(upgraded.PayloadJson);
            Assert.AreEqual(3, upgraded.SchemaVersion);
            Assert.NotNull(migrated.RecentMatches);
        }
    }
}
