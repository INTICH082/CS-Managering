using System;
using System.Collections.Generic;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Players;
using CSManager.Domain.Tactics;

namespace CSManager.Simulation.MatchEngine
{
    internal sealed class MatchPlayerRuntime
    {
        public Player Player;
        public PlayerRole AssignedRole;
        public string TeamId;
        public int Money;
        public WeaponTier Weapon;
        public bool HasArmor;
        public bool HasHelmet;
        public bool HasDefuseKit;
        public int UtilityCharges;
        public bool Alive;
        public int Health;
        public float BlindSecondsRemaining;
        public string CurrentZoneId;
        public int KillsThisRound;
        public bool AssistedOrTradedThisRound;
    }

    internal sealed class TeamEconomyState
    {
        public string TeamId;
        public int LossStreak; // 0..4 ($1400 -> $1900 -> $2400 -> $2900 -> $3400)
        public int ConsecutiveLossesOnSide;
    }

    /// <summary>
    /// Handles Counter-Strike per-round cash flow, loss bonus, survival carryover, and tactical buy decisions.
    /// </summary>
    internal static class RoundEconomyEngine
    {
        public const int MaxMoney = 16000;
        public const int PistolStartMoney = 800;
        public const int OvertimeStartMoney = 10000;

        public static void ResetForHalf(List<MatchPlayerRuntime> players, TeamEconomyState eco, int startMoney)
        {
            eco.LossStreak = 1; // CS2/CS:GO modern baseline: 1st loss yields $1900 unless pistol reset
            eco.ConsecutiveLossesOnSide = 0;

            for (int i = 0; i < players.Count; i++)
            {
                MatchPlayerRuntime p = players[i];
                p.Money = startMoney;
                p.Weapon = WeaponTier.Pistol;
                p.HasArmor = false;
                p.HasHelmet = false;
                p.HasDefuseKit = false;
                p.UtilityCharges = 0;
            }
        }

        public static RoundBuyType ExecuteBuyPhase(
            List<MatchPlayerRuntime> players,
            MatchSide side,
            bool isPistolRound,
            bool isUrgentRound,
            out int startMoneySum,
            out int equipValueSum,
            EconomyDirective economyStyle = EconomyDirective.Standard)
        {
            startMoneySum = 0;
            equipValueSum = 0;

            for (int i = 0; i < players.Count; i++)
            {
                startMoneySum += players[i].Money;
            }

            int avgMoney = players.Count > 0 ? startMoneySum / players.Count : 0;
            RoundBuyType buyType;

            int fullBuyThreshold = economyStyle == EconomyDirective.DisciplinedEco ? 4300 : 4100;
            int forceThreshold = economyStyle == EconomyDirective.AggressiveForce ? 2000 : (economyStyle == EconomyDirective.DisciplinedEco ? 3300 : 2500);

            if (isPistolRound)
            {
                buyType = RoundBuyType.Pistol;
            }
            else if (avgMoney >= fullBuyThreshold)
            {
                buyType = RoundBuyType.FullBuy;
            }
            else if (avgMoney >= forceThreshold || isUrgentRound)
            {
                buyType = avgMoney >= 3100 ? RoundBuyType.HalfBuy : RoundBuyType.ForceBuy;
            }
            else
            {
                buyType = RoundBuyType.Eco;
            }

            for (int i = 0; i < players.Count; i++)
            {
                MatchPlayerRuntime p = players[i];

                if (buyType == RoundBuyType.Pistol)
                {
                    if (p.Money >= 650 && (p.AssignedRole == PlayerRole.EntryFragger || p.AssignedRole == PlayerRole.AWPer))
                    {
                        p.Money -= 650;
                        p.HasArmor = true;
                    }
                    else if (side == MatchSide.CT && p.AssignedRole == PlayerRole.Support && p.Money >= 400)
                    {
                        p.Money -= 400;
                        p.HasDefuseKit = true;
                        if (p.Money >= 300)
                        {
                            p.Money -= 300;
                            p.UtilityCharges = 1;
                        }
                    }
                    else if (p.Money >= 500)
                    {
                        p.Money -= 500;
                        p.UtilityCharges = 2;
                    }
                }
                else if (buyType == RoundBuyType.FullBuy)
                {
                    BuyArmor(p, side, fullHelmet: true);

                    bool wantsAwp = p.AssignedRole == PlayerRole.AWPer && p.Weapon != WeaponTier.SniperAwp;
                    int awpCost = 4750;
                    if (wantsAwp && p.Money >= awpCost)
                    {
                        p.Money -= awpCost;
                        p.Weapon = WeaponTier.SniperAwp;
                    }
                    else if (p.Weapon < WeaponTier.MainRifle)
                    {
                        int rifleCost = side == MatchSide.T ? 2700 : 2900;
                        if (p.Money >= rifleCost)
                        {
                            p.Money -= rifleCost;
                            p.Weapon = WeaponTier.MainRifle;
                        }
                        else if (p.Money >= 1800)
                        {
                            p.Money -= 1800;
                            p.Weapon = WeaponTier.ForceRifle;
                        }
                    }

                    BuyUtility(p, side, maxCharges: 4);
                }
                else if (buyType == RoundBuyType.HalfBuy || buyType == RoundBuyType.ForceBuy)
                {
                    if (p.Weapon < WeaponTier.ForceRifle)
                    {
                        if (p.Money >= 2700)
                        {
                            p.Money -= 2700;
                            p.Weapon = WeaponTier.MainRifle;
                            BuyArmor(p, side, fullHelmet: false);
                        }
                        else if (p.Money >= 1850)
                        {
                            p.Money -= 1850;
                            p.Weapon = WeaponTier.ForceRifle;
                            BuyArmor(p, side, fullHelmet: false);
                        }
                        else if (p.Money >= 1250)
                        {
                            p.Money -= 1250;
                            p.Weapon = WeaponTier.LightSmg;
                            BuyArmor(p, side, fullHelmet: false);
                        }
                    }
                    else
                    {
                        BuyArmor(p, side, fullHelmet: true);
                    }

                    BuyUtility(p, side, maxCharges: 2);
                }
                else // Eco
                {
                    // Keep money for next full buy, allow occasional upgraded pistol if excess cash
                    if (p.Weapon == WeaponTier.Pistol && p.Money >= 2500)
                    {
                        p.Money -= 500;
                        p.UtilityCharges = Math.Max(p.UtilityCharges, 1);
                    }
                }

                equipValueSum += EstimateEquipmentValue(p);
            }

            return buyType;
        }

