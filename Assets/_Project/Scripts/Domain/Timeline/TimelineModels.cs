using System;
using System.Collections.Generic;
using CSManager.Core.Events;
using CSManager.Core.Time;

namespace CSManager.Domain.Timeline
{
    /// <summary>
    /// Declarative delta applied to EraRuleset when a global timeline milestone is reached.
    /// Keeps timeline definitions pure data so they can be authored in JSON or ScriptableObjects.
    /// </summary>
    public sealed class EraRulesetPatch
    {
        public string EraName { get; set; }
        public int? RoundsPerHalf { get; set; }
        public int? OvertimeRoundsPerHalf { get; set; }
        public bool? IsCs2Engine { get; set; }
        public bool? HasMajorSystem { get; set; }
        public bool? HasVrsRanking { get; set; }
        public float? EconomyScaleMultiplier { get; set; }
        public int? TargetWorldTeamCount { get; set; }
        public List<string> ReplaceMapPool { get; set; }
        public List<string> AddMaps { get; set; }
        public List<string> RemoveMaps { get; set; }
    }

    public sealed class TimelineMilestone
    {
        public string Id { get; }
        public GameDate TriggerDate { get; }
        public string Title { get; }
        public string Description { get; }
        public EraRulesetPatch Patch { get; }

        public TimelineMilestone(
            string id,
            GameDate triggerDate,
            string title,
            string description,
            EraRulesetPatch patch)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            TriggerDate = triggerDate;
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            Patch = patch ?? throw new ArgumentNullException(nameof(patch));
        }
    }

    public sealed class EraPreset
    {
        public string Id { get; }
        public string DisplayName { get; }
        public GameDate StartDate { get; }
        public string Summary { get; }

        public EraPreset(string id, string displayName, GameDate startDate, string summary)
        {
            Id = id;
            DisplayName = displayName;
            StartDate = startDate;
            Summary = summary;
        }
    }

    public sealed class EraMilestoneTriggeredEvent : IDomainEvent
    {
        public TimelineMilestone Milestone { get; }
        public EraRuleset UpdatedRuleset { get; }

        public EraMilestoneTriggeredEvent(TimelineMilestone milestone, EraRuleset updatedRuleset)
        {
            Milestone = milestone;
            UpdatedRuleset = updatedRuleset;
        }
    }
}
