using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Events;
using CSManager.Core.Time;

namespace CSManager.Tests.EditMode
{
    public sealed class GameCalendarTests
    {
        [Test]
        public void AdvanceOneDay_IncrementsDateAndConsumesScheduledEvents()
        {
            var bus = new DomainEventBus();
            var calendar = new GameCalendar(new GameDate(2012, 8, 21), bus);
            calendar.ScheduleEvent(new CalendarEvent("ev1", new GameDate(2012, 8, 22), CalendarEventCategory.Match, "Opening Match", true));

            DayAdvancedEvent received = null;
            bus.Subscribe<DayAdvancedEvent>(e => received = e);

            IReadOnlyList<CalendarEvent> events = calendar.AdvanceOneDay();

            Assert.AreEqual(new GameDate(2012, 8, 22), calendar.CurrentDate);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual("ev1", events[0].Id);
            Assert.NotNull(received);
            Assert.AreEqual(new GameDate(2012, 8, 21), received.PreviousDate);
            Assert.AreEqual(0, calendar.GetEventsOn(new GameDate(2012, 8, 22)).Count);
        }

        [Test]
        public void FastForwardTo_StopsOnInterruptingEventBeforeTargetDate()
        {
            var calendar = new GameCalendar(new GameDate(2023, 9, 1));
            calendar.ScheduleEvent(new CalendarEvent("non_blocking", new GameDate(2023, 9, 5), CalendarEventCategory.Training, "Bootcamp", interruptsFastForward: false));
            calendar.ScheduleEvent(new CalendarEvent("match_day", new GameDate(2023, 9, 10), CalendarEventCategory.Match, "Major Qualifier", interruptsFastForward: true));

            int tickCount = 0;
            FastForwardResult result = calendar.FastForwardTo(new GameDate(2023, 9, 20), (_, __) => tickCount++);

            Assert.AreEqual(FastForwardStopReason.InterruptedByEvent, result.StopReason);
            Assert.AreEqual(new GameDate(2023, 9, 10), result.EndDate);
            Assert.AreEqual(9, result.DaysSimulated);
            Assert.AreEqual(9, tickCount);
            Assert.AreEqual(1, result.InterruptingEvents.Count);
            Assert.AreEqual("match_day", result.InterruptingEvents[0].Id);
        }

        [Test]
        public void FastForwardTo_ReachesTargetDateWhenNoInterrupts()
        {
            var calendar = new GameCalendar(new GameDate(2025, 1, 1));
            calendar.ScheduleEvent(new CalendarEvent("routine", new GameDate(2025, 1, 3), CalendarEventCategory.Training, "Practice", interruptsFastForward: false));

            FastForwardResult result = calendar.FastForwardTo(new GameDate(2025, 1, 8));

            Assert.AreEqual(FastForwardStopReason.ReachedTargetDate, result.StopReason);
            Assert.AreEqual(new GameDate(2025, 1, 8), calendar.CurrentDate);
            Assert.AreEqual(7, result.DaysSimulated);
        }
    }
}