        public static void AwardRoundEndCash(
            List<MatchPlayerRuntime> winners,
            TeamEconomyState winnerEco,
            List<MatchPlayerRuntime> losers,
            TeamEconomyState loserEco,
            RoundEndReason reason,
            MatchSide loserSide,
            bool bombWasPlanted)
        {
            int winReward = (reason == RoundEndReason.BombExploded || reason == RoundEndReason.BombDefused) ? 3500 : 3250;
            winnerEco.LossStreak = Math.Max(0, winnerEco.LossStreak - 1);
            winnerEco.ConsecutiveLossesOnSide = 0;

            for (int i = 0; i < winners.Count; i++)
            {
                winners[i].Money = Math.Min(MaxMoney, winners[i].Money + winReward);
            }

            loserEco.LossStreak = Math.Min(4, loserEco.LossStreak + 1);
            loserEco.ConsecutiveLossesOnSide++;
            int lossReward = 1400 + loserEco.LossStreak * 500;
            if (loserSide == MatchSide.T && bombWasPlanted)
            {
                lossReward += 800;
            }

            for (int i = 0; i < losers.Count; i++)
            {
                // Saving T players on TimeExpired receive $0 in Counter-Strike rules
                bool savedOnTimeExpired = loserSide == MatchSide.T && reason == RoundEndReason.TimeExpired && losers[i].Alive;
                if (!savedOnTimeExpired)
                {
                    losers[i].Money = Math.Min(MaxMoney, losers[i].Money + lossReward);
                }
            }
        }

        public static int GetKillReward(WeaponTier weapon)
        {
            switch (weapon)
            {
                case WeaponTier.LightSmg: return 600;
                case WeaponTier.SniperAwp: return 100;
                default: return 300;
            }
        }

        public static string GetWeaponDisplayName(WeaponTier weapon, MatchSide side)
        {
            switch (weapon)
            {
                case WeaponTier.SniperAwp: return "AWP";
                case WeaponTier.MainRifle: return side == MatchSide.T ? "AK-47" : "M4A1-S";
                case WeaponTier.ForceRifle: return side == MatchSide.T ? "Galil AR" : "FAMAS";
                case WeaponTier.LightSmg: return side == MatchSide.T ? "MAC-10" : "MP9";
                default: return side == MatchSide.T ? "Glock-18" : "USP-S";
            }
        }

        private static void BuyArmor(MatchPlayerRuntime p, MatchSide side, bool fullHelmet)
        {
            if (!p.HasArmor && p.Money >= 650)
            {
                p.Money -= 650;
                p.HasArmor = true;
            }

            if (fullHelmet && p.HasArmor && !p.HasHelmet && p.Money >= 350)
            {
                p.Money -= 350;
                p.HasHelmet = true;
            }

            if (side == MatchSide.CT && !p.HasDefuseKit && p.Money >= 400 && (p.AssignedRole == PlayerRole.Support || p.AssignedRole == PlayerRole.IGL))
            {
                p.Money -= 400;
                p.HasDefuseKit = true;
            }
        }

        private static void BuyUtility(MatchPlayerRuntime p, MatchSide side, int maxCharges)
        {
            while (p.UtilityCharges < maxCharges && p.Money >= 300)
            {
                int cost = p.UtilityCharges == 0 ? 300 : (p.UtilityCharges == 1 ? 200 : 400);
                if (p.Money < cost) break;
                p.Money -= cost;
                p.UtilityCharges++;
            }
        }

        private static int EstimateEquipmentValue(MatchPlayerRuntime p)
        {
            int val = p.HasArmor ? (p.HasHelmet ? 1000 : 650) : 0;
            val += p.HasDefuseKit ? 400 : 0;
            val += p.UtilityCharges * 300;
            switch (p.Weapon)
            {
                case WeaponTier.SniperAwp: val += 4750; break;
                case WeaponTier.MainRifle: val += 2800; break;
                case WeaponTier.ForceRifle: val += 1950; break;
                case WeaponTier.LightSmg: val += 1200; break;
                default: val += 200; break;
            }
            return val;
        }
    }
}
