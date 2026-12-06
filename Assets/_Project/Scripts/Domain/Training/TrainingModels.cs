using System;
using System.Collections.Generic;

namespace CSManager.Domain.Training
{
    public enum TrainingType
    {
        AimTraining = 0,
        ReflexTraining = 1,
        Movement = 2,
        UtilityPractice = 3,
        TeamTactics = 4,
        MapPractice = 5,
        DemoReview = 6,
        TeamCommunication = 7,
        MentalTraining = 8,
        Recovery = 9
    }

    public enum TrainingIntensity
    {
        Light = 0,
        Normal = 1,
        Intense = 2
    }

    public sealed class TrainingDaySlot
    {
        public DayOfWeek Day { get; set; }
        public TrainingType Type { get; set; }
        public TrainingIntensity Intensity { get; set; } = TrainingIntensity.Normal;
        public string TargetMapId { get; set; }
    }

    public sealed class WeeklyTrainingSchedule
    {
        public List<TrainingDaySlot> Days { get; set; } = new List<TrainingDaySlot>();

        public static WeeklyTrainingSchedule CreateDefault()
        {
            return new WeeklyTrainingSchedule
            {
                Days = new List<TrainingDaySlot>
                {
                    new TrainingDaySlot { Day = DayOfWeek.Monday, Type = TrainingType.AimTraining, Intensity = TrainingIntensity.Normal },
                    new TrainingDaySlot { Day = DayOfWeek.Tuesday, Type = TrainingType.TeamTactics, Intensity = TrainingIntensity.Normal },
                    new TrainingDaySlot { Day = DayOfWeek.Wednesday, Type = TrainingType.UtilityPractice, Intensity = TrainingIntensity.Normal },
                    new TrainingDaySlot { Day = DayOfWeek.Thursday, Type = TrainingType.MapPractice, Intensity = TrainingIntensity.Normal, TargetMapId = "de_mirage" },
                    new TrainingDaySlot { Day = DayOfWeek.Friday, Type = TrainingType.DemoReview, Intensity = TrainingIntensity.Light },
                    new TrainingDaySlot { Day = DayOfWeek.Saturday, Type = TrainingType.TeamCommunication, Intensity = TrainingIntensity.Light },
                    new TrainingDaySlot { Day = DayOfWeek.Sunday, Type = TrainingType.Recovery, Intensity = TrainingIntensity.Light }
                }
            };
        }

        public TrainingDaySlot GetSlot(DayOfWeek day)
        {
            for (int i = 0; i < Days.Count; i++)
            {
                if (Days[i].Day == day) return Days[i];
            }
            return null;
        }
    }

    public sealed class BootcampState
    {
        public bool IsActive { get; set; }
        public string EndDateIso { get; set; }
        public double DailyCost { get; set; }
    }
}
