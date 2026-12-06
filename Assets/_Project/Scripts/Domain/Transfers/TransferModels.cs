namespace CSManager.Domain.Transfers
{
    public enum TransferType
    {
        FreeAgentSigning = 0,
        PermanentBuy = 1,
        Loan = 2,
        BuyoutRelease = 3
    }

    public sealed class ScoutedPlayerReport
    {
        public string PlayerId { get; set; }
        public float Progress { get; set; } // 0..100; >= 100 reveals exact potential & attributes
        public bool IsActivelyScouting { get; set; }
        public string LastUpdatedDateIso { get; set; }
    }

    public sealed class ActiveLoanRecord
    {
        public string PlayerId { get; set; }
        public string ParentOrgId { get; set; }
        public string ParentTeamId { get; set; }
        public string BorrowingOrgId { get; set; }
        public string BorrowingTeamId { get; set; }
        public string ReturnDateIso { get; set; }
        public double MonthlySalaryShare { get; set; }
    }

    public sealed class TransferRumor
    {
        public string Id { get; set; }
        public string DateIso { get; set; }
        public string PlayerId { get; set; }
        public string PlayerNickname { get; set; }
        public string TargetOrgId { get; set; }
        public string TargetOrgName { get; set; }
        public string Headline { get; set; }
        public int Credibility { get; set; } // 1..100
    }

    public sealed class TransferActionResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public double AgreedTransferFee { get; set; }
        public double AgreedMonthlySalary { get; set; }
    }
}
