using CSManager.Domain.Organization;

namespace CSManager.Domain.Competitions
{
    /// <summary>
    /// Compact match history record used by HLTV (60d Form / 180d LANs) and VRS (180d Bounty / Network / H2H) formulas.
    /// </summary>
    public sealed class RankingMatchEntry
    {
        public string DateIso { get; set; }
        public string WinnerTeamId { get; set; }
        public string LoserTeamId { get; set; }
        public bool IsLan { get; set; }
        public TournamentTier Tier { get; set; } = TournamentTier.OnlineLeague;
        public double PrizePool { get; set; }
    }

    /// <summary>
    /// Tournament placement & prize payout record used by HLTV Achievements (365d) and VRS Bounty Offered (180d).
    /// </summary>
    public sealed class RankingEventResultEntry
    {
        public string DateIso { get; set; }
        public string TeamId { get; set; }
        public string TournamentName { get; set; }
        public TournamentTier Tier { get; set; }
        public int Placement { get; set; } // 1 = Champion, 2 = Runner-up, 3 = Top 4, 4 = Top 8
        public double PrizeWon { get; set; }
        public bool IsLan { get; set; }
    }
}
