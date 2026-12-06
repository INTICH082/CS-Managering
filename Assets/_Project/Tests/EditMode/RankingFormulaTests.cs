using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;

namespace CSManager.Tests.EditMode
{
    public sealed class RankingFormulaTests
    {
        [Test]
        public void HltvFormula_Respects1000CapSubscoresAndThreeManCoreRule()
        {
            CampaignSession session = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "HLTV Test",
                Seed = 20190101UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2019-01-01",
                SelectedExistingOrgTemplateId = "org_astral_union"
            });

            Team myTeam = session.GetPlayerMainTeam();
            Assert.IsNotNull(myTeam);

            // In 2019, VRS must be inactive (0), HLTV must be active (<= 1000)
            Assert.AreEqual(0.0, myTeam.VrsPoints);
            foreach (Team t in session.State.Teams)
            {
                Assert.LessOrEqual(t.HltvPoints, 1000.0);
                Assert.GreaterOrEqual(t.HltvPoints, 5.0);
            }

            // Record a Major championship and LAN wins -> boosts Achievements + LANs
            var major = new Tournament
            {
                Id = "trn_major_test",
                Name = "Katowice Major",
                Tier = TournamentTier.Major,
                PrizePool = 1000000
            };
            RankingService.RecordTournamentPlacement(session.State, session.CurrentDate, major, myTeam, 1, 500000);
            RankingService.RecalculateAll(session.State, session.CurrentDate);

            double peakPts = myTeam.HltvPoints;
            Assert.Greater(myTeam.HltvAchievementsPts, 0.0);
            Assert.Greater(myTeam.HltvLanPts, 0.0);
            Assert.LessOrEqual(peakPts, 1000.0);

            // Break the 3-man core (replace 3 starters at once)
            Assert.GreaterOrEqual(myTeam.StarterSlots.Count, 5);
            myTeam.StarterSlots[0].PlayerId = "new_sub_1";
            myTeam.StarterSlots[1].PlayerId = "new_sub_2";
            myTeam.StarterSlots[2].PlayerId = "new_sub_3";
            RankingService.RecalculateAll(session.State, session.CurrentDate.AddDays(1));

            Assert.Less(myTeam.HltvRosterRetention, 0.5f);
            Assert.Less(myTeam.HltvPoints, peakPts);
        }

        [Test]
        public void VrsFormula_ComputesBountyCollectedNetworkLanAndHeadToHead()
        {
            var date = new GameDate(2025, 6, 1);
            var state = new WorldState
            {
                CurrentDateIso = date.ToIsoString(),
                ActiveRuleset = new EraRuleset
                {
                    EraName = "CS2 2025",
                    HasVrsRanking = true,
                    EconomyScaleMultiplier = 1.0f
                }
            };

            var champ = new Team { Id = "t_champ", Name = "Champ", Tag = "CHP", Tier = TeamTier.Tier1 };
            var underdog = new Team { Id = "t_dog", Name = "Underdog", Tag = "DOG", Tier = TeamTier.Tier3 };
            var bystander = new Team { Id = "t_idle", Name = "Idle", Tag = "IDL", Tier = TeamTier.Tier3 };
            state.Teams.AddRange(new[] { champ, underdog, bystander });

            var major = new Tournament { Id = "trn_m", Name = "Austin Major", Tier = TournamentTier.Major, PrizePool = 1250000 };
            RankingService.RecordTournamentPlacement(state, date.AddDays(-10), major, champ, 1, 500000);
            RankingService.RecalculateAll(state, date);

            double dogBefore = underdog.VrsPoints;
            Assert.Greater(champ.VrsBountyOfferedPts, underdog.VrsBountyOfferedPts);

            // Underdog upsets the Major champion on LAN!
            RankingService.RecordMatch(state, date, underdog, champ, isLan: true, TournamentTier.LanEvent, 250000, recalculateNow: true);

            Assert.Greater(underdog.VrsBountyCollectedPts, 0.0);
            Assert.Greater(underdog.VrsLanWinsPts, 0.0);
            Assert.Greater(underdog.VrsH2HAdjustmentPts, 0.0);
            Assert.Greater(underdog.VrsPoints, dogBefore);
            Assert.Greater(underdog.VrsPoints, bystander.VrsPoints);

            // Verify 180-day VRS window decay removes old results
            RankingService.RecalculateAll(state, date.AddDays(185));
            Assert.AreEqual(0.0, underdog.VrsBountyCollectedPts);
            Assert.AreEqual(0.0, underdog.VrsLanWinsPts);
        }
    }
}
