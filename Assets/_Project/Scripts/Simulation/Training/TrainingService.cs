using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Training;
using CSManager.Domain.World;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Simulation.Training
{
    public static class TrainingService
    {
        public static bool StartBootcamp(WorldState state, string orgId, GameDate currentDate, int durationDays, out string message)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            if (org == null)
            {
                message = "Организация не найдена.";
                return false;
            }

            if (durationDays < 3 || durationDays > 30)
            {
                message = "Длительность буткемпа должна быть от 3 до 30 дней.";
                return false;
            }

            double dailyCost = Math.Max(250.0, Math.Round((2200.0 * state.ActiveRuleset.EconomyScaleMultiplier) / 50.0) * 50.0);
            double upfrontEstimate = dailyCost * durationDays;
            if (org.Balance < upfrontEstimate)
            {
                message = $"Недостаточно средств на {durationDays}-дневный буткемп (нужно ${upfrontEstimate:N0}).";
                return false;
            }

            org.Bootcamp = new BootcampState
            {
                IsActive = true,
                EndDateIso = currentDate.AddDays(durationDays).ToIsoString(),
                DailyCost = dailyCost
            };

            message = $"Буткемп запущен до {org.Bootcamp.EndDateIso} (${dailyCost:N0}/день).";
            return true;
        }

        public static void ProcessDailyTraining(WorldState state, GameDate currentDate, IRandom rng)
        {
            if (state?.Teams == null) return;

            var orgLookup = new Dictionary<string, Organization>(StringComparer.Ordinal);
            for (int i = 0; i < state.Organizations.Count; i++)
            {
                orgLookup[state.Organizations[i].Id] = state.Organizations[i];
            }

            // Pre-index players by TeamId once per day (O(N) instead of O(Teams * Players))
            var playersByTeam = new Dictionary<string, List<Player>>(state.Teams.Count, StringComparer.Ordinal);
            for (int i = 0; i < state.Players.Count; i++)
            {
                Player p = state.Players[i];
                if (string.IsNullOrEmpty(p.TeamId) || p.Status == RosterStatus.Retired) continue;
                if (!playersByTeam.TryGetValue(p.TeamId, out List<Player> list))
                {
                    list = new List<Player>(6);
                    playersByTeam[p.TeamId] = list;
                }
                list.Add(p);
            }

            // Expire finished bootcamps and charge active ones
            for (int i = 0; i < state.Organizations.Count; i++)
            {
                Organization org = state.Organizations[i];
                if (org.Bootcamp != null && org.Bootcamp.IsActive)
                {
                    GameDate end = GameDate.Parse(org.Bootcamp.EndDateIso);
                    if (currentDate > end || org.Balance < org.Bootcamp.DailyCost)
                    {
                        org.Bootcamp.IsActive = false;
                    }
                    else
                    {
                        org.Balance -= org.Bootcamp.DailyCost;
                    }
                }
            }

            // Apply scheduled training for player organization and Tier1/Tier2 teams
            for (int t = 0; t < state.Teams.Count; t++)
            {
                Team team = state.Teams[t];
                if (!orgLookup.TryGetValue(team.OrganizationId, out Organization org)) continue;

                bool isDetailedTeam = org.IsPlayerControlled || team.Tier <= TeamTier.Tier2;
                if (!isDetailedTeam) continue;

                WeeklyTrainingSchedule schedule = team.TrainingSchedule ?? WeeklyTrainingSchedule.CreateDefault();
                TrainingDaySlot slot = schedule.GetSlot(currentDate.DayOfWeek);
                if (slot == null) continue;

                StaffModifierSummary mods = StaffService.GetModifiers(state, org.Id);
                bool bootcamp = org.Bootcamp != null && org.Bootcamp.IsActive;
                float bootcampMult = bootcamp ? 1.55f : 1.0f;
                int facilityLevel = org.Infrastructure != null ? org.Infrastructure.TrainingFacilityLevel : 1;
                float facilityMult = 1.0f + (facilityLevel - 1) * 0.08f;

                float intensityGain = IntensityGainMultiplier(slot.Intensity);
                float intensityFatigue = IntensityFatigueCost(slot.Intensity) * mods.FatigueReductionMultiplier * (bootcamp ? 1.25f : 1.0f);

                if (!playersByTeam.TryGetValue(team.Id, out List<Player> players)) continue;
                for (int pIdx = 0; pIdx < players.Count; pIdx++)
                {
                    Player p = players[pIdx];
                    if (slot.Type == TrainingType.Recovery)
                    {
                        p.Fatigue = Math.Max(0f, p.Fatigue - 12f * (2f - mods.FatigueReductionMultiplier));
                        p.Morale = Math.Min(99f, p.Morale + 2.2f + mods.MoraleRecoveryBonus);
                        continue;
                    }

                    // Over-fatigued players train poorly and lose morale
                    float fatigueEfficiency = p.Fatigue > 75f ? 0.35f : (p.Fatigue > 55f ? 0.70f : 1.0f);
                    float headroomFactor = p.OverallRating < p.Potential ? 1.15f : 0.45f;
                    float delta = 0.08f * intensityGain * mods.TrainingEfficiencyMultiplier * facilityMult * bootcampMult * fatigueEfficiency * headroomFactor;

                    ApplyTrainingEffect(p, team, slot, delta, mods, rng);
                    p.Fatigue = Math.Min(100f, p.Fatigue + intensityFatigue);

                    if (p.Fatigue > 82f)
                    {
                        p.Morale = Math.Max(15f, p.Morale - 1.5f);
                    }
                    else
                    {
                        p.Morale = Math.Min(99f, p.Morale + mods.MoraleRecoveryBonus * 0.25f);
                    }
                }
            }
        }

        private static void ApplyTrainingEffect(
            Player p,
            Team team,
            TrainingDaySlot slot,
            float delta,
            StaffModifierSummary mods,
            IRandom rng)
        {
            PlayerGameplayAttributes g = p.Gameplay;
            PlayerMentalAttributes m = p.Mental;

            switch (slot.Type)
            {
                case TrainingType.AimTraining:
                    g.Aim = Clamp(g.Aim + delta * 1.4f);
                    g.CrosshairPlacement = Clamp(g.CrosshairPlacement + delta * 1.1f);
                    break;
                case TrainingType.ReflexTraining:
                    g.Reflexes = Clamp(g.Reflexes + delta * 1.4f);
                    g.EntryFragging = Clamp(g.EntryFragging + delta * 0.8f);
                    break;
                case TrainingType.Movement:
                    g.Movement = Clamp(g.Movement + delta * 1.4f);
                    g.Positioning = Clamp(g.Positioning + delta * 0.7f);
                    break;
                case TrainingType.UtilityPractice:
                    g.UtilityUsage = Clamp(g.UtilityUsage + delta * 1.5f);
                    g.Trading = Clamp(g.Trading + delta * 0.7f);
                    break;
                case TrainingType.TeamTactics:
                    g.GameSense = Clamp(g.GameSense + delta * 1.1f);
                    g.Positioning = Clamp(g.Positioning + delta * 1.0f);
                    team.TeamSynergy = Math.Min(100f, team.TeamSynergy + 0.12f * mods.TrainingEfficiencyMultiplier);
                    break;
                case TrainingType.MapPractice:
                    g.Positioning = Clamp(g.Positioning + delta * 0.9f);
                    g.UtilityUsage = Clamp(g.UtilityUsage + delta * 0.8f);
                    if (!string.IsNullOrEmpty(slot.TargetMapId))
                    {
                        MapComfortEntry entry = team.MapComforts.Find(c => c.MapId == slot.TargetMapId);
                        if (entry != null)
                        {
                            entry.Comfort = Math.Min(100f, entry.Comfort + 0.22f);
                        }
                    }
                    break;
                case TrainingType.DemoReview:
                    g.GameSense = Clamp(g.GameSense + delta * 1.2f);
                    g.Adaptability = Clamp(g.Adaptability + delta * 1.1f);
                    g.Consistency = Clamp(g.Consistency + delta * 0.9f);
                    break;
                case TrainingType.TeamCommunication:
                    g.Communication = Clamp(g.Communication + delta * 1.3f);
                    m.Teamwork = Clamp(m.Teamwork + delta * 1.2f);
                    team.TeamSynergy = Math.Min(100f, team.TeamSynergy + 0.14f);
                    break;
                case TrainingType.MentalTraining:
                    g.Clutch = Clamp(g.Clutch + delta * 0.9f);
                    m.StressResistance = Clamp(m.StressResistance + delta * 1.3f);
                    m.Confidence = Clamp(m.Confidence + delta * 1.1f);
                    p.Morale = Math.Min(99f, p.Morale + 1.8f + mods.MoraleRecoveryBonus);
                    break;
            }
        }

        private static float IntensityGainMultiplier(TrainingIntensity intensity)
        {
            switch (intensity)
            {
                case TrainingIntensity.Light: return 0.65f;
                case TrainingIntensity.Intense: return 1.45f;
                default: return 1.0f;
            }
        }

        private static float IntensityFatigueCost(TrainingIntensity intensity)
        {
            switch (intensity)
            {
                case TrainingIntensity.Light: return 2.2f;
                case TrainingIntensity.Intense: return 7.2f;
                default: return 4.2f;
            }
        }

        private static float Clamp(float v) => Math.Max(20f, Math.Min(99f, v));
    }
}
