using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Domain.Common;
using CSManager.Domain.Organization;
using CSManager.Domain.Staff;
using CSManager.Domain.World;

namespace CSManager.Simulation.Staff
{
    public static class StaffService
    {
        private static readonly string[] StaffFirstNames =
        {
            "Danny", "Andrey", "Remy", "Dennis", "Bjorn", "Sergey", "Wilton", "Filip",
            "Robert", "Aleksandr", "Torbjorn", "Damian", "Vincent", "Henrik", "Jakub", "Lukas"
        };

        private static readonly string[] StaffLastNames =
        {
            "Sorensen", "Gorodenskiy", "Quoniam", "Nielsen", "Persson", "Zonic", "Prado", "Kubski",
            "Dahlstrom", "B1ade", "MaT", "Ruggiero", "Kassad", "Kowalski", "Sato", "Carter"
        };

        public static void PopulateInitialStaff(WorldState state, IRandom rng)
        {
            if (state == null) return;

            var roles = (StaffRole[])Enum.GetValues(typeof(StaffRole));
            var regions = (EsportsRegion[])Enum.GetValues(typeof(EsportsRegion));

            // Curated recognizable head coaches / analysts
            AddPreset(state, "stf_zonic", "Danny \"z0nic\" Sorensen", "zonic", "DK", EsportsRegion.Europe, 36, StaffRole.HeadCoach, 92f, 12, "Tactical Structure");
            AddPreset(state, "stf_b1ad3", "Andrey \"B1ad3X\" Gorodenskiy", "B1ad3", "UA", EsportsRegion.CIS, 38, StaffRole.HeadCoach, 94f, 14, "System & Youth Development");
            AddPreset(state, "stf_xtqzzz", "Remy \"XTQZZ\" Quoniam", "XTQZZZ", "FR", EsportsRegion.Europe, 34, StaffRole.HeadCoach, 85f, 9, "Team Synergy");
            AddPreset(state, "stf_hally", "Sergey \"h4lly\" Shavaev", "hally", "RU", EsportsRegion.CIS, 31, StaffRole.HeadCoach, 87f, 7, "Aggressive Meta");
            AddPreset(state, "stf_sycrone", "Dennis \"sycr0ne\" Nielsen", "sycrone", "DK", EsportsRegion.Europe, 29, StaffRole.HeadCoach, 86f, 6, "Youth Integration");
            AddPreset(state, "stf_overdrive", "Alexey \"OverDr1ve\" Birukov", "OverDrive", "RU", EsportsRegion.CIS, 35, StaffRole.Scout, 89f, 10, "CIS & EU Wonderkids");
            AddPreset(state, "stf_mind", "Mia \"MindForge\" Lind", "Astralis Performance Staff", "DK", EsportsRegion.Europe, 32, StaffRole.Psychologist, 88f, 8, "LAN Stress Management");

            // Generate market pool across all 8 roles (ensures plenty of free agents in every era)
            for (int i = 1; i <= 144; i++)
            {
                StaffRole role = roles[i % roles.Length];
                EsportsRegion region = regions[rng.NextInt(regions.Length)];
                float skill = rng.Range(48f, 88f);
                int exp = rng.Range(2, 14);
                string first = StaffFirstNames[rng.NextInt(StaffFirstNames.Length)];
                string last = StaffLastNames[rng.NextInt(StaffLastNames.Length)];

                state.StaffMembers.Add(new StaffMember
                {
                    Id = $"stf_proc_{i:D3}",
                    FullName = $"{first} {last}",
                    InspiredBy = "Procedural Specialist",
                    Nationality = region.ToString().Substring(0, 2).ToUpperInvariant(),
                    Region = region,
                    Age = rng.Range(24, 48),
                    Role = role,
                    Skill = skill,
                    ExperienceYears = exp,
                    Specialization = DefaultSpecialization(role),
                    MonthlySalary = CalculateSalary(skill, state.ActiveRuleset.EconomyScaleMultiplier),
                    OrganizationId = string.Empty
                });
            }

            // Assign starter coaches to top AI orgs while keeping at least 6 Head Coaches free on the market
            int freeHeadCoaches = 0;
            for (int i = 0; i < state.StaffMembers.Count; i++)
            {
                if (state.StaffMembers[i].Role == StaffRole.HeadCoach) freeHeadCoaches++;
            }

            for (int i = 0; i < state.Organizations.Count && freeHeadCoaches > 6; i++)
            {
                Organization org = state.Organizations[i];
                if (org.IsPlayerControlled || org.Reputation < 780) continue;

                StaffMember freeCoach = state.StaffMembers.Find(s => string.IsNullOrEmpty(s.OrganizationId) && s.Role == StaffRole.HeadCoach);
                if (freeCoach != null)
                {
                    freeCoach.OrganizationId = org.Id;
                    org.StaffIds.Add(freeCoach.Id);
                    freeHeadCoaches--;
                }
            }
        }

        public static List<StaffMember> GetOrganizationStaff(WorldState state, string orgId)
        {
            var result = new List<StaffMember>();
            if (state?.StaffMembers == null || string.IsNullOrEmpty(orgId)) return result;

            for (int i = 0; i < state.StaffMembers.Count; i++)
            {
                if (string.Equals(state.StaffMembers[i].OrganizationId, orgId, StringComparison.Ordinal))
                {
                    result.Add(state.StaffMembers[i]);
                }
            }
            return result;
        }

