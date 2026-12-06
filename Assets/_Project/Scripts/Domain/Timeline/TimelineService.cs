using System;
using System.Collections.Generic;
using CSManager.Core.Events;
using CSManager.Core.Time;

namespace CSManager.Domain.Timeline
{
    /// <summary>
    /// Built-in historical timeline presets and date-anchored Counter-Strike milestones.
    /// Allows starting a career in any era (2012 MR15 up to 2025+ CS2/MR12/VRS) while preserving
    /// global industry transitions on their canonical dates.
    /// </summary>
    public static class HistoricalTimelineCatalog
    {
        public static EraRuleset CreateBase2012Ruleset()
        {
            return new EraRuleset
            {
                EraName = "CS:GO Dawn (2012)",
                RoundsPerHalf = 15,
                OvertimeRoundsPerHalf = 3,
                IsCs2Engine = false,
                HasMajorSystem = false,
                HasVrsRanking = false,
                EconomyScaleMultiplier = 0.12f,
                TargetWorldTeamCount = 60,
                ActiveMapPool = new List<string>
                {
                    "de_dust2",
                    "de_inferno",
                    "de_nuke",
                    "de_train",
                    "de_mirage"
                }
            };
        }

        public static IReadOnlyList<EraPreset> GetStartEraPresets()
        {
            return new[]
            {
                new EraPreset(
                    "era_2012_dawn",
                    "2012 — CS:GO Dawn (MR15)",
                    new GameDate(2012, 8, 21),
                    "Launch of CS:GO. MR15 format, small prize pools, ~60 active teams, no Majors or VRS yet."),
                new EraPreset(
                    "era_2014_majors",
                    "2014 — Early Major Era (MR15)",
                    new GameDate(2014, 1, 1),
                    "Valve-sponsored Majors are active. Overpass & Cobblestone enter the scene, ~120 teams."),
                new EraPreset(
                    "era_2018_golden",
                    "2018 — Golden LAN Era (MR15)",
                    new GameDate(2018, 1, 1),
                    "Booming international LAN circuit, established organizations, ~220 teams."),
                new EraPreset(
                    "era_2020_online",
                    "2020 — Online & Academy Era (MR15)",
                    new GameDate(2020, 3, 1),
                    "Dense regional online circuit, academy rosters thriving, ~300 teams."),
                new EraPreset(
                    "era_2023_cs2",
                    "2023 — CS2 & MR12 Transition",
                    new GameDate(2023, 9, 27),
                    "Counter-Strike 2 launches worldwide with the MR12 competitive format and updated economy."),
                new EraPreset(
                    "era_2025_vrs",
                    "2025 — Modern VRS Era (MR12)",
                    new GameDate(2025, 1, 1),
                    "Full ~300-team global circuit governed by Valve Regional Standings (VRS) alongside HLTV ranking."),
                new EraPreset(
                    "era_2026_circuit",
                    "2026 — Global CS2 VRS Season (MR12)",
                    new GameDate(2026, 1, 1),
                    "Peak 300-team international VRS circuit with updated Active Duty pool and endless future seasons."),
                new EraPreset(
                    "era_2026_end",
                    "2026 (Dec) — Endless Sandbox Era",
                    new GameDate(2026, 12, 1),
                    "Start at the close of 2026 and play endlessly into 2027+ with continuous academies, transfers & Majors.")
            };
        }

