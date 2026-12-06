using System.Collections.Generic;
using CSManager.Domain.Common;
using CSManager.Domain.MatchEngine;

namespace CSManager.Domain.Competitions
{
    public enum TournamentTier
    {
        LocalCup = 0,
        RegionalCup = 1,
        OnlineLeague = 2,
        Qualifier = 3,
        LanEvent = 4,
        InternationalChampionship = 5,
        Major = 6
    }

    public enum TournamentFormat
    {
        SingleElimination = 0,
        DoubleElimination = 1,
        RoundRobin = 2,
        SwissSystem = 3,
        GroupsAndPlayoffs = 4
    }

    public enum TournamentStatus
    {
        Scheduled = 0,
        RegistrationOpen = 1,
        InProgress = 2,
        Completed = 3
    }

    public enum TournamentStageKind
    {
        GroupStage = 0,
        SwissStage = 1,
        UpperBracket = 2,
        LowerBracket = 3,
        Playoffs = 4,
        GrandFinal = 5
    }

    public sealed class TournamentStandingRow
    {
        public string TeamId { get; set; }
        public string TeamName { get; set; }
        public string TeamTag { get; set; }
        public int GroupIndex { get; set; } // 0 for Swiss/RR, 0..N for groups
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int MapDiff { get; set; }
        public int RoundDiff { get; set; }
        public bool IsQualified { get; set; }
        public bool IsEliminated { get; set; }
    }

    public sealed class TournamentFixture
    {
        public string Id { get; set; }
        public string TournamentId { get; set; }
        public TournamentStageKind Stage { get; set; }
        public int RoundIndex { get; set; } // 1-based round in stage
        public int BracketSlot { get; set; }
        public string ScheduledDateIso { get; set; }
        public SeriesFormat Format { get; set; }
        public string TeamAId { get; set; }
        public string TeamBId { get; set; }
        public int TeamAScore { get; set; }
        public int TeamBScore { get; set; }
        public string WinnerTeamId { get; set; }
        public string LoserTeamId { get; set; }
        public bool IsCompleted { get; set; }
        public string MatchId { get; set; }
        public string Label { get; set; }
    }

    public sealed class TournamentInvite
    {
        public string TournamentId { get; set; }
        public string TournamentName { get; set; }
        public TournamentTier Tier { get; set; }
        public string TeamId { get; set; }
        public string StartDateIso { get; set; }
        public double PrizePool { get; set; }
        public bool IsAccepted { get; set; }
        public bool IsDeclined { get; set; }
    }

    public sealed class Tournament
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string OrganizerName { get; set; }
        public string InspiredBy { get; set; }
        public TournamentTier Tier { get; set; }
        public TournamentFormat Format { get; set; }
        public TournamentStatus Status { get; set; }
        public EsportsRegion? RegionFilter { get; set; } // null = International
        public bool UsesVrsInvites { get; set; }

        public string StartDateIso { get; set; }
        public string EndDateIso { get; set; }
        public int MaxTeams { get; set; }
        public double PrizePool { get; set; }
        public string FeedsIntoTournamentId { get; set; } // for Qualifiers -> Main Event

        public int CurrentRound { get; set; }
        public bool IsPlayoffsStarted { get; set; }

        public List<string> ParticipatingTeamIds { get; set; } = new List<string>();
        public List<TournamentStandingRow> Standings { get; set; } = new List<TournamentStandingRow>();
        public List<TournamentFixture> Fixtures { get; set; } = new List<TournamentFixture>();

        public string ChampionTeamId { get; set; }
        public string RunnerUpTeamId { get; set; }
        public string MvpPlayerId { get; set; }
        public string MvpPlayerNickname { get; set; }
    }

    public sealed class TournamentHistoryRecord
    {
        public string TournamentId { get; set; }
        public string Name { get; set; }
        public string InspiredBy { get; set; }
        public TournamentTier Tier { get; set; }
        public TournamentFormat Format { get; set; }
        public string EndDateIso { get; set; }
        public double PrizePool { get; set; }
        public string ChampionTeamId { get; set; }
        public string ChampionName { get; set; }
        public string RunnerUpName { get; set; }
        public string MvpNickname { get; set; }
    }
}
