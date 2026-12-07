using System.Collections.Generic;

namespace CSManager.Domain.MatchEngine
{
    public sealed class MatchEvent
    {
        public int RoundNumber { get; set; }
        public float RoundSecondsElapsed { get; set; } // 0..115s + bomb 40s
        public MatchEventType EventType { get; set; }
        public string ActorPlayerId { get; set; }
        public string ActorName { get; set; }
        public string ActorTeamId { get; set; }
        public string TargetPlayerId { get; set; }
        public string TargetName { get; set; }
        public string ZoneId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float FromX { get; set; }
        public float FromY { get; set; }
        public bool HasFrom { get; set; }
        public int ActorHp { get; set; }
        public bool HasBomb { get; set; }
        public string WeaponName { get; set; }
        public bool IsHeadshot { get; set; }
        public bool ThroughSmoke { get; set; }
        public bool FlashAssisted { get; set; }
        public string Description { get; set; }
    }

    public sealed class RoundRecord
    {
        public int RoundNumber { get; set; }
        public int HalfNumber { get; set; }
        public bool IsOvertime { get; set; }
        public MatchSide TeamASide { get; set; }
        public RoundBuyType TeamABuy { get; set; }
        public RoundBuyType TeamBBuy { get; set; }
        public int TeamAStartMoney { get; set; }
        public int TeamBStartMoney { get; set; }
        public int TeamAEquipValue { get; set; }
        public int TeamBEquipValue { get; set; }
        public TacticalCallT CallT { get; set; }
        public TacticalCallCT CallCT { get; set; }
        public string WinnerTeamId { get; set; }
        public MatchSide WinnerSide { get; set; }
        public RoundEndReason EndReason { get; set; }
        public string BombSiteZoneId { get; set; }
        public List<MatchEvent> Events { get; set; } = new List<MatchEvent>();
    }

    public sealed class PlayerMatchStats
    {
        public string PlayerId { get; set; }
        public string PlayerNickname { get; set; }
        public string TeamId { get; set; }
        public string AssignedRole { get; set; }
        public int Kills { get; set; }
        public int Assists { get; set; }
        public int Deaths { get; set; }
        public int Headshots { get; set; }
        public int TotalDamage { get; set; }
        public int FirstKills { get; set; }
        public int FirstDeaths { get; set; }
        public int ClutchesWon { get; set; }
        public int MultiKillRounds { get; set; }
        public int KastRounds { get; set; }
        public int RoundsPlayed { get; set; }

        public float Adr => RoundsPlayed > 0 ? (float)TotalDamage / RoundsPlayed : 0f;
        public float KastPercent => RoundsPlayed > 0 ? (KastRounds * 100f) / RoundsPlayed : 0f;
        public float HeadshotPercent => Kills > 0 ? (Headshots * 100f) / Kills : 0f;

        /// <summary>
        /// HLTV-inspired 2.0-style match rating derived from KPR, DPR, ADR, KAST, and Impact.
        /// </summary>
        public float Rating
        {
            get
            {
                if (RoundsPlayed <= 0) return 1.00f;
                float kpr = (float)Kills / RoundsPlayed;
                float dpr = (float)Deaths / RoundsPlayed;
                float apr = (float)Assists / RoundsPlayed;
                float kast = KastPercent;
                float impact = 2.13f * kpr + 0.42f * apr - 0.41f;
                float rating = 0.0073f * kast + 0.3591f * kpr - 0.5329f * dpr + 0.2372f * impact + 0.0032f * Adr + 0.1587f;
                return rating < 0.10f ? 0.10f : rating;
            }
        }
    }

    public sealed class MapMatchResult
    {
        public string MapId { get; set; }
        public string MapDisplayName { get; set; }
        public int TeamAScore { get; set; }
        public int TeamBScore { get; set; }
        public int TeamAHalf1 { get; set; }
        public int TeamBHalf1 { get; set; }
        public int TeamAHalf2 { get; set; }
        public int TeamBHalf2 { get; set; }
        public int OvertimeCount { get; set; }
        public string WinnerTeamId { get; set; }
        public List<RoundRecord> Rounds { get; set; } = new List<RoundRecord>();
        public List<PlayerMatchStats> PlayerStats { get; set; } = new List<PlayerMatchStats>();
    }

    /// <summary>
    /// Complete deterministic output of a simulated match series.
    /// Single source of truth consumed by Instant Simulation, Live Text Commentary, and 2D Match Viewer.
    /// </summary>
    public sealed class MatchSimulationResult
    {
        public string MatchId { get; set; }
        public string DateIso { get; set; }
        public SeriesFormat Format { get; set; }
        public int RoundsPerHalf { get; set; }
        public string TeamAId { get; set; }
        public string TeamAName { get; set; }
        public string TeamBId { get; set; }
        public string TeamBName { get; set; }
        public int TeamAMapsWon { get; set; }
        public int TeamBMapsWon { get; set; }
        public string WinnerTeamId { get; set; }
        public List<MapMatchResult> Maps { get; set; } = new List<MapMatchResult>();
    }

    /// <summary>
    /// Compact historical match summary persisted inside WorldState.RecentMatches.
    /// </summary>
    public sealed class MatchSummaryRecord
    {
        public string MatchId { get; set; }
        public string DateIso { get; set; }
        public SeriesFormat Format { get; set; }
        public string TeamAId { get; set; }
        public string TeamAName { get; set; }
        public string TeamBId { get; set; }
        public string TeamBName { get; set; }
        public int TeamAMapsWon { get; set; }
        public int TeamBMapsWon { get; set; }
        public string WinnerTeamId { get; set; }
        public string MapScoresSummary { get; set; }
        public string MvpPlayerNickname { get; set; }
        public float MvpRating { get; set; }
    }
}