        public static IReadOnlyList<TimelineMilestone> GetGlobalMilestones()
        {
            return new[]
            {
                new TimelineMilestone(
                    "ms_2013_first_major",
                    new GameDate(2013, 11, 28),
                    "First Official Major Championship",
                    "Valve introduces Major championships with $250,000 prize pools and global prestige.",
                    new EraRulesetPatch
                    {
                        EraName = "Early Major Era",
                        HasMajorSystem = true,
                        EconomyScaleMultiplier = 0.25f,
                        TargetWorldTeamCount = 110
                    }),

                new TimelineMilestone(
                    "ms_2014_map_overpass_cobble",
                    new GameDate(2014, 7, 1),
                    "Active Duty Map Pool Expansion",
                    "Overpass, Cobblestone, and Cache join the competitive 7-map pool.",
                    new EraRulesetPatch
                    {
                        AddMaps = new List<string> { "de_overpass", "de_cobblestone", "de_cache" },
                        TargetWorldTeamCount = 135
                    }),

                new TimelineMilestone(
                    "ms_2017_growth",
                    new GameDate(2017, 1, 1),
                    "Global Franchising & Million-Dollar Circuit",
                    "International leagues expand prize pools and salaries across EU, CIS, NA, and Asia.",
                    new EraRulesetPatch
                    {
                        EraName = "Golden LAN Era",
                        EconomyScaleMultiplier = 0.55f,
                        TargetWorldTeamCount = 210
                    }),

                new TimelineMilestone(
                    "ms_2019_vertigo_replaces_cache",
                    new GameDate(2019, 3, 28),
                    "Map Pool Update: Vertigo In, Cache Out",
                    "Vertigo enters the Active Duty pool replacing Cache.",
                    new EraRulesetPatch
                    {
                        RemoveMaps = new List<string> { "de_cache", "de_cobblestone" },
                        AddMaps = new List<string> { "de_vertigo" },
                        TargetWorldTeamCount = 260
                    }),

                new TimelineMilestone(
                    "ms_2020_online_expansion",
                    new GameDate(2020, 3, 1),
                    "300-Team Ecosystem & Academy Boom",
                    "Regional circuits and academy teams reach peak roster density (~300 active teams).",
                    new EraRulesetPatch
                    {
                        EconomyScaleMultiplier = 0.75f,
                        TargetWorldTeamCount = 300
                    }),

                new TimelineMilestone(
                    "ms_2021_ancient_replaces_train",
                    new GameDate(2021, 5, 3),
                    "Map Pool Update: Ancient In, Train Out",
                    "Ancient joins the Active Duty map pool replacing Train.",
                    new EraRulesetPatch
                    {
                        RemoveMaps = new List<string> { "de_train" },
                        AddMaps = new List<string> { "de_ancient" }
                    }),

                new TimelineMilestone(
                    "ms_2022_anubis_replaces_dust2",
                    new GameDate(2022, 11, 18),
                    "Map Pool Update: Anubis In, Dust2 Out",
                    "Anubis enters the competitive rotation replacing Dust2.",
                    new EraRulesetPatch
                    {
                        RemoveMaps = new List<string> { "de_dust2" },
                        AddMaps = new List<string> { "de_anubis" }
                    }),

                new TimelineMilestone(
                    "ms_2023_cs2_mr12",
                    new GameDate(2023, 9, 27),
                    "Counter-Strike 2 Launch & MR12 Transition",
                    "CS2 replaces CS:GO. Competitive matches switch from MR15 to MR12 (first to 13 rounds).",
                    new EraRulesetPatch
                    {
                        EraName = "CS2 MR12 Era",
                        RoundsPerHalf = 12,
                        OvertimeRoundsPerHalf = 3,
                        IsCs2Engine = true,
                        EconomyScaleMultiplier = 0.90f,
                        TargetWorldTeamCount = 300
                    }),

                new TimelineMilestone(
                    "ms_2024_dust2_returns",
                    new GameDate(2024, 4, 25),
                    "Map Pool Update: Dust2 Returns, Overpass Out",
                    "Dust2 returns to the Active Duty map pool replacing Overpass.",
                    new EraRulesetPatch
                    {
                        RemoveMaps = new List<string> { "de_overpass" },
                        AddMaps = new List<string> { "de_dust2" }
                    }),

                new TimelineMilestone(
                    "ms_2025_vrs_era",
                    new GameDate(2025, 1, 1),
                    "VRS Official Ranking & Open Circuit",
                    "Valve Regional Standings (VRS) becomes the mandatory invite standard alongside HLTV rankings.",
                    new EraRulesetPatch
                    {
                        EraName = "Modern VRS Era",
                        HasVrsRanking = true,
                        EconomyScaleMultiplier = 1.0f,
                        TargetWorldTeamCount = 300
                    }),

                new TimelineMilestone(
                    "ms_2025_train_returns",
                    new GameDate(2025, 1, 6),
                    "CS2 Season 2 Map Pool: Train Returns",
                    "Train returns to the Active Duty map pool replacing Vertigo.",
                    new EraRulesetPatch
                    {
                        RemoveMaps = new List<string> { "de_vertigo" },
                        AddMaps = new List<string> { "de_train" }
                    }),

                new TimelineMilestone(
                    "ms_2025_overpass_returns",
                    new GameDate(2025, 7, 16),
                    "CS2 Season 3 Map Pool: Overpass Returns",
                    "Overpass returns to the Active Duty pool replacing Anubis.",
                    new EraRulesetPatch
                    {
                        RemoveMaps = new List<string> { "de_anubis" },
                        AddMaps = new List<string> { "de_overpass" }
                    }),

                new TimelineMilestone(
                    "ms_2026_global_circuit",
                    new GameDate(2026, 1, 19),
                    "2026 CS2 Global VRS Circuit",
                    "Anubis returns replacing Train; international prize pools and VRS circuit expand for 2026.",
                    new EraRulesetPatch
                    {
                        EraName = "2026 CS2 Global Circuit",
                        RemoveMaps = new List<string> { "de_train" },
                        AddMaps = new List<string> { "de_anubis" },
                        EconomyScaleMultiplier = 1.05f,
                        TargetWorldTeamCount = 300
                    }),

                new TimelineMilestone(
                    "ms_2026_endless_era",
                    new GameDate(2026, 12, 31),
                    "Endless Pro Circuit (2027+)",
                    "Historical timeline concludes; Majors, VRS rankings, academy generations, transfers, and rivalries continue endlessly.",
                    new EraRulesetPatch
                    {
                        EraName = "Endless Pro Era (2027+)",
                        EconomyScaleMultiplier = 1.10f,
                        TargetWorldTeamCount = 300
                    })
            };
        }
    }

