using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.Finance;
using CSManager.Domain.Media;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Media;
using CSManager.Simulation.Persistence;
using CSManager.Simulation.Players;

namespace CSManager.Tests.EditMode
{
    public sealed class BusinessAndMediaTests
    {
        [Test]
        public void FinanceService_SponsorsLoansAndMonthlyLedger_GenerateReports()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Finance Ledger",
                Seed = 7001UL,
                StartMode = CareerStartMode.CreateYourOrganization,
                StartDateIso = "2025-01-15",
                CustomOrgName = "Ledger Club",
                CustomOrgTag = "LDC",
                Difficulty = Domain.Common.StartDifficulty.Challenger
            });

            Organization org = session.GetPlayerOrganization();
            Assert.Greater(org.SponsorOffers.Count, 0);
            Assert.IsTrue(FinanceService.SignSponsorOffer(session.State, org.Id, org.SponsorOffers[0].Id, session.CurrentDate, out _));

            // Loan test
            double preLoanBal = org.Balance;
            Assert.IsTrue(FinanceService.TakeLoan(session.State, org.Id, 50_000, 12, session.CurrentDate, out _));
            Assert.AreEqual(preLoanBal + 50_000, org.Balance);
            Assert.AreEqual(1, org.Loans.Count);

            // Fast-forward past 1st of next month (2025-02-01)
            session.FastForwardTo(new GameDate(2025, 2, 2), respectInterruptingEvents: false);

            Assert.Greater(org.FinancialReports.Count, 0);
            MonthlyFinancialReport feb = org.FinancialReports[0];
            Assert.AreEqual("2025-02", feb.MonthKey);
            Assert.Greater(feb.SponsorIncome, 0);
            Assert.Greater(feb.SalariesExpense, 0);
            Assert.Greater(feb.LoanPayments, 0);

            Assert.IsTrue(FinanceService.RepayLoanEarly(session.State, org.Id, org.Loans[0].Id, out _));
            Assert.AreEqual(0, org.Loans.Count);
        }

        [Test]
        public void FinanceService_AcademyAndFacilities_RecruitAndPromoteToMain()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Academy Test",
                Seed = 7002UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_mousesport_eu"
            });

            Organization org = session.GetPlayerOrganization();
            Assert.IsTrue(FinanceService.UpgradeFacility(session.State, org.Id, FacilityType.TrainingFacility, session.CurrentDate, session.Rng, out _));
            Assert.AreEqual(2, org.Infrastructure.TrainingFacilityLevel);

            Assert.IsTrue(FinanceService.UpgradeFacility(session.State, org.Id, FacilityType.YouthAcademy, session.CurrentDate, session.Rng, out _));
            Assert.AreEqual(1, org.Infrastructure.YouthAcademyLevel);
            Assert.IsFalse(string.IsNullOrEmpty(org.AcademyTeamId));

            Assert.IsTrue(FinanceService.RecruitAcademyProspect(session.State, org.Id, session.CurrentDate, session.Rng, out _));
            List<Player> juniors = TeamRosterService.GetTeamPlayers(session.State, org.AcademyTeamId);
            Assert.AreEqual(1, juniors.Count);
            Assert.AreEqual(RosterStatus.Academy, juniors[0].Status);

            Assert.IsTrue(FinanceService.PromoteAcademyPlayerToMain(session.State, org.Id, juniors[0].Id, out _));
            Assert.AreEqual(org.TeamIds[0], juniors[0].TeamId);
            Assert.AreNotEqual(RosterStatus.Academy, juniors[0].Status);
        }

        [Test]
        public void MediaService_PostsInterviewsAndAds_GrowFanBaseAndReactions()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Media Test",
                Seed = 7003UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_g2_samurai"
            });

            Organization org = session.GetPlayerOrganization();
            int initialFans = org.FanBase;
            int initialPosts = session.State.SocialFeed.Count;

            SocialPost p1 = MediaService.PublishPost(session.State, org.Id, SocialPostType.SponsorActivation, "New gear drop!", session.CurrentDate, session.Rng);
            SocialPost p2 = MediaService.ConductInterview(session.State, org.Id, InterviewTone.BoldTrashTalk, session.CurrentDate, session.Rng);
            Assert.IsTrue(MediaService.RunAdCampaign(session.State, org.Id, 20_000, session.CurrentDate, session.Rng, out _));

            Assert.NotNull(p1);
            Assert.NotNull(p2);
            Assert.Greater(p2.SampleReactions.Count, 0);
            Assert.Greater(org.FanBase, initialFans);
            Assert.GreaterOrEqual(session.State.SocialFeed.Count, initialPosts + 3);
        }

        [Test]
        public void SaveMigration_V6ToV7_PopulatesFinanceAndMedia()
        {
            var serializer = new DataContractJsonSaveSerializer();
            var v6State = new WorldState
            {
                SchemaVersion = 6,
                CampaignId = "cmp_v6",
                CampaignName = "Stage 6 Save",
                CurrentDateIso = "2025-01-20",
                SocialFeed = null,
                Organizations = new List<Organization>
                {
                    new Organization { Id = "o1", Name = "Org", Infrastructure = null, Sponsors = null, Loans = null, Media = null }
                }
            };

            var pipeline = new SaveMigrationPipeline(
                WorldState.CurrentSchemaVersion,
                new ISaveMigration[]
                {
                    new WorldStateV1ToV2Migration(serializer),
                    new WorldStateV2ToV3Migration(serializer),
                    new WorldStateV3ToV4Migration(serializer),
                    new WorldStateV4ToV5Migration(serializer),
                    new WorldStateV5ToV6Migration(serializer),
                    new WorldStateV6ToV7Migration(serializer),
                    new WorldStateV7ToV8Migration(serializer),
                    new WorldStateV8ToV9Migration(serializer)
                });

            SaveEnvelope upgraded = pipeline.MigrateToCurrent(new SaveEnvelope
            {
                SchemaVersion = 6,
                PayloadJson = serializer.Serialize(v6State)
            });

            WorldState migrated = serializer.Deserialize<WorldState>(upgraded.PayloadJson);
            Assert.AreEqual(WorldState.CurrentSchemaVersion, upgraded.SchemaVersion);
            Assert.NotNull(migrated.SocialFeed);
            Assert.NotNull(migrated.RankingMatchLog);
            Assert.NotNull(migrated.Organizations[0].Infrastructure);
            Assert.NotNull(migrated.Organizations[0].Sponsors);
            Assert.NotNull(migrated.Organizations[0].Media);
        }
    }
}
