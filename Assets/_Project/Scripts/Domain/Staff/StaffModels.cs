using System;
using CSManager.Domain.Common;

namespace CSManager.Domain.Staff
{
    public enum StaffRole
    {
        HeadCoach = 0,
        AssistantCoach = 1,
        Analyst = 2,
        Scout = 3,
        Manager = 4,
        Psychologist = 5,
        PRManager = 6,
        PerformanceCoach = 7
    }

    public sealed class StaffMember
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string InspiredBy { get; set; }
        public string Nationality { get; set; }
        public EsportsRegion Region { get; set; }
        public int Age { get; set; }
        public StaffRole Role { get; set; }
        public float Skill { get; set; }        // 30..99
        public int ExperienceYears { get; set; }
        public string Specialization { get; set; }
        public double MonthlySalary { get; set; }
        public string OrganizationId { get; set; } // empty if free agent
    }

    public sealed class StaffModifierSummary
    {
        public float TrainingEfficiencyMultiplier { get; set; } = 1.0f;
        public float YouthGrowthBonus { get; set; }
        public float TacticsBonus { get; set; }
        public float ScoutingSpeedMultiplier { get; set; } = 1.0f;
        public float NegotiationDiscount { get; set; } // 0..0.25
        public float MoraleRecoveryBonus { get; set; }
        public float FatigueReductionMultiplier { get; set; } = 1.0f;
        public float FanGrowthMultiplier { get; set; } = 1.0f;
    }
}
