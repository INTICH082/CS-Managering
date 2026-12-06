using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Events;
using CSManager.Core.Time;
using CSManager.Domain.Timeline;

namespace CSManager.Tests.EditMode
{
    public sealed class TimelineServiceTests
    {
        [Test]
        public void StartingIn2012_HasMr15AndNoMajorsOrVrs()
        {
            var service = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                new GameDate(2012, 8, 21));

            Assert.AreEqual(15, service.CurrentRuleset.RoundsPerHalf);
            Assert.AreEqual(16, service.CurrentRuleset.RoundsToWinRegulation);
            Assert.IsFalse(service.CurrentRuleset.HasMajorSystem);
            Assert.IsFalse(service.CurrentRuleset.IsCs2Engine);
            Assert.IsFalse(service.CurrentRuleset.HasVrsRanking);
            Assert.AreEqual(60, service.CurrentRuleset.TargetWorldTeamCount);
        }

        [Test]
        public void StartingIn2012_AndAdvancingTo2025_TriggersCs2Mr12AndVrsMilestones()
        {
            var bus = new DomainEventBus();
            var firedEvents = new List<EraMilestoneTriggeredEvent>();
            bus.Subscribe<EraMilestoneTriggeredEvent>(e => firedEvents.Add(e));

            var service = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                new GameDate(2012, 8, 21),
                bus);

            // Advance to CS2 launch date
            IReadOnlyList<TimelineMilestone> upToCs2 = service.EvaluateDate(new GameDate(2023, 9, 27));
            Assert.IsTrue(upToCs2.Count > 0);
            Assert.IsTrue(service.CurrentRuleset.IsCs2Engine);
            Assert.AreEqual(12, service.CurrentRuleset.RoundsPerHalf);
            Assert.AreEqual(13, service.CurrentRuleset.RoundsToWinRegulation);
            Assert.IsFalse(service.CurrentRuleset.HasVrsRanking);

            // Advance to 2025 VRS launch
            service.EvaluateDate(new GameDate(2025, 1, 1));
            Assert.IsTrue(service.CurrentRuleset.HasVrsRanking);
            Assert.AreEqual(300, service.CurrentRuleset.TargetWorldTeamCount);
            Assert.Contains("de_dust2", service.CurrentRuleset.ActiveMapPool);
            Assert.Contains("de_anubis", service.CurrentRuleset.ActiveMapPool);
            Assert.AreEqual(10, firedEvents.Count);
        }

        [Test]
        public void StartingIn2025_AppliesPriorMilestonesImmediately()
        {
            var service = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                new GameDate(2025, 2, 1));

            Assert.AreEqual(12, service.CurrentRuleset.RoundsPerHalf);
            Assert.IsTrue(service.CurrentRuleset.IsCs2Engine);
            Assert.IsTrue(service.CurrentRuleset.HasMajorSystem);
            Assert.IsTrue(service.CurrentRuleset.HasVrsRanking);
            Assert.AreEqual(300, service.CurrentRuleset.TargetWorldTeamCount);
        }
    }
}