    /// <summary>
    /// Evaluates initial EraRuleset for any start date and applies date-anchored milestones
    /// as the campaign calendar progresses.
    /// </summary>
    public sealed class TimelineService
    {
        private readonly List<TimelineMilestone> _milestones;
        private readonly HashSet<string> _triggeredMilestoneIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly IDomainEventBus _eventBus;

        public EraRuleset CurrentRuleset { get; private set; }
        public IReadOnlyCollection<string> TriggeredMilestoneIds => _triggeredMilestoneIds;

        public TimelineService(
            EraRuleset baseRuleset,
            IEnumerable<TimelineMilestone> milestones,
            GameDate startDate,
            IDomainEventBus eventBus = null,
            IEnumerable<string> alreadyTriggeredIds = null)
        {
            if (baseRuleset == null) throw new ArgumentNullException(nameof(baseRuleset));

            CurrentRuleset = baseRuleset.Clone();
            _eventBus = eventBus;

            _milestones = new List<TimelineMilestone>(milestones ?? Array.Empty<TimelineMilestone>());
            _milestones.Sort((a, b) => a.TriggerDate.CompareTo(b.TriggerDate));

            if (alreadyTriggeredIds != null)
            {
                foreach (string id in alreadyTriggeredIds)
                {
                    _triggeredMilestoneIds.Add(id);
                }
            }
            else
            {
                // Apply every milestone whose canonical date is on or before the chosen start date
                for (int i = 0; i < _milestones.Count; i++)
                {
                    TimelineMilestone m = _milestones[i];
                    if (m.TriggerDate <= startDate)
                    {
                        ApplyPatch(CurrentRuleset, m.Patch);
                        _triggeredMilestoneIds.Add(m.Id);
                    }
                }
            }
        }

        /// <summary>
        /// Checks and applies any milestones scheduled on or before currentDate that haven't fired yet.
        /// </summary>
        public IReadOnlyList<TimelineMilestone> EvaluateDate(GameDate currentDate)
        {
            var fired = new List<TimelineMilestone>();

            for (int i = 0; i < _milestones.Count; i++)
            {
                TimelineMilestone m = _milestones[i];
                if (_triggeredMilestoneIds.Contains(m.Id))
                {
                    continue;
                }

                if (m.TriggerDate <= currentDate)
                {
                    ApplyPatch(CurrentRuleset, m.Patch);
                    _triggeredMilestoneIds.Add(m.Id);
                    fired.Add(m);
                    _eventBus?.Publish(new EraMilestoneTriggeredEvent(m, CurrentRuleset.Clone()));
                }
            }

            return fired;
        }

        public IReadOnlyList<TimelineMilestone> GetUpcomingMilestones(GameDate currentDate)
        {
            var upcoming = new List<TimelineMilestone>();
            for (int i = 0; i < _milestones.Count; i++)
            {
                TimelineMilestone m = _milestones[i];
                if (!_triggeredMilestoneIds.Contains(m.Id) && m.TriggerDate > currentDate)
                {
                    upcoming.Add(m);
                }
            }

            return upcoming;
        }

        private static void ApplyPatch(EraRuleset ruleset, EraRulesetPatch patch)
        {
            if (!string.IsNullOrEmpty(patch.EraName)) ruleset.EraName = patch.EraName;
            if (patch.RoundsPerHalf.HasValue) ruleset.RoundsPerHalf = patch.RoundsPerHalf.Value;
            if (patch.OvertimeRoundsPerHalf.HasValue) ruleset.OvertimeRoundsPerHalf = patch.OvertimeRoundsPerHalf.Value;
            if (patch.IsCs2Engine.HasValue) ruleset.IsCs2Engine = patch.IsCs2Engine.Value;
            if (patch.HasMajorSystem.HasValue) ruleset.HasMajorSystem = patch.HasMajorSystem.Value;
            if (patch.HasVrsRanking.HasValue) ruleset.HasVrsRanking = patch.HasVrsRanking.Value;
            if (patch.EconomyScaleMultiplier.HasValue) ruleset.EconomyScaleMultiplier = patch.EconomyScaleMultiplier.Value;
            if (patch.TargetWorldTeamCount.HasValue) ruleset.TargetWorldTeamCount = patch.TargetWorldTeamCount.Value;

            if (patch.ReplaceMapPool != null)
            {
                ruleset.ActiveMapPool = new List<string>(patch.ReplaceMapPool);
            }

            if (patch.RemoveMaps != null)
            {
                for (int i = 0; i < patch.RemoveMaps.Count; i++)
                {
                    ruleset.ActiveMapPool.Remove(patch.RemoveMaps[i]);
                }
            }

            if (patch.AddMaps != null)
            {
                for (int i = 0; i < patch.AddMaps.Count; i++)
                {
                    string map = patch.AddMaps[i];
                    if (!ruleset.ActiveMapPool.Contains(map))
                    {
                        ruleset.ActiveMapPool.Add(map);
                    }
                }
            }
        }
    }
}
