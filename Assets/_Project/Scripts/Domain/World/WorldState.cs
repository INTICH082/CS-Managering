using System.Collections.Generic;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Media;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Timeline;
using CSManager.Domain.Transfers;

namespace CSManager.Domain.World
{
    public enum CareerStartMode
    {
        ExistingOrganization = 0, // Mode A
        CreateYourOrganization = 1 // Mode B
    }

    public sealed class CampaignCreateConfig
    {
        public string CampaignName { get; set; } = "New Career";
        public ulong Seed { get; set; } = 20120821UL;
        public CareerStartMode StartMode { get; set; } = CareerStartMode.CreateYourOrganization;
        public string StartDateIso { get; set; } = "2012-08-21";

        // Mode A
        public string SelectedExistingOrgTemplateId { get; set; }

        // Mode B
        public string CustomOrgName { get; set; } = "Vanguard Five";
        public string CustomOrgTag { get; set; } = "V5";
        public string CustomCountryCode { get; set; } = "RU";
        public EsportsRegion CustomRegion { get; set; } = EsportsRegion.Europe;
        public StartDifficulty Difficulty { get; set; } = StartDifficulty.Grassroots;
        public BrandColors CustomColors { get; set; } = new BrandColors();
        public string CustomLogoPresetId { get; set; } = "logo_shield_01";
    }

    /// <summary>
    /// Root serializable state of a player campaign.
    /// All cross-entity references use string IDs for clean, acyclic persistence.
    /// </summary>
    public sealed class WorldState
    {
        public const int CurrentSchemaVersion = 9;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string CampaignId { get; set; }
        public string CampaignName { get; set; }
        public ulong Seed { get; set; }
        public ulong RngState { get; set; }

        public string StartDateIso { get; set; }
        public string CurrentDateIso { get; set; }
        public string PlayerOrgId { get; set; }

        public EraRuleset ActiveRuleset { get; set; }
        public List<string> TriggeredMilestoneIds { get; set; } = new List<string>();
        public List<string> SpawnedHistoricalPlayerIds { get; set; } = new List<string>();
        public List<Organization.Organization> Organizations { get; set; } = new List<Organization.Organization>();
        public List<Team> Teams { get; set; } = new List<Team>();
        public List<Player> Players { get; set; } = new List<Player>();
        public List<StaffMember> StaffMembers { get; set; } = new List<StaffMember>();
        public List<ActiveLoanRecord> ActiveLoans { get; set; } = new List<ActiveLoanRecord>();
        public List<TransferRumor> TransferRumors { get; set; } = new List<TransferRumor>();
        public List<Tournament> ActiveTournaments { get; set; } = new List<Tournament>();
        public List<TournamentHistoryRecord> CompletedTournaments { get; set; } = new List<TournamentHistoryRecord>();
        public List<TournamentInvite> PendingInvites { get; set; } = new List<TournamentInvite>();
        public List<MatchSummaryRecord> RecentMatches { get; set; } = new List<MatchSummaryRecord>();
        public List<RankingMatchEntry> RankingMatchLog { get; set; } = new List<RankingMatchEntry>();
        public List<RankingEventResultEntry> RankingEventLog { get; set; } = new List<RankingEventResultEntry>();
        public List<ScheduledEventRecord> ScheduledEvents { get; set; } = new List<ScheduledEventRecord>();
        public List<NewsItem> NewsFeed { get; set; } = new List<NewsItem>();
        public List<SocialPost> SocialFeed { get; set; } = new List<SocialPost>();
    }
}
