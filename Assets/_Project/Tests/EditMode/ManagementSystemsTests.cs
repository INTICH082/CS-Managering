using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Persistence;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Tactics;
using CSManager.Domain.Training;
using CSManager.Domain.Transfers;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.MatchEngine;
using CSManager.Simulation.Persistence;
using CSManager.Simulation.Staff;
using CSManager.Simulation.Tactics;
using CSManager.Simulation.Training;
using CSManager.Simulation.Transfers;

namespace CSManager.Tests.EditMode
{
    public sealed class ManagementSystemsTests
    {
        [Test]
        public void StaffService_HireAndModifiers_WorkCorrectly()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Staff Test",
                Seed = 404UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_nova_vitality"
            });

            Organization org = session.GetPlayerOrganization();
            double initialBalance = org.Balance;

            StaffMember coach = StaffService.GetFreeAgentStaff(session.State, StaffRole.HeadCoach)[0];
            StaffMember scout = StaffService.GetFreeAgentStaff(session.State, StaffRole.Scout)[0];

            Assert.IsTrue(StaffService.HireStaff(session.State, org.Id, coach.Id, out _));
            Assert.IsTrue(StaffService.HireStaff(session.State, org.Id, scout.Id, out _));

            StaffModifierSummary mods = StaffService.GetModifiers(session.State, org.Id);
            Assert.Greater(mods.TrainingEfficiencyMultiplier, 1.15f);
            Assert.Greater(mods.ScoutingSpeedMultiplier, 1.5f);
            Assert.Less(org.Balance, initialBalance);
        }

        [Test]
        public void TrainingService_ScheduleAndBootcamp_TrainPlayersAndChargeDaily()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Training Test",
                Seed = 505UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_natus_nova"
            });

            Team myTeam = session.GetPlayerMainTeam();
            Organization org = session.GetPlayerOrganization();
            Player firstStarter = session.State.Players.Find(p => p.Id == myTeam.StarterSlots[0].PlayerId);
            float aimBefore = firstStarter.Gameplay.Aim;

            for (int i = 0; i < myTeam.TrainingSchedule.Days.Count; i++)
            {
                myTeam.TrainingSchedule.Days[i].Type = TrainingType.AimTraining;
                myTeam.TrainingSchedule.Days[i].Intensity = TrainingIntensity.Intense;
            }

            double balanceBefore = org.Balance;
            Assert.IsTrue(TrainingService.StartBootcamp(session.State, org.Id, session.CurrentDate, 5, out _));

            session.FastForwardDays(6, respectInterruptingEvents: false);

            Assert.Greater(firstStarter.Gameplay.Aim, aimBefore);
            Assert.Less(org.Balance, balanceBefore);
            Assert.IsFalse(org.Bootcamp.IsActive, "5-day bootcamp should expire after 6 days.");
        }

        [Test]
        public void TacticsService_PresetAppliedToMap_DrivesMatchPistolCall()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Tactics Test",
                Seed = 606UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_spirit_cis"
            });

            Team myTeam = session.GetPlayerMainTeam();
            Team opponent = session.State.Teams.Find(t => t.Id != myTeam.Id);

            MapTacticConfig mirageCfg = TacticsService.GetMapTactic(myTeam, "de_mirage");
            mirageCfg.PistolCallT = TacticalCallT.MidSplitB;
            mirageCfg.PistolCallCT = TacticalCallCT.AggressiveMid;
            mirageCfg.EconomyStyle = EconomyDirective.AggressiveForce;

            TacticPreset preset = TacticsService.SavePreset(myTeam, "Mirage Aggro", mirageCfg);
            Assert.IsTrue(TacticsService.ApplyPresetToMap(myTeam, preset.Id, "de_anubis"));
            Assert.AreEqual(TacticalCallT.MidSplitB, TacticsService.GetMapTactic(myTeam, "de_anubis").PistolCallT);

            MapMatchResult mapRes = MatchSimulator.SimulateMap(
                session.State, myTeam, opponent, "de_mirage", session.CurrentRuleset, new SeededRandom(77UL));

            RoundRecord r1 = mapRes.Rounds[0];
            if (r1.TeamASide == MatchSide.T)
                Assert.AreEqual(TacticalCallT.MidSplitB, r1.CallT);
            else
                Assert.AreEqual(TacticalCallCT.AggressiveMid, r1.CallCT);
        }

        [Test]
        public void TransferService_ScoutingBuyoutLoanAndRelease_WorkEndToEnd()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Transfer Test",
                Seed = 707UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_falcons_sa"
            });

            Organization playerOrg = session.GetPlayerOrganization();
            Team playerTeam = session.GetPlayerMainTeam();

            // 1. Scouting fog of war
            Player target = session.State.Players.Find(p => p.Status == RosterStatus.Starter && p.OrganizationId != playerOrg.Id && p.Popularity < 650);
            Assert.NotNull(target);
            float initialKnowledge = TransferService.GetScoutingKnowledge(session.State, playerOrg.Id, target);
            Assert.Less(initialKnowledge, 50f);

            StaffMember scout = StaffService.GetFreeAgentStaff(session.State, StaffRole.Scout)[0];
            StaffService.HireStaff(session.State, playerOrg.Id, scout.Id, out _);
            TransferService.StartScouting(session.State, playerOrg.Id, target.Id, session.CurrentDate, out _);
            session.FastForwardDays(5, respectInterruptingEvents: false);
            Assert.AreEqual(100f, TransferService.GetScoutingKnowledge(session.State, playerOrg.Id, target));

            // 2. Buyout transfer
            double expectedSal = TransferService.EstimateExpectedSalary(target, playerOrg, session.State);
            double buyout = target.Contract.BuyoutClause;
            TransferActionResult buyRes = TransferService.MakeTransferOffer(
                session.State, playerOrg.Id, playerTeam.Id, target.Id, buyout, expectedSal, 2, target.PrimaryRole, session.CurrentDate, session.Rng);
            Assert.IsTrue(buyRes.Success, buyRes.Message);
            Assert.AreEqual(playerOrg.Id, target.OrganizationId);

            // 3. Loan & automatic expiry return
            Player loanTarget = session.State.Players.Find(p => p.Status == RosterStatus.Starter && p.OrganizationId != playerOrg.Id);
            string originalOrgId = loanTarget.OrganizationId;
            double loanFee = Math.Round((loanTarget.MarketValue * 0.12) / 100.0) * 100.0 + 1000.0;
            TransferActionResult loanRes = TransferService.LoanPlayer(
                session.State, playerOrg.Id, playerTeam.Id, loanTarget.Id, 1, loanFee, PlayerRole.Rifler, session.CurrentDate);
            Assert.IsTrue(loanRes.Success, loanRes.Message);
            Assert.IsTrue(loanTarget.IsOnLoan);
            Assert.AreEqual(playerOrg.Id, loanTarget.OrganizationId);

            session.FastForwardDays(33, respectInterruptingEvents: false);
            Assert.IsFalse(loanTarget.IsOnLoan);
            Assert.AreEqual(originalOrgId, loanTarget.OrganizationId);

            // 4. Release player
            TransferActionResult relRes = TransferService.ReleasePlayer(session.State, playerOrg.Id, target.Id, session.CurrentDate);
            Assert.IsTrue(relRes.Success);
            Assert.AreEqual(RosterStatus.FreeAgent, target.Status);
        }

        [Test]
        public void SaveMigration_V3ToV4_UpgradesCleanly()
        {
            var serializer = new DataContractJsonSaveSerializer();
            var v3State = new WorldState
            {
                SchemaVersion = 3,
                CampaignId = "cmp_v3",
                CampaignName = "Stage 3 Save",
                CurrentDateIso = "2025-01-15",
                StaffMembers = null,
                ActiveLoans = null,
                TransferRumors = null
            };

            var pipeline = new SaveMigrationPipeline(
                WorldState.CurrentSchemaVersion,
                new ISaveMigration[]
                {
                    new WorldStateV1ToV2Migration(serializer),
                    new WorldStateV2ToV3Migration(serializer),
                    new WorldStateV3ToV4Migration(serializer)
                });

            SaveEnvelope upgraded = pipeline.MigrateToCurrent(new SaveEnvelope
            {
                SchemaVersion = 3,
                PayloadJson = serializer.Serialize(v3State)
            });

            WorldState migrated = serializer.Deserialize<WorldState>(upgraded.PayloadJson);
            Assert.AreEqual(4, upgraded.SchemaVersion);
            Assert.NotNull(migrated.StaffMembers);
            Assert.NotNull(migrated.ActiveLoans);
            Assert.NotNull(migrated.TransferRumors);
        }
    }
}
