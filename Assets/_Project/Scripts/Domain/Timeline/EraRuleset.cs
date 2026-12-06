using System;
using System.Collections.Generic;

namespace CSManager.Domain.Timeline
{
    /// <summary>
    /// Active competitive Counter-Strike ruleset at a given point in the campaign timeline.
    /// Governs match format (MR15 vs MR12), map pool, ranking systems, and economy scaling.
    /// </summary>
    public sealed class EraRuleset
    {
        public string EraName { get; set; }
        public int RoundsPerHalf { get; set; }
        public int OvertimeRoundsPerHalf { get; set; }
        public bool IsCs2Engine { get; set; }
        public bool HasMajorSystem { get; set; }
        public bool HasVrsRanking { get; set; }
        public float EconomyScaleMultiplier { get; set; }
        public int TargetWorldTeamCount { get; set; }
        public List<string> ActiveMapPool { get; set; } = new List<string>();

        public int RoundsToWinRegulation => RoundsPerHalf + 1;

        public EraRuleset Clone()
        {
            return new EraRuleset
            {
                EraName = EraName,
                RoundsPerHalf = RoundsPerHalf,
                OvertimeRoundsPerHalf = OvertimeRoundsPerHalf,
                IsCs2Engine = IsCs2Engine,
                HasMajorSystem = HasMajorSystem,
                HasVrsRanking = HasVrsRanking,
                EconomyScaleMultiplier = EconomyScaleMultiplier,
                TargetWorldTeamCount = TargetWorldTeamCount,
                ActiveMapPool = new List<string>(ActiveMapPool ?? new List<string>())
            };
        }
    }
}
