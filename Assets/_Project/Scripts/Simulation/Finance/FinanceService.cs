using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Finance;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.World;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Simulation.Finance
{
    public static class FinanceService
    {
        private static readonly (string Name, string Industry)[] SponsorPool =
        {
            ("HyperPulse Gear", "Peripherals"),
            ("VoltFuel Energy", "Energy Drinks"),
            ("ApexCloud Hosting", "Cloud & Tech"),
            ("TitanChair Pro", "Gaming Furniture"),
            ("NordicNet Fiber", "Telecom"),
            ("AetherSkins Market", "Digital Skins"),
            ("PulsePay FinTech", "Finance"),
            ("ChronoWatch Co", "Apparel & Luxury")
        };

        public static void InitializeStartingSponsors(WorldState state, Organization org, GameDate date, IRandom rng)
        {
            if (state == null || org == null) return;
            RefreshSponsorOffers(state, org, rng);

            if (org.Reputation >= 650 && org.SponsorOffers.Count > 0)
            {
                SignSponsorOffer(state, org.Id, org.SponsorOffers[0].Id, date, out _);
            }
        }

        public static void RefreshSponsorOffers(WorldState state, Organization org, IRandom rng)
        {
            if (state == null || org == null) return;
            if (org.SponsorOffers == null) org.SponsorOffers = new List<SponsorOffer>();
            org.SponsorOffers.Clear();

            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;
            float repFactor = 0.5f + (org.Reputation / 500f);
            float appealFactor = org.Media != null ? (0.75f + org.Media.SponsorAppeal / 200f) : 1.0f;

            for (int i = 0; i < 3; i++)
            {
                (string name, string industry) = SponsorPool[rng.NextInt(SponsorPool.Length)];
                double baseMonthly = Math.Round((2200.0 * repFactor * appealFactor * rng.Range(0.85f, 1.35f) * eraScale) / 50.0) * 50.0;
                double kpiBonus = Math.Round((baseMonthly * 0.45) / 50.0) * 50.0;
                int targetRank = org.Reputation >= 750 ? 15 : (org.Reputation >= 450 ? 40 : 100);

                org.SponsorOffers.Add(new SponsorOffer
                {
                    Id = "spo_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                    SponsorName = name,
                    Industry = industry,
                    MonthlyBasePayment = Math.Max(400.0, baseMonthly),
                    KpiBonusPayment = Math.Max(150.0, kpiBonus),
                    TargetMaxRank = targetRank,
                    MinMonthlyPosts = i == 0 ? 1 : 2,
                    DurationMonths = rng.Range(6, 13)
                });
            }
        }

        public static bool SignSponsorOffer(WorldState state, string orgId, string offerId, GameDate currentDate, out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null)
            {
                message = "Организация не найдена.";
                return false;
            }

            if (org.Sponsors.Count >= 3)
            {
                message = "Достигнут лимит активных спонсоров (3).";
                return false;
            }

            SponsorOffer offer = org.SponsorOffers.Find(o => o.Id == offerId);
            if (offer == null)
            {
                message = "Предложение спонсора устарело.";
                return false;
            }

            org.SponsorOffers.Remove(offer);
            org.Sponsors.Add(new SponsorDeal
            {
                Id = "deal_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                SponsorName = offer.SponsorName,
                Industry = offer.Industry,
                MonthlyBasePayment = offer.MonthlyBasePayment,
                KpiBonusPayment = offer.KpiBonusPayment,
                TargetMaxRank = offer.TargetMaxRank,
                MinMonthlyPosts = offer.MinMonthlyPosts,
                SignedDateIso = currentDate.ToIsoString(),
                ExpiryDateIso = currentDate.AddMonths(offer.DurationMonths).ToIsoString(),
                Satisfaction = 75
            });

            message = $"Подписан спонсор {offer.SponsorName} (${offer.MonthlyBasePayment:N0}/мес + KPI ${offer.KpiBonusPayment:N0}).";
            return true;
        }

        public static double GetFacilityUpgradeCost(WorldState state, FacilityType type, int currentLevel)
        {
            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;
            double base2025 = type == FacilityType.YouthAcademy ? 65_000.0 : 50_000.0;
            return Math.Round((base2025 * (currentLevel + 1) * eraScale) / 100.0) * 100.0;
        }

        public static bool UpgradeFacility(WorldState state, string orgId, FacilityType type, GameDate currentDate, IRandom rng, out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null)
            {
                message = "Организация не найдена.";
                return false;
            }

            if (org.Infrastructure == null) org.Infrastructure = new OrganizationInfrastructure();
            int curLevel = GetFacilityLevel(org.Infrastructure, type);
            if (curLevel >= 5)
            {
                message = $"{type} уже максимального 5 уровня.";
                return false;
            }

            double cost = GetFacilityUpgradeCost(state, type, curLevel);
            if (org.Balance < cost)
            {
                message = $"Недостаточно средств (нужно ${cost:N0}).";
                return false;
            }

            org.Balance -= cost;
            SetFacilityLevel(org.Infrastructure, type, curLevel + 1);

            if (type == FacilityType.YouthAcademy && string.IsNullOrEmpty(org.AcademyTeamId))
            {
                CreateAcademyTeam(state, org, currentDate, rng);
            }

            message = $"{type} улучшен до уровня {curLevel + 1} за ${cost:N0}.";
            return true;
        }

        public static bool TakeLoan(WorldState state, string orgId, double amount, int months, GameDate currentDate, out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null || amount <= 0 || months < 3 || months > 24)
            {
                message = "Некорректные параметры кредита.";
                return false;
            }

            if (org.Loans.Count >= 2)
            {
                message = "Максимум 2 активных кредита одновременно.";
                return false;
            }

            float annualRate = 0.12f;
            double totalRepay = amount * (1.0 + annualRate * (months / 12.0));
            double monthlyPayment = Math.Round((totalRepay / months) / 10.0) * 10.0;

            org.Balance += amount;
            org.Loans.Add(new DebtLoan
            {
                Id = "loan_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                PrincipalRemaining = Math.Round(totalRepay, 0),
                MonthlyPayment = monthlyPayment,
                AnnualInterestRate = annualRate,
                TakenDateIso = currentDate.ToIsoString()
            });

            message = $"Получен кредит ${amount:N0} (платёж ${monthlyPayment:N0}/мес на {months} мес).";
            return true;
        }

        public static bool RepayLoanEarly(WorldState state, string orgId, string loanId, out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            DebtLoan loan = org?.Loans.Find(l => l.Id == loanId);
            if (org == null || loan == null)
            {
                message = "Кредит не найден.";
                return false;
            }

            if (org.Balance < loan.PrincipalRemaining)
            {
                message = $"Недостаточно средств для полного погашения (${loan.PrincipalRemaining:N0}).";
                return false;
            }

            org.Balance -= loan.PrincipalRemaining;
            org.Loans.Remove(loan);
            message = $"Кредит на ${loan.PrincipalRemaining:N0} полностью погашен!";
            return true;
        }

        public static bool RecruitAcademyProspect(WorldState state, string orgId, GameDate currentDate, IRandom rng, out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null || org.Infrastructure == null || org.Infrastructure.YouthAcademyLevel <= 0)
            {
                message = "Сначала откройте Молодёжную академию в разделе Инфраструктура.";
                return false;
            }

            Team academy = state.Teams.Find(t => t.Id == org.AcademyTeamId);
            if (academy == null)
            {
                academy = CreateAcademyTeam(state, org, currentDate, rng);
            }

            if (academy.RosterPlayerIds.Count >= 6)
            {
                message = "В академии уже максимум юниоров (6). Переведите или освободите игрока.";
                return false;
            }

            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;
            double scoutingCost = Math.Round((4000.0 * eraScale) / 100.0) * 100.0;
            if (org.Balance < scoutingCost)
            {
                message = $"Нужно ${scoutingCost:N0} для набора таланта в академию.";
                return false;
            }

            org.Balance -= scoutingCost;
            var roles = (PlayerRole[])Enum.GetValues(typeof(PlayerRole));
            PlayerRole role = roles[rng.NextInt(roles.Length)];
            float baseSkill = rng.Range(46f, 58f + org.Infrastructure.YouthAcademyLevel * 2.5f);
            float potential = PlayerFactory.ClampStat(baseSkill + rng.Range(18f, 32f + org.Infrastructure.YouthAcademyLevel * 2f));

            Player prospect = PlayerFactory.CreateProceduralPlayer(
                $"ply_acad_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
                org.Region,
                baseSkill,
                potential,
                currentDate,
                state.ActiveRuleset,
                rng,
                role,
                rng.Range(15, 18));

            PlayerFactory.AssignContract(prospect, org.Id, academy.Id, RosterStatus.Academy, currentDate, state.ActiveRuleset, rng);
            prospect.Contract.MonthlySalary = Math.Max(250.0, Math.Round((prospect.Contract.MonthlySalary * 0.4) / 10.0) * 10.0);
            academy.RosterPlayerIds.Add(prospect.Id);
            state.Players.Add(prospect);

            message = $"В академию зачислен {prospect.Nickname} ({prospect.PrimaryRole}, 15-17 лет, OVR {prospect.OverallRating:F0}, POT {prospect.Potential:F0}).";
            return true;
        }

        public static bool PromoteAcademyPlayerToMain(WorldState state, string orgId, string playerId, out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            Player player = state?.Players.Find(p => p.Id == playerId);
            if (org == null || player == null || player.Status != RosterStatus.Academy)
            {
                message = "Игрок академии не найден.";
                return false;
            }

            Team academy = state.Teams.Find(t => t.Id == org.AcademyTeamId);
            Team mainTeam = org.TeamIds.Count > 0 ? state.Teams.Find(t => t.Id == org.TeamIds[0]) : null;
            if (mainTeam == null)
            {
                message = "Основная команда не найдена.";
                return false;
            }

            academy?.RosterPlayerIds.Remove(player.Id);
            academy?.StarterSlots.RemoveAll(s => s.PlayerId == player.Id);

            player.TeamId = mainTeam.Id;
            if (!mainTeam.RosterPlayerIds.Contains(player.Id)) mainTeam.RosterPlayerIds.Add(player.Id);

            if (mainTeam.StarterSlots.Count < 5)
            {
                player.Status = RosterStatus.Starter;
                mainTeam.StarterSlots.Add(new TeamRoleSlot { PlayerId = player.Id, AssignedRole = player.PrimaryRole });
            }
            else
            {
                player.Status = RosterStatus.Substitute;
            }

            message = $"{player.Nickname} переведён из академии в основу {mainTeam.Name}!";
            return true;
        }

        public static void ProcessDay(WorldState state, GameDate currentDate, IRandom rng)
        {
            if (state == null || currentDate.Day != 1) return;

            Organization playerOrg = state.Organizations.Find(o => o.Id == state.PlayerOrgId);
            if (playerOrg == null) return;

            ProcessMonthlyPlayerOrgLedger(state, playerOrg, currentDate, rng);
        }

        public static MonthlyFinancialReport ForecastMonthlyReport(WorldState state, Organization org, GameDate currentDate)
        {
            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;
            int rank = EstimateOrgRank(state, org);

            double sponsorIncome = 0;
            for (int i = 0; i < org.Sponsors.Count; i++)
            {
                SponsorDeal d = org.Sponsors[i];
                sponsorIncome += d.MonthlyBasePayment;
                bool rankOk = rank <= d.TargetMaxRank;
                bool postsOk = (org.Media?.PostsThisMonth ?? 0) >= d.MinMonthlyPosts;
                if (rankOk && postsOk) sponsorIncome += d.KpiBonusPayment;
            }

            int mediaLvl = org.Infrastructure?.MediaStudioLevel ?? 1;
            double merchIncome = Math.Round((org.FanBase * 0.08 * (1.0 + (mediaLvl - 1) * 0.25) * eraScale) / 10.0) * 10.0;

            double salaries = 0;
            for (int i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].OrganizationId == org.Id && state.Players[i].Contract != null)
                    salaries += state.Players[i].Contract.MonthlySalary;
            }
            for (int i = 0; i < state.StaffMembers.Count; i++)
            {
                if (state.StaffMembers[i].OrganizationId == org.Id)
                    salaries += state.StaffMembers[i].MonthlySalary;
            }

            OrganizationInfrastructure infra = org.Infrastructure ?? new OrganizationInfrastructure();
            double upkeep = Math.Round(((infra.TrainingFacilityLevel * 1200 + infra.MediaStudioLevel * 900 + infra.AnalyticsLabLevel * 900 + infra.YouthAcademyLevel * 1500) * eraScale) / 10.0) * 10.0;

            double loanPayments = 0;
            for (int i = 0; i < org.Loans.Count; i++)
            {
                loanPayments += Math.Min(org.Loans[i].PrincipalRemaining, org.Loans[i].MonthlyPayment);
            }

            return new MonthlyFinancialReport
            {
                MonthKey = $"{currentDate.Year:D4}-{currentDate.Month:D2}",
                SponsorIncome = sponsorIncome,
                PrizeIncome = org.Media?.MonthlyPrizeTracker ?? 0,
                MerchIncome = merchIncome + (org.Media?.MonthlyMerchTracker ?? 0),
                TransferIncome = org.Media?.MonthlyTransferIncomeTracker ?? 0,
                SalariesExpense = salaries,
                FacilitiesUpkeep = upkeep,
                MarketingExpense = org.Media?.MonthlyMarketingSpendTracker ?? 0,
                LoanPayments = loanPayments,
                EndingBalance = org.Balance
            };
        }

        private static void ProcessMonthlyPlayerOrgLedger(WorldState state, Organization org, GameDate currentDate, IRandom rng)
        {
            MonthlyFinancialReport report = ForecastMonthlyReport(state, org, currentDate);

            // Apply actual cashflow (note: Prize/Transfer income & Marketing spend were already added/deducted at time of transaction)
            double cashDelta = report.SponsorIncome + report.MerchIncome - report.SalariesExpense - report.FacilitiesUpkeep - report.LoanPayments;
            org.Balance += Math.Round(cashDelta, 0);
            report.EndingBalance = org.Balance;

            // Update loans
            for (int i = org.Loans.Count - 1; i >= 0; i--)
            {
                DebtLoan loan = org.Loans[i];
                double paid = Math.Min(loan.PrincipalRemaining, loan.MonthlyPayment);
                loan.PrincipalRemaining -= paid;
                if (loan.PrincipalRemaining <= 1.0) org.Loans.RemoveAt(i);
            }

            // Expire finished sponsors & refresh offers
            for (int i = org.Sponsors.Count - 1; i >= 0; i--)
            {
                if (currentDate >= GameDate.Parse(org.Sponsors[i].ExpiryDateIso))
                {
                    org.Sponsors.RemoveAt(i);
                }
            }
            RefreshSponsorOffers(state, org, rng);

            if (org.Media != null)
            {
                org.Media.PostsThisMonth = 0;
                org.Media.MonthlyMerchTracker = 0;
                org.Media.MonthlyPrizeTracker = 0;
                org.Media.MonthlyTransferIncomeTracker = 0;
                org.Media.MonthlyMarketingSpendTracker = 0;
            }

            org.FinancialReports.Insert(0, report);
            if (org.FinancialReports.Count > 36) org.FinancialReports.RemoveRange(36, org.FinancialReports.Count - 36);

            if (org.Balance < 0)
            {
                state.NewsFeed.Insert(0, new NewsItem
                {
                    Id = $"news_fin_warn_{currentDate.Year}_{currentDate.Month}",
                    DateIso = currentDate.ToIsoString(),
                    Category = NewsCategory.Organization,
                    Headline = $"Financial Alert: {org.Name} in Debt (${org.Balance:N0})",
                    Body = "Monthly payroll and facility upkeep exceeded reserves. Consider signing sponsors, taking a loan, or selling players.",
                    RelatedOrgId = org.Id
                });
            }
        }

        private static Team CreateAcademyTeam(WorldState state, Organization org, GameDate currentDate, IRandom rng)
        {
            string academyId = "team_acad_" + org.Id;
            var academy = new Team
            {
                Id = academyId,
                OrganizationId = org.Id,
                Name = org.Name + " Academy",
                Tag = org.Tag + ".A",
                InspiredBy = org.InspiredBy + " Academy",
                Region = org.Region,
                Tier = TeamTier.Amateur,
                IsAcademy = true
            };
            org.AcademyTeamId = academyId;
            org.TeamIds.Add(academyId);
            state.Teams.Add(academy);
            return academy;
        }

        private static int EstimateOrgRank(WorldState state, Organization org)
        {
            if (org.TeamIds == null || org.TeamIds.Count == 0) return 999;
            string mainTeamId = org.TeamIds[0];
            var sorted = new List<Team>(state.Teams);
            sorted.Sort((a, b) => b.HltvPoints.CompareTo(a.HltvPoints));
            int idx = sorted.FindIndex(t => t.Id == mainTeamId);
            return idx >= 0 ? idx + 1 : 999;
        }

        private static int GetFacilityLevel(OrganizationInfrastructure infra, FacilityType type)
        {
            switch (type)
            {
                case FacilityType.TrainingFacility: return infra.TrainingFacilityLevel;
                case FacilityType.MediaStudio: return infra.MediaStudioLevel;
                case FacilityType.AnalyticsLab: return infra.AnalyticsLabLevel;
                default: return infra.YouthAcademyLevel;
            }
        }

        private static void SetFacilityLevel(OrganizationInfrastructure infra, FacilityType type, int lvl)
        {
            switch (type)
            {
                case FacilityType.TrainingFacility: infra.TrainingFacilityLevel = lvl; break;
                case FacilityType.MediaStudio: infra.MediaStudioLevel = lvl; break;
                case FacilityType.AnalyticsLab: infra.AnalyticsLabLevel = lvl; break;
                default: infra.YouthAcademyLevel = lvl; break;
            }
        }
    }
}
