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
        private static readonly Dictionary<EsportsRegion, string[]> RegionalFirstNames = new Dictionary<EsportsRegion, string[]>
        {
            { EsportsRegion.Europe, new[] { "Henrik", "Kasper", "Mikkel", "Thomas", "Jakub", "Lukas", "Marc", "Stefan", "Jonas", "Hugo" } },
            { EsportsRegion.CIS, new[] { "Andrey", "Sergey", "Alexey", "Dmitry", "Vladislav", "Artem", "Evgeny", "Igor", "Nikolay", "Anton" } },
            { EsportsRegion.NorthAmerica, new[] { "Ryan", "Tyler", "Matthew", "Jordan", "Austin", "Trevor", "Brandon", "Cole", "Nathan", "Dylan" } },
            { EsportsRegion.SouthAmerica, new[] { "Rafael", "Bruno", "Gabriel", "Thiago", "Leonardo", "Felipe", "Matheus", "Lucas", "Pedro", "Gustavo" } },
            { EsportsRegion.Asia, new[] { "Min-Jun", "Wei", "Kenji", "Bat-Erdene", "Hao", "Tae-Hyun", "Jian", "Ren", "Kaito", "Zhe" } },
            { EsportsRegion.Oceania, new[] { "Lachlan", "Mitchell", "Connor", "Cooper", "Callum", "Liam", "Brodie", "Hayden", "Declan", "Toby" } }
        };

        private static readonly Dictionary<EsportsRegion, string[]> RegionalLastNames = new Dictionary<EsportsRegion, string[]>
        {
            { EsportsRegion.Europe, new[] { "Nielsen", "Lindqvist", "Kowalski", "Schmidt", "Bakker", "Rousseau", "Salo", "Novak", "Jensen", "Mueller" } },
            { EsportsRegion.CIS, new[] { "Smirnov", "Petrov", "Volkov", "Sokolov", "Kovalenko", "Morozov", "Bondar", "Voronov", "Orlov", "Pavlov" } },
            { EsportsRegion.NorthAmerica, new[] { "Carter", "Brooks", "Bennett", "Hayes", "Foster", "Reed", "Cooper", "Morgan", "Parker", "Miller" } },
            { EsportsRegion.SouthAmerica, new[] { "Silva", "Santos", "Oliveira", "Pereira", "Costa", "Almeida", "Ferreira", "Ribeiro", "Carvalho", "Mendes" } },
            { EsportsRegion.Asia, new[] { "Kim", "Chen", "Tanaka", "Wang", "Park", "Liu", "Sato", "Zhang", "Bold", "Lee" } },
            { EsportsRegion.Oceania, new[] { "Smith", "Kelly", "Taylor", "Wilson", "Edwards", "Campbell", "Stewart", "Murphy", "Walker", "Brown" } }
        };

        private static readonly Dictionary<EsportsRegion, string> DefaultNats = new Dictionary<EsportsRegion, string>
        {
            { EsportsRegion.Europe, "EU" },
            { EsportsRegion.CIS, "RU" },
            { EsportsRegion.NorthAmerica, "US" },
            { EsportsRegion.SouthAmerica, "BR" },
            { EsportsRegion.Asia, "CN" },
            { EsportsRegion.Oceania, "AU" }
        };

        public static void PopulateInitialStaff(WorldState state, IRandom rng)
        {
            if (state == null) return;

            var roles = (StaffRole[])Enum.GetValues(typeof(StaffRole));
            var regions = (EsportsRegion[])Enum.GetValues(typeof(EsportsRegion));

            // 1. Seed all 56 curated recognizable staff members across all 8 roles
            IReadOnlyList<HistoricalStaffTemplate> presets = HistoricalStaffCatalog.GetAllTemplates();
            for (int i = 0; i < presets.Count; i++)
            {
                HistoricalStaffTemplate t = presets[i];
                var member = new StaffMember
                {
                    Id = t.Id,
                    FullName = t.FullName,
                    InspiredBy = t.InspiredBy,
                    Nationality = t.Nationality,
                    Region = t.Region,
                    Age = t.Age,
                    Role = t.Role,
                    Skill = t.Skill,
                    ExperienceYears = t.ExperienceYears,
                    Specialization = t.Specialization,
                    MonthlySalary = CalculateSalary(t.Skill, state.ActiveRuleset.EconomyScaleMultiplier),
                    OrganizationId = string.Empty
                };

                if (!string.IsNullOrEmpty(t.PreferredOrgId))
                {
                    Organization org = state.Organizations.Find(o => !o.IsPlayerControlled && string.Equals(o.Id, t.PreferredOrgId, StringComparison.Ordinal));
                    if (org != null && !org.StaffIds.Exists(sid => state.StaffMembers.Exists(x => x.Id == sid && x.Role == t.Role)))
                    {
                        member.OrganizationId = org.Id;
                        org.StaffIds.Add(member.Id);
                    }
                }

                state.StaffMembers.Add(member);
            }

            // 2. Generate market pool across all 8 roles (160 specialists across all regions)
            for (int i = 1; i <= 160; i++)
            {
                StaffRole role = roles[i % roles.Length];
                EsportsRegion region = regions[rng.NextInt(regions.Length)];
                float skill = rng.Range(48f, 87f);
                int exp = rng.Range(2, 14);
                string[] fPool = RegionalFirstNames[region];
                string[] lPool = RegionalLastNames[region];
                string first = fPool[rng.NextInt(fPool.Length)];
                string last = lPool[rng.NextInt(lPool.Length)];

                state.StaffMembers.Add(new StaffMember
                {
                    Id = $"stf_proc_{i:D3}",
                    FullName = $"{first} {last}",
                    InspiredBy = "Procedural Specialist",
                    Nationality = DefaultNats[region],
                    Region = region,
                    Age = rng.Range(24, 50),
                    Role = role,
                    Skill = skill,
                    ExperienceYears = exp,
                    Specialization = DefaultSpecialization(role),
                    MonthlySalary = CalculateSalary(skill, state.ActiveRuleset.EconomyScaleMultiplier),
                    OrganizationId = string.Empty
                });
            }

            // 3. Assign starter Head Coaches to remaining top AI orgs while keeping at least 8 Head Coaches free on the market
            int freeHeadCoaches = 0;
            for (int i = 0; i < state.StaffMembers.Count; i++)
            {
                if (string.IsNullOrEmpty(state.StaffMembers[i].OrganizationId) && state.StaffMembers[i].Role == StaffRole.HeadCoach)
                {
                    freeHeadCoaches++;
                }
            }

            for (int i = 0; i < state.Organizations.Count && freeHeadCoaches > 8; i++)
            {
                Organization org = state.Organizations[i];
                if (org.IsPlayerControlled || org.Reputation < 760) continue;
                bool hasCoach = org.StaffIds.Exists(sid => state.StaffMembers.Exists(x => x.Id == sid && x.Role == StaffRole.HeadCoach));
                if (hasCoach) continue;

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
