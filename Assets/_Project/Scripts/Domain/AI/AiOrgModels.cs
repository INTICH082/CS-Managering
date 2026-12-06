using System.Collections.Generic;

namespace CSManager.Domain.AI
{
    public enum AiGoal
    {
        WinMajor = 0,
        ReachTop10 = 1,
        EstablishTop30 = 2,
        DevelopAndSell = 3,
        SurviveFinancially = 4
    }

    public enum AiTransferPolicy
    {
        Balanced = 0,
        BuySuperstars = 1,
        DevelopYouth = 2,
        MoneyballValue = 3,
        RegionalCore = 4
    }

    public enum AiFinancialStrategy
    {
        AggressiveGrowth = 0,
        Sustainable = 1,
        FrugalSurvival = 2
    }

    public enum AiDecisionOutcome
    {
        Pending = 0,
        Success = 1,
        Failure = 2
    }

    public sealed class AiDecisionMemoryEntry
    {
        public string DateIso { get; set; }
        public string DecisionType { get; set; }
        public string Summary { get; set; }
        public double RankingPointsAtDecision { get; set; }
        public AiDecisionOutcome Outcome { get; set; }
    }

    /// <summary>
    /// Strategic identity and memory of an autonomous AI organization.
    /// </summary>
    public sealed class AiOrganizationProfile
    {
        public AiGoal Goal { get; set; }
        public AiTransferPolicy TransferPolicy { get; set; }
        public AiFinancialStrategy FinancialStrategy { get; set; }
        public int Ambition { get; set; }       // 0..100
        public int RiskTolerance { get; set; }  // 0..100
        public bool PreferRegionalTalent { get; set; }
        public float RosterConfidence { get; set; } = 70f; // 0..100
        public int ConsecutivePoorWeeks { get; set; }
        public string LastMajorMoveDateIso { get; set; }
        public List<AiDecisionMemoryEntry> Memory { get; set; } = new List<AiDecisionMemoryEntry>();
    }
}
