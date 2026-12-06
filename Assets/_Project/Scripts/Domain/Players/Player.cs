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

        public string FullName => $"{FirstName} \"{Nickname}\" {LastName}";
        public float OverallRating => PlayerRatingCalculator.CalculateOverallRating(this);
    }
}
