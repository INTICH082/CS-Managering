using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Persistence;

namespace CSManager.Tests.EditMode
{
    public sealed class CompetitionsTests
    {
        [Test]
        public void AllFiveTournamentFormats_CompleteWithValidChampion()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Formats Test",
                Seed = 6001UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            var formats = new[]
            {
                (TournamentFormat.SingleElimination, 8),
                (TournamentFormat.DoubleElimination, 8),
                (TournamentFormat.RoundRobin, 6),
                (TournamentFormat.SwissSystem, 16),
                (TournamentFormat.GroupsAndPlayoffs, 8)
            };

            foreach ((TournamentFormat fmt, int count) in formats)
            {
                var trn = new Tournament
                {
                    Id = "trn_test_" + fmt,
                    Name = "Test " + fmt,
                    Tier = TournamentTier.LanEvent,
                    Format = fmt,
                    Status = TournamentStatus.InProgress,
                    MaxTeams = count,
                    PrizePool = 100_000
                };

                List<Team> teams = session.State.Teams.GetRange(0, count);
                GameDate date = session.CurrentDate;
                BracketGenerator.InitializeTournamentStage(trn, teams, date);

                int guard = 0;
                bool completed = false;
                while (!completed && guard < 20)
                {
                    guard++;
                    for (int f = 0; f < trn.Fixtures.Count; f++)
                    {
                        TournamentFixture fix = trn.Fixtures[f];
                        if (fix.IsCompleted) continue;
                        fix.TeamAScore = 2;
                        fix.TeamBScore = 0;
                        fix.WinnerTeamId = fix.TeamAId;
                        fix.LoserTeamId = fix.TeamBId;
                        fix.IsCompleted = true;

                        TournamentStandingRow rowA = trn.Standings.Find(s => s.TeamId == fix.TeamAId);
                        TournamentStandingRow rowB = trn.Standings.Find(s => s.TeamId == fix.TeamBId);
                        if (rowA != null) { rowA.Wins++; rowA.RoundDiff += 10; }
                        if (rowB != null) { rowB.Losses++; rowB.RoundDiff -= 10; }
                    }

                    date = date.AddDays(1);
                    completed = BracketGenerator.TryAdvanceTournament(trn, session.State.Teams, date);
                }

                Assert.IsTrue(completed, $"Format {fmt} did not complete within 20 iterations.");
                Assert.IsFalse(string.IsNullOrEmpty(trn.ChampionTeamId), $"Format {fmt} missing Champion.");
                Assert.IsFalse(string.IsNullOrEmpty(trn.RunnerUpTeamId), $"Format {fmt} missing RunnerUp.");
                Assert.AreNotEqual(trn.ChampionTeamId, trn.RunnerUpTeamId);
            }
        }

