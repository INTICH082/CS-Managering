using System.Collections.Generic;
using CSManager.Core.Time;
using CSManager.Domain.AI;
using CSManager.Domain.Common;
using CSManager.Domain.Finance;
using CSManager.Domain.Media;
using CSManager.Domain.Players;
using CSManager.Domain.Tactics;
using CSManager.Domain.Training;
using CSManager.Domain.Transfers;

namespace CSManager.Domain.Organization
{
    public enum TeamTier
    {
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3,
        Amateur = 4
    }

    public enum NewsCategory
    {
        World = 0,
        EraMilestone = 1,
        Organization = 2,
        Transfer = 3,
        Tournament = 4
    }

    public sealed class Organization
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Tag { get; set; }
        public string InspiredBy { get; set; }
        public EsportsRegion Region { get; set; }
        public string CountryCode { get; set; }
        public string FoundedDateIso { get; set; }
        public string LogoPresetId { get; set; }
        public BrandColors Colors { get; set; } = new BrandColors();

        public double Balance { get; set; }
        public int Reputation { get; set; } // 0..1000
        public int FanBase { get; set; }
        public bool IsPlayerControlled { get; set; }
        public AiOrganizationProfile AiProfile { get; set; }
        public List<string> TeamIds { get; set; } = new List<string>();
        public List<string> StaffIds { get; set; } = new List<string>();
        public List<string> Achievements { get; set; } = new List<string>();
        public List<ScoutedPlayerReport> ScoutReports { get; set; } = new List<ScoutedPlayerReport>();
        public BootcampState Bootcamp { get; set; } = new BootcampState();
        public OrganizationInfrastructure Infrastructure { get; set; } = new OrganizationInfrastructure();
        public List<SponsorDeal> Sponsors { get; set; } = new List<SponsorDeal>();
        public List<SponsorOffer> SponsorOffers { get; set; } = new List<SponsorOffer>();
        public List<DebtLoan> Loans { get; set; } = new List<DebtLoan>();
        public List<MonthlyFinancialReport> FinancialReports { get; set; } = new List<MonthlyFinancialReport>();
        public MediaProfile Media { get; set; } = new MediaProfile();
        public string AcademyTeamId { get; set; }
    }

    public sealed class TeamRoleSlot
    {
        public string PlayerId { get; set; }
        public PlayerRole AssignedRole { get; set; }
    }

    public sealed class MapComfortEntry
    {
        public string MapId { get; set; }
        public float Comfort { get; set; } // 0..100
    }

    public sealed class Team
    {
        public string Id { get; set; }
        public string OrganizationId { get; set; }
        public string Name { get; set; }
        public string Tag { get; set; }
        public string InspiredBy { get; set; }
        public EsportsRegion Region { get; set; }
        public TeamTier Tier { get; set; }
        public double HltvPoints { get; set; }
        public double VrsPoints { get; set; }
        public bool IsAcademy { get; set; }

        // HLTV Formula Breakdown (Achievements 500 + Form 200 + LANs 300, scaled to 1000 cap)
        public double HltvAchievementsPts { get; set; }
        public double HltvFormPts { get; set; }
        public double HltvLanPts { get; set; }
        public float HltvRosterRetention { get; set; } = 1.0f;

        // VRS Formula Breakdown (Bounty Offered + Bounty Collected + Opponent Network + LAN Wins + H2H)
        public double VrsBountyOfferedPts { get; set; }
        public double VrsBountyCollectedPts { get; set; }
        public double VrsOpponentNetworkPts { get; set; }
        public double VrsLanWinsPts { get; set; }
        public double VrsH2HAdjustmentPts { get; set; }

        // 3-Man Core Retention Tracking (HLTV & VRS)
        public string CoreResetDateIso { get; set; }
        public List<string> LastRankCorePlayerIds { get; set; } = new List<string>();

        public float TeamSynergy { get; set; } = 60f;
        public List<string> RosterPlayerIds { get; set; } = new List<string>();
        public List<TeamRoleSlot> StarterSlots { get; set; } = new List<TeamRoleSlot>();
        public List<MapComfortEntry> MapComforts { get; set; } = new List<MapComfortEntry>();
        public WeeklyTrainingSchedule TrainingSchedule { get; set; } = WeeklyTrainingSchedule.CreateDefault();
        public TeamTacticsProfile Tactics { get; set; } = new TeamTacticsProfile();
    }

    public sealed class NewsItem
    {
        public string Id { get; set; }
        public string DateIso { get; set; }
        public NewsCategory Category { get; set; }
        public string Headline { get; set; }
        public string Body { get; set; }
        public string RelatedOrgId { get; set; }
    }

    public sealed class ScheduledEventRecord
    {
        public string Id { get; set; }
        public string DateIso { get; set; }
        public CalendarEventCategory Category { get; set; }
        public string Title { get; set; }
        public string ReferenceId { get; set; }
        public bool InterruptsFastForward { get; set; }
    }
}