        public static List<StaffMember> GetFreeAgentStaff(WorldState state, StaffRole? filterRole = null)
        {
            var result = new List<StaffMember>();
            if (state?.StaffMembers == null) return result;

            for (int i = 0; i < state.StaffMembers.Count; i++)
            {
                StaffMember s = state.StaffMembers[i];
                if (!string.IsNullOrEmpty(s.OrganizationId)) continue;
                if (filterRole.HasValue && s.Role != filterRole.Value) continue;
                result.Add(s);
            }

            result.Sort((a, b) => b.Skill.CompareTo(a.Skill));
            return result;
        }

        public static StaffModifierSummary GetModifiers(WorldState state, string orgId)
        {
            var summary = new StaffModifierSummary();
            List<StaffMember> staff = GetOrganizationStaff(state, orgId);

            for (int i = 0; i < staff.Count; i++)
            {
                StaffMember s = staff[i];
                float normalized = s.Skill / 100f;
                switch (s.Role)
                {
                    case StaffRole.HeadCoach:
                        summary.TrainingEfficiencyMultiplier += 0.28f * normalized;
                        summary.TacticsBonus += 8f * normalized;
                        break;
                    case StaffRole.AssistantCoach:
                        summary.TrainingEfficiencyMultiplier += 0.16f * normalized;
                        summary.YouthGrowthBonus += 0.25f * normalized;
                        break;
                    case StaffRole.Analyst:
                        summary.TacticsBonus += 6f * normalized;
                        break;
                    case StaffRole.Scout:
                        summary.ScoutingSpeedMultiplier += 0.90f * normalized;
                        break;
                    case StaffRole.Manager:
                        summary.NegotiationDiscount = Math.Min(0.25f, summary.NegotiationDiscount + 0.18f * normalized);
                        break;
                    case StaffRole.Psychologist:
                        summary.MoraleRecoveryBonus += 1.6f * normalized;
                        break;
                    case StaffRole.PRManager:
                        summary.FanGrowthMultiplier += 0.45f * normalized;
                        break;
                    case StaffRole.PerformanceCoach:
                        summary.FatigueReductionMultiplier = Math.Max(0.55f, summary.FatigueReductionMultiplier - 0.30f * normalized);
                        break;
                }
            }

            return summary;
        }

        public static bool HireStaff(WorldState state, string orgId, string staffId, out string message)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            StaffMember staff = state?.StaffMembers.Find(s => string.Equals(s.Id, staffId, StringComparison.Ordinal));

            if (org == null || staff == null)
            {
                message = "Организация или специалист не найдены.";
                return false;
            }

            if (!string.IsNullOrEmpty(staff.OrganizationId))
            {
                message = "Специалист уже работает в другой организации.";
                return false;
            }

            double signingFee = staff.MonthlySalary;
            if (org.Balance < signingFee)
            {
                message = $"Недостаточно средств для найма (нужно ${signingFee:N0}).";
                return false;
            }

            org.Balance -= signingFee;
            staff.OrganizationId = org.Id;
            if (!org.StaffIds.Contains(staff.Id))
            {
                org.StaffIds.Add(staff.Id);
            }

            message = $"Нанят {staff.FullName} ({staff.Role}) за ${staff.MonthlySalary:N0}/мес.";
            return true;
        }

        public static bool FireStaff(WorldState state, string orgId, string staffId)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            StaffMember staff = state?.StaffMembers.Find(s => string.Equals(s.Id, staffId, StringComparison.Ordinal));
            if (org == null || staff == null || !string.Equals(staff.OrganizationId, orgId, StringComparison.Ordinal))
            {
                return false;
            }

            staff.OrganizationId = string.Empty;
            org.StaffIds.Remove(staff.Id);
            return true;
        }

        private static void AddPreset(
            WorldState state,
            string id,
            string name,
            string inspiredBy,
            string nat,
            EsportsRegion region,
            int age,
            StaffRole role,
            float skill,
            int exp,
            string spec)
        {
            state.StaffMembers.Add(new StaffMember
            {
                Id = id,
                FullName = name,
                InspiredBy = inspiredBy,
                Nationality = nat,
                Region = region,
                Age = age,
                Role = role,
                Skill = skill,
                ExperienceYears = exp,
                Specialization = spec,
                MonthlySalary = CalculateSalary(skill, state.ActiveRuleset.EconomyScaleMultiplier),
                OrganizationId = string.Empty
            });
        }

        private static double CalculateSalary(float skill, float eraMultiplier)
        {
            double base2025 = 1800.0 + Math.Pow(Math.Max(1.0, skill - 40.0), 1.95) * 4.0;
            return Math.Max(400.0, Math.Round((base2025 * eraMultiplier) / 50.0) * 50.0);
        }

        private static string DefaultSpecialization(StaffRole role)
        {
            switch (role)
            {
                case StaffRole.HeadCoach: return "Macro & Discipline";
                case StaffRole.AssistantCoach: return "Individual Mechanics";
                case StaffRole.Analyst: return "Anti-Strat & Demo Study";
                case StaffRole.Scout: return "Regional Talent Scouting";
                case StaffRole.Manager: return "Contracts & Logistics";
                case StaffRole.Psychologist: return "Mental Resilience";
                case StaffRole.PRManager: return "Brand & Fan Engagement";
                default: return "Physical & Recovery";
            }
        }
    }
}
