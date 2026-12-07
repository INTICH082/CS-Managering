using System.Collections.Generic;
using CSManager.Domain.Common;

namespace CSManager.Domain.Players
{
    public sealed class PlayerContract
    {
        public double MonthlySalary { get; set; }
        public double BuyoutClause { get; set; }
        public string SignedDateIso { get; set; }
        public string ExpiryDateIso { get; set; }
    }

    public sealed class CareerHistoryEntry
    {
        public string TeamName { get; set; }
        public string OrganizationId { get; set; }
        public int FromYear { get; set; }
        public int ToYear { get; set; } // 0 = current
        public PlayerRole Role { get; set; }
        public int MapsPlayed { get; set; }
        public float AverageRating { get; set; }
    }

    public enum PlayerAwardKind
    {
        TournamentTrophy = 0,
        MajorTrophy = 1,
        MvpMedal = 2,
        EvpMedal = 3,
        HltvTop20 = 4
    }

    public sealed class PlayerAwardEntry
    {
        public PlayerAwardKind Kind { get; set; }
        public string Title { get; set; }
        public int Year { get; set; }
        public int Placement { get; set; } // 1st, 2nd, or Top 20 rank (#1..#20)
        public bool IsMajorOrPrestige { get; set; }
    }

    public sealed class PlayerRecentMatchEntry
    {
        public string DateIso { get; set; }
        public string OpponentTag { get; set; }
        public string MapName { get; set; }
        public string ScoreSummary { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Assists { get; set; }
        public float Adr { get; set; }
        public float Rating { get; set; }
        public bool Won { get; set; }
    }

    public sealed class PlayerCareerStats
    {
        public int MapsPlayed { get; set; }
        public int RoundsPlayed { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Assists { get; set; }
        public int Headshots { get; set; }
        public int TotalDamage { get; set; }
        public int KastRounds { get; set; }
        public int ClutchesWon { get; set; }
        public int OpeningKills { get; set; }
        public int OpeningDeaths { get; set; }
        public int MultiKillRounds { get; set; }
        public float RatingSum { get; set; }

        public float KdRatio => Deaths > 0 ? (float)Kills / Deaths : Kills;
        public float Kpr => RoundsPlayed > 0 ? (float)Kills / RoundsPlayed : 0f;
        public float Dpr => RoundsPlayed > 0 ? (float)Deaths / RoundsPlayed : 0f;
        public float Adr => RoundsPlayed > 0 ? (float)TotalDamage / RoundsPlayed : 0f;
        public float KastPercent => RoundsPlayed > 0 ? (KastRounds * 100f) / RoundsPlayed : 0f;
        public float HeadshotPercent => Kills > 0 ? (Headshots * 100f) / Kills : 0f;
        public int KdDiff => Kills - Deaths;

        public float Impact
        {
            get
            {
                if (RoundsPlayed <= 0) return 1.00f;
                float apr = (float)Assists / RoundsPlayed;
                float impact = 2.13f * Kpr + 0.42f * apr - 0.41f;
                return impact < 0.10f ? 0.10f : impact;
            }
        }

        public float Rating20
        {
            get
            {
                if (MapsPlayed > 0 && RatingSum > 0f && RoundsPlayed <= 0)
                {
                    return RatingSum / MapsPlayed;
                }
                if (RoundsPlayed <= 0) return 1.00f;
                float rating = 0.0073f * KastPercent + 0.3591f * Kpr - 0.5329f * Dpr + 0.2372f * Impact + 0.0032f * Adr + 0.1587f;
                return rating < 0.10f ? 0.10f : rating;
            }
        }
    }

    /// <summary>
    /// Full Counter-Strike player entity with 13 gameplay + 8 mental attributes, multi-role proficiencies,
    /// contract, dynamic market value, potential, form, fatigue, morale, and historical prototype metadata.
    /// </summary>
    public sealed class Player
    {
        public string Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Nickname { get; set; }
        public string InspiredBy { get; set; }
        public string BirthDateIso { get; set; }
        public string Nationality { get; set; }
        public EsportsRegion Region { get; set; }
        public string PortraitId { get; set; }
        public int DebutYear { get; set; }

        public string OrganizationId { get; set; }
        public string TeamId { get; set; }
        public RosterStatus Status { get; set; }
        public bool IsTransferListed { get; set; }
        public bool IsOnLoan { get; set; }
        public PlayerContract Contract { get; set; } = new PlayerContract();

        public double MarketValue { get; set; }
        public int Popularity { get; set; }      // 0..1000
        public float Potential { get; set; }     // 1..99
        public float CurrentForm { get; set; }   // 0..100 (50 = baseline)
        public float Fatigue { get; set; }       // 0..100 (0 = fresh)
        public float Morale { get; set; }        // 0..100
        public float LongevityFactor { get; set; } = 1.0f; // 0.65..1.35 individual aging resistance

        public PlayerRole PrimaryRole { get; set; }
        public PlayerRole SecondaryRole { get; set; }
        public PlayerGameplayAttributes Gameplay { get; set; } = new PlayerGameplayAttributes();
        public PlayerMentalAttributes Mental { get; set; } = new PlayerMentalAttributes();
        public PlayerRoleProficiencies Roles { get; set; } = new PlayerRoleProficiencies();

        public List<string> PreferredMapIds { get; set; } = new List<string>();
        public List<CareerHistoryEntry> CareerHistory { get; set; } = new List<CareerHistoryEntry>();
        public PlayerCareerStats CareerStats { get; set; } = new PlayerCareerStats();
        public List<PlayerAwardEntry> Awards { get; set; } = new List<PlayerAwardEntry>();
        public List<PlayerRecentMatchEntry> RecentMatches { get; set; } = new List<PlayerRecentMatchEntry>();

        public string FullName => $"{FirstName} \"{Nickname}\" {LastName}";
        public float OverallRating => PlayerRatingCalculator.CalculateOverallRating(this);
    }
}
