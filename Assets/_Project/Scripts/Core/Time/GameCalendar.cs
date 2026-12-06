using System;
using System.Collections.Generic;
using CSManager.Core.Events;

namespace CSManager.Core.Time
{
    public sealed class DayAdvancedEvent : IDomainEvent
    {
        public GameDate PreviousDate { get; }
        public GameDate CurrentDate { get; }
        public IReadOnlyList<CalendarEvent> EventsForDay { get; }

        public DayAdvancedEvent(GameDate previousDate, GameDate currentDate, IReadOnlyList<CalendarEvent> eventsForDay)
        {
            PreviousDate = previousDate;
            CurrentDate = currentDate;
            EventsForDay = eventsForDay;
        }
    }

    public enum FastForwardStopReason
    {
        ReachedTargetDate = 0,
        InterruptedByEvent = 1,
        InterruptedByCallback = 2
    }

    public sealed class FastForwardResult
    {
        public GameDate StartDate { get; }
        public GameDate EndDate { get; }
        public int DaysSimulated { get; }
        public FastForwardStopReason StopReason { get; }
        public IReadOnlyList<CalendarEvent> InterruptingEvents { get; }

        public FastForwardResult(
            GameDate startDate,
            GameDate endDate,
            int daysSimulated,
            FastForwardStopReason stopReason,
            IReadOnlyList<CalendarEvent> interruptingEvents)
        {
            StartDate = startDate;
            EndDate = endDate;
            DaysSimulated = daysSimulated;
            StopReason = stopReason;
            InterruptingEvents = interruptingEvents;
        }
    }

    /// <summary>
    /// Day-by-day simulation calendar supporting scheduled events and fast-forward to future dates.
    /// </summary>
    public sealed class GameCalendar
    {
        private readonly Dictionary<GameDate, List<CalendarEvent>> _scheduledEvents = new Dictionary<GameDate, List<CalendarEvent>>();
        private readonly IDomainEventBus _eventBus;

        public GameDate CurrentDate { get; private set; }

        public GameCalendar(GameDate startDate, IDomainEventBus eventBus = null)
        {
            CurrentDate = startDate;
            _eventBus = eventBus;
        }

        public void ScheduleEvent(CalendarEvent calendarEvent)
        {
            if (calendarEvent == null)
            {
                throw new ArgumentNullException(nameof(calendarEvent));
            }

            if (calendarEvent.Date < CurrentDate)
            {
                throw new InvalidOperationException(
                    $"Cannot schedule event '{calendarEvent.Id}' in the past ({calendarEvent.Date} < {CurrentDate}).");
            }

            if (!_scheduledEvents.TryGetValue(calendarEvent.Date, out List<CalendarEvent> list))
            {
                list = new List<CalendarEvent>();
                _scheduledEvents[calendarEvent.Date] = list;
            }

            list.Add(calendarEvent);
        }

        public bool RemoveEvent(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                return false;
            }

            foreach (KeyValuePair<GameDate, List<CalendarEvent>> pair in _scheduledEvents)
            {
                int index = pair.Value.FindIndex(e => string.Equals(e.Id, eventId, StringComparison.Ordinal));
                if (index >= 0)
                {
                    pair.Value.RemoveAt(index);
                    if (pair.Value.Count == 0)
                    {
                        _scheduledEvents.Remove(pair.Key);
                    }
                    return true;
                }
            }

            return false;
        }

        public IReadOnlyList<CalendarEvent> GetEventsOn(GameDate date)
        {
            if (_scheduledEvents.TryGetValue(date, out List<CalendarEvent> list))
            {
                return list.AsReadOnly();
            }

            return Array.Empty<CalendarEvent>();
        }

        public IReadOnlyList<CalendarEvent> GetUpcomingEvents(int maxDaysAhead)
        {
            if (maxDaysAhead < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDaysAhead));
            }

            var result = new List<CalendarEvent>();
            GameDate limit = CurrentDate.AddDays(maxDaysAhead);
            foreach (KeyValuePair<GameDate, List<CalendarEvent>> pair in _scheduledEvents)
            {
                if (pair.Key >= CurrentDate && pair.Key <= limit)
                {
                    result.AddRange(pair.Value);
                }
            }

            result.Sort((a, b) => a.Date.CompareTo(b.Date));
            return result;
        }

        /// <summary>
        /// Advances the calendar by 1 day, runs daily simulation callback, and consumes events for that day.
        /// </summary>
        public IReadOnlyList<CalendarEvent> AdvanceOneDay(Action<GameDate, IReadOnlyList<CalendarEvent>> onDayTick = null)
        {
            GameDate previous = CurrentDate;
            CurrentDate = CurrentDate.AddDays(1);

            IReadOnlyList<CalendarEvent> dayEvents = PopEventsForDate(CurrentDate);
            onDayTick?.Invoke(CurrentDate, dayEvents);
            _eventBus?.Publish(new DayAdvancedEvent(previous, CurrentDate, dayEvents));
            return dayEvents;
        }

        /// <summary>
        /// Fast-forwards day-by-day until targetDate, stopping early if an interrupting event occurs
        /// or external predicate returns true.
        /// </summary>
        public FastForwardResult FastForwardTo(
            GameDate targetDate,
            Action<GameDate, IReadOnlyList<CalendarEvent>> onDayTick = null,
            Func<GameDate, IReadOnlyList<CalendarEvent>, bool> shouldStopAfterDay = null,
            bool respectInterruptingEvents = true)
        {
            if (targetDate <= CurrentDate)
            {
                throw new ArgumentException("Target date must be in the future.", nameof(targetDate));
            }

            GameDate start = CurrentDate;
            int daysSimulated = 0;

            while (CurrentDate < targetDate)
            {
                IReadOnlyList<CalendarEvent> dayEvents = AdvanceOneDay(onDayTick);
                daysSimulated++;

                if (respectInterruptingEvents)
                {
                    var interrupts = new List<CalendarEvent>();
                    for (int i = 0; i < dayEvents.Count; i++)
                    {
                        if (dayEvents[i].InterruptsFastForward)
                        {
                            interrupts.Add(dayEvents[i]);
                        }
                    }

                    if (interrupts.Count > 0)
                    {
                        return new FastForwardResult(
                            start,
                            CurrentDate,
                            daysSimulated,
                            FastForwardStopReason.InterruptedByEvent,
                            interrupts);
                    }
                }

                if (shouldStopAfterDay != null && shouldStopAfterDay(CurrentDate, dayEvents))
                {
                    return new FastForwardResult(
                        start,
                        CurrentDate,
                        daysSimulated,
                        FastForwardStopReason.InterruptedByCallback,
                        dayEvents);
                }
            }

            return new FastForwardResult(
                start,
                CurrentDate,
                daysSimulated,
                FastForwardStopReason.ReachedTargetDate,
                Array.Empty<CalendarEvent>());
        }

        private IReadOnlyList<CalendarEvent> PopEventsForDate(GameDate date)
        {
            if (!_scheduledEvents.TryGetValue(date, out List<CalendarEvent> list))
            {
                return Array.Empty<CalendarEvent>();
            }

            _scheduledEvents.Remove(date);
            return list;
        }
    }
}