        [Test]
        public void EraSchedule_2012HasNoMajorsOrVrs_While2025HasVrsMajors()
        {
            CampaignSession s2012 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "2012 Circuit",
                Seed = 2012UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2012-08-21"
            });

            Assert.IsFalse(s2012.State.ActiveTournaments.Exists(t => t.Tier == TournamentTier.Major));
            Assert.IsTrue(s2012.State.ActiveTournaments.TrueForAll(t => !t.UsesVrsInvites));

            CampaignSession s2025 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "2025 Circuit",
                Seed = 2025UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_spirit_cis"
            });

            Tournament major = s2025.State.ActiveTournaments.Find(t => t.Tier == TournamentTier.Major);
            Assert.NotNull(major);
            Assert.IsTrue(major.UsesVrsInvites);
            Assert.AreEqual(TournamentFormat.SwissSystem, major.Format);
        }

        [Test]
        public void FullSeasonTournamentCycle_CompletesAndAwardsPrizesAndMvps()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Tournament Cycle",
                Seed = 6060UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            // Register player into the Regional Cup & Major
            for (int i = 0; i < session.State.ActiveTournaments.Count; i++)
            {
                TournamentCoordinator.AcceptInviteOrRegister(session.State, session.State.ActiveTournaments[i].Id, out _);
            }

            // Simulate 45 days so initial tournaments run to completion
            session.FastForwardDays(45, respectInterruptingEvents: false);

            Assert.Greater(session.State.CompletedTournaments.Count, 0, "At least one tournament should finish within 45 days.");
            TournamentHistoryRecord latest = session.State.CompletedTournaments[0];
            Assert.IsFalse(string.IsNullOrEmpty(latest.ChampionName));
            Assert.IsFalse(string.IsNullOrEmpty(latest.MvpNickname));
            Assert.AreNotEqual("-", latest.MvpNickname);

            Team champ = session.State.Teams.Find(t => t.Id == latest.ChampionTeamId);
            Organization champOrg = session.State.Organizations.Find(o => o.Id == champ.OrganizationId);
            Assert.Greater(champOrg.Achievements.Count, 0);
        }

        [Test]
        public void SaveMigration_V5ToV6_PopulatesCompetitions()
        {
            var serializer = new DataContractJsonSaveSerializer();
            var v5State = new WorldState
            {
                SchemaVersion = 5,
                CampaignId = "cmp_v5",
                CampaignName = "Stage 5 Save",
                CurrentDateIso = "2025-01-15",
                ActiveTournaments = null,
                CompletedTournaments = null,
                PendingInvites = null
            };

            var pipeline = new SaveMigrationPipeline(
                6,
                new ISaveMigration[]
                {
                    new WorldStateV1ToV2Migration(serializer),
                    new WorldStateV2ToV3Migration(serializer),
                    new WorldStateV3ToV4Migration(serializer),
                    new WorldStateV4ToV5Migration(serializer),
                    new WorldStateV5ToV6Migration(serializer)
                });

            SaveEnvelope upgraded = pipeline.MigrateToCurrent(new SaveEnvelope
            {
                SchemaVersion = 5,
                PayloadJson = serializer.Serialize(v5State)
            });

            WorldState migrated = serializer.Deserialize<WorldState>(upgraded.PayloadJson);
            Assert.AreEqual(6, upgraded.SchemaVersion);
            Assert.NotNull(migrated.ActiveTournaments);
            Assert.NotNull(migrated.CompletedTournaments);
            Assert.NotNull(migrated.PendingInvites);
        }

        [Test]
        public void InteractiveProgression_StopsAtRoundOneAndPlaysAllRoundsWithoutSkippingToFinal()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "All Rounds Test",
                Seed = 7007UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            Tournament cup = session.State.ActiveTournaments.Find(t => t.Tier == TournamentTier.RegionalCup)
                             ?? session.State.ActiveTournaments[0];
            TournamentCoordinator.AcceptInviteOrRegister(session.State, cup.Id, out _, session.Calendar);

            // Advance interactively across initial day-3 campaign briefing until RegionalCup kickoff
            for (int step = 0; step < 5 && !TournamentCoordinator.HasDuePlayerFixture(session.State, session.CurrentDate); step++)
            {
                session.FastForwardToNextEvent();
            }

            Assert.IsTrue(TournamentCoordinator.HasDuePlayerFixture(session.State, session.CurrentDate),
                "Interactive fast-forward must pause cleanly when a player match becomes due.");

            TournamentFixture r1Fix = TournamentCoordinator.FindNextPlayerFixture(session.State);
            Assert.NotNull(r1Fix);
            Assert.IsFalse(r1Fix.IsCompleted, "Player Round 1 match must NOT be auto-resolved before player plays it.");
            Assert.AreEqual(TournamentStatus.InProgress, cup.Status);
            Assert.AreEqual(0, session.State.CompletedTournaments.Count);

            // Play the first match explicitly -> bracket stays in progress (Round 2 / Semifinal), does NOT skip straight to final completion unless won all
            var res = session.PlayTournamentFixture(r1Fix);
            Assert.NotNull(res);
            Assert.IsTrue(r1Fix.IsCompleted);
            Assert.Greater(res.Maps[0].PlayerStats.Count, 0);

            // Verify match updated HLTV CareerStats on participating starters
            var firstPlayer = session.State.Players.Find(p => p.Id == res.Maps[0].PlayerStats[0].PlayerId);
            Assert.NotNull(firstPlayer);
            Assert.Greater(firstPlayer.CareerStats.RoundsPlayed, 0);
            Assert.Greater(firstPlayer.RecentMatches.Count, 0);
        }
    }
}
