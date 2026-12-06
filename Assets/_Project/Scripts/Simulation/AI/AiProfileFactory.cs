using System;
using CSManager.Core.Random;
using CSManager.Domain.AI;
using CSManager.Domain.Organization;

namespace CSManager.Simulation.AI
{
    public static class AiProfileFactory
    {
        public static AiOrganizationProfile CreateForOrganization(Organization org, IRandom rng)
        {
            if (org == null) return new AiOrganizationProfile();

            AiGoal goal;
            AiTransferPolicy policy;
            AiFinancialStrategy finance;
            int ambition;
            int risk;

            if (org.Reputation >= 850)
            {
                goal = AiGoal.WinMajor;
                ambition = rng.Range(80, 98);
                finance = org.Balance > 1_500_000 ? AiFinancialStrategy.AggressiveGrowth : AiFinancialStrategy.Sustainable;
                risk = rng.Range(55, 85);

                if (org.Id.Contains("falcons") || org.Id.Contains("faze") || org.Id.Contains("g2"))
                    policy = AiTransferPolicy.BuySuperstars;
                else if (org.Id.Contains("spirit") || org.Id.Contains("mousesport") || org.Id.Contains("natus"))
                    policy = AiTransferPolicy.DevelopYouth;
                else
                    policy = AiTransferPolicy.Balanced;
            }
            else if (org.Reputation >= 650)
            {
                goal = AiGoal.ReachTop10;
                ambition = rng.Range(60, 82);
                finance = AiFinancialStrategy.Sustainable;
                risk = rng.Range(40, 70);
                policy = rng.Chance(0.45) ? AiTransferPolicy.DevelopYouth : AiTransferPolicy.Balanced;
            }
            else if (org.Reputation >= 350)
            {
                goal = AiGoal.EstablishTop30;
                ambition = rng.Range(40, 68);
                finance = rng.Chance(0.35) ? AiFinancialStrategy.FrugalSurvival : AiFinancialStrategy.Sustainable;
                risk = rng.Range(30, 60);
                policy = rng.Chance(0.5) ? AiTransferPolicy.MoneyballValue : AiTransferPolicy.RegionalCore;
            }
            else
            {
                goal = rng.Chance(0.5) ? AiGoal.DevelopAndSell : AiGoal.SurviveFinancially;
                ambition = rng.Range(25, 55);
                finance = AiFinancialStrategy.FrugalSurvival;
                risk = rng.Range(15, 45);
                policy = AiTransferPolicy.MoneyballValue;
            }

            return new AiOrganizationProfile
            {
                Goal = goal,
                TransferPolicy = policy,
                FinancialStrategy = finance,
                Ambition = ambition,
                RiskTolerance = risk,
                PreferRegionalTalent = policy == AiTransferPolicy.RegionalCore || rng.Chance(0.45),
                RosterConfidence = rng.Range(60f, 85f)
            };
        }
    }
}
