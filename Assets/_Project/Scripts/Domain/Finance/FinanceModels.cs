using System.Collections.Generic;

namespace CSManager.Domain.Finance
{
    public enum FacilityType
    {
        TrainingFacility = 0,
        MediaStudio = 1,
        AnalyticsLab = 2,
        YouthAcademy = 3
    }

    public sealed class OrganizationInfrastructure
    {
        public int TrainingFacilityLevel { get; set; } = 1; // 1..5
        public int MediaStudioLevel { get; set; } = 1;      // 1..5
        public int AnalyticsLabLevel { get; set; } = 1;     // 1..5
        public int YouthAcademyLevel { get; set; } = 0;     // 0..5 (0 = not built)
    }

    public sealed class SponsorDeal
    {
        public string Id { get; set; }
        public string SponsorName { get; set; }
        public string Industry { get; set; }
        public double MonthlyBasePayment { get; set; }
        public double KpiBonusPayment { get; set; }
        public int TargetMaxRank { get; set; }      // e.g., Top 30
        public int MinMonthlyPosts { get; set; }    // e.g., 2 posts/mo
        public string SignedDateIso { get; set; }
        public string ExpiryDateIso { get; set; }
        public int Satisfaction { get; set; } = 75; // 0..100
    }

    public sealed class SponsorOffer
    {
        public string Id { get; set; }
        public string SponsorName { get; set; }
        public string Industry { get; set; }
        public double MonthlyBasePayment { get; set; }
        public double KpiBonusPayment { get; set; }
        public int TargetMaxRank { get; set; }
        public int MinMonthlyPosts { get; set; }
        public int DurationMonths { get; set; }
    }

    public sealed class DebtLoan
    {
        public string Id { get; set; }
        public double PrincipalRemaining { get; set; }
        public double MonthlyPayment { get; set; }
        public float AnnualInterestRate { get; set; }
        public string TakenDateIso { get; set; }
    }

    public sealed class MonthlyFinancialReport
    {
        public string MonthKey { get; set; } // YYYY-MM
        public double SponsorIncome { get; set; }
        public double PrizeIncome { get; set; }
        public double MerchIncome { get; set; }
        public double TransferIncome { get; set; }
        public double SalariesExpense { get; set; }
        public double FacilitiesUpkeep { get; set; }
        public double MarketingExpense { get; set; }
        public double LoanPayments { get; set; }
        public double EndingBalance { get; set; }

        public double TotalIncome => SponsorIncome + PrizeIncome + MerchIncome + TransferIncome;
        public double TotalExpenses => SalariesExpense + FacilitiesUpkeep + MarketingExpense + LoanPayments;
        public double NetCashflow => TotalIncome - TotalExpenses;
    }
}
