using System;
using System.Collections.Generic;
using CSManager.Core.Events;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Simulation.AI;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Finance;
using CSManager.Simulation.MatchEngine;
using CSManager.Simulation.Players;
using CSManager.Simulation.Training;
using CSManager.Simulation.Transfers;

namespace CSManager.Simulation
{
    /// <summary>
    /// Active campaign runtime orchestrator.
    /// Coordinates calendar progression, historical milestones, news generation, and state snapshots.
    /// </summary>
    public sealed class CampaignSession
    {
        private readonly WorldState _state;
        private readonly SeededRandom _rng;
        private readonly DomainEventBus _eventBus;
        private readonly GameCalendar _calendar;
        private readonly TimelineService _timeline;

        public WorldState State => _state;
        public IRandom Rng => _rng;
        public IDomainEventBus EventBus => _eventBus;
        public GameCalendar Calendar => _calendar;
        public EraRuleset CurrentRuleset => _timeline.CurrentRuleset;
        public GameDate CurrentDate => _calendar.CurrentDate;

        private CampaignSession(WorldState state, bool restoreTriggeredMilestones)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _eventBus = new DomainEventBus();
            _rng = SeededRandom.FromState(state.RngState != 0 ? state.RngState : (state.Seed != 0 ? state.Seed : 1UL));

            GameDate currentDate = GameDate.Parse(state.CurrentDateIso);
            _calendar = new GameCalendar(currentDate, _eventBus);

            if (state.ScheduledEvents != null)
            {
                for (int i = 0; i < state.ScheduledEvents.Count; i++)
                {
                    ScheduledEventRecord rec = state.ScheduledEvents[i];
                    GameDate evtDate = GameDate.Parse(rec.DateIso);
                    if (evtDate >= currentDate)
                    {
                        _calendar.ScheduleEvent(new CalendarEvent(
                            rec.Id,
                            evtDate,
                            rec.Category,
                            rec.Title,
                            rec.InterruptsFastForward,
                            rec.ReferenceId));
                    }
                }
            }

            EraRuleset baseRuleset = state.ActiveRuleset != null
                ? state.ActiveRuleset
                : HistoricalTimelineCatalog.CreateBase2012Ruleset();

            _timeline = new TimelineService(
                baseRuleset,
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                currentDate,
                _eventBus,
                restoreTriggeredMilestones ? state.TriggeredMilestoneIds : null);
        }

        public static CampaignSession CreateNew(CampaignCreateConfig config)
        {
            WorldState initialState = CampaignFactory.CreateNewCampaign(config);
            return new CampaignSession(initialState, restoreTriggeredMilestones: true);
        }

        public static CampaignSession LoadFromState(WorldState savedState)
        {
            return new CampaignSession(savedState, restoreTriggeredMilestones: true);
        }

        public Organization GetPlayerOrganization()
        {
            for (int i = 0; i < _state.Organizations.Count; i++)
            {
                if (string.Equals(_state.Organizations[i].Id, _state.PlayerOrgId, StringComparison.Ordinal))
                {
                    return _state.Organizations[i];
                }
            }

            return null;
        }

        public Team GetPlayerMainTeam()
        {
            Organization org = GetPlayerOrganization();
            if (org == null || org.TeamIds.Count == 0) return null;
            return _state.Teams.Find(t => string.Equals(t.Id, org.TeamIds[0], StringComparison.Ordinal));
        }

        /// <summary>
        /// Simulates a full round-by-round match series between teamA and teamB,
        /// updates rankings, logs match summary, and emits a world news entry.
        /// </summary>
        public MatchSimulationResult PlayMatchSeries(Team teamA, Team teamB, SeriesFormat format)
        {
            if (teamA == null) throw new ArgumentNullException(nameof(teamA));
            if (teamB == null) throw new ArgumentNullException(nameof(teamB));

            MatchSimulationResult result = MatchSimulator.SimulateSeries(_state, teamA, teamB, format, CurrentDate, _rng);
            MatchSummaryRecord summary = LiveCommentaryGenerator.CreateSummaryRecord(result);
            _state.RecentMatches.Insert(0, summary);
            if (_state.RecentMatches.Count > 100)
            {
                _state.RecentMatches.RemoveRange(100, _state.RecentMatches.Count - 100);
            }

            // Update HLTV & VRS rankings via dedicated formula service
            bool aWon = string.Equals(result.WinnerTeamId, teamA.Id, StringComparison.Ordinal);
            Team winner = aWon ? teamA : teamB;
            Team loser = aWon ? teamB : teamA;
            RankingService.RecordMatch(_state, CurrentDate, winner, loser, isLan: false, TournamentTier.OnlineLeague, prizePool: 0, recalculateNow: true);

            _state.NewsFeed.Insert(0, new NewsItem
            {
                Id = "news_mch_" + result.MatchId,
                DateIso = CurrentDate.ToIsoString(),
                Category = NewsCategory.Tournament,
                Headline = $"{winner.Tag} defeats {loser.Tag} ({result.TeamAMapsWon}:{result.TeamBMapsWon})",
                Body = $"{summary.MapScoresSummary}  |  MVP: {summary.MvpPlayerNickname} ({summary.MvpRating:F2})",
                RelatedOrgId = winner.OrganizationId
            });

            SyncRuntimeToState();
            return result;
        }

        public MatchSimulationResult PlayTournamentFixture(TournamentFixture fixture)
        {
            MatchSimulationResult result = TournamentCoordinator.PlayPlayerFixtureNow(_state, fixture, CurrentDate, _calendar, _rng);
            SyncRuntimeToState();
            return result;
        }

        public IReadOnlyList<CalendarEvent> AdvanceOneDay()
        {
            return _calendar.AdvanceOneDay(OnDaySimulated);
        }

        public FastForwardResult FastForwardDays(int days, bool respectInterruptingEvents = true)
        {
            if (days <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(days));
            }

            return FastForwardTo(CurrentDate.AddDays(days), respectInterruptingEvents);
        }

        public FastForwardResult FastForwardTo(GameDate targetDate, bool respectInterruptingEvents = true)
        {
            bool milestoneFiredThisDay = false;

            FastForwardResult result = _calendar.FastForwardTo(
                targetDate,
                (date, events) =>
                {
                    milestoneFiredThisDay = OnDaySimulatedInternal(
                        date,
                        events,
                        allowAutoResolvePlayerFixtures: !respectInterruptingEvents);
                },
                (date, events) =>
                    respectInterruptingEvents &&
                    (milestoneFiredThisDay || TournamentCoordinator.HasDuePlayerFixture(_state, date)),
                respectInterruptingEvents);

            SyncRuntimeToState();
            return result;
        }

        public FastForwardResult FastForwardToNextEvent(int maxSearchDays = 90)
        {
            GameDate? target = null;

            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(_state);
            if (nextFix != null && GameDate.TryParse(nextFix.ScheduledDateIso, out GameDate fixDate) && fixDate > CurrentDate)
            {
                target = fixDate;
            }

            GameDate? regStart = TournamentCoordinator.FindNextRegisteredStartDate(_state);
            if (regStart.HasValue && regStart.Value > CurrentDate && (!target.HasValue || regStart.Value < target.Value))
            {
                target = regStart.Value;
            }

            IReadOnlyList<CalendarEvent> upcoming = _calendar.GetUpcomingEvents(maxSearchDays);
            for (int i = 0; i < upcoming.Count; i++)
            {
                if (upcoming[i].InterruptsFastForward && upcoming[i].Date > CurrentDate)
                {
                    if (!target.HasValue || upcoming[i].Date < target.Value)
                    {
                        target = upcoming[i].Date;
                    }
                    break;
                }
            }

            if (target.HasValue)
            {
                return FastForwardTo(target.Value, respectInterruptingEvents: true);
            }

            return FastForwardDays(7, respectInterruptingEvents: true);
        }

        /// <summary>
        /// Synchronizes mutable runtime subsystems back into WorldState before saving.
        /// </summary>
        public WorldState ExportWorldState()
        {
            SyncRuntimeToState();
            return _state;
        }

        private void OnDaySimulated(GameDate date, IReadOnlyList<CalendarEvent> dayEvents)
        {
            OnDaySimulatedInternal(date, dayEvents, allowAutoResolvePlayerFixtures: false);
            SyncRuntimeToState();
        }

        private bool OnDaySimulatedInternal(
            GameDate date,
            IReadOnlyList<CalendarEvent> dayEvents,
            bool allowAutoResolvePlayerFixtures)
        {
            IReadOnlyList<TimelineMilestone> firedMilestones = _timeline.EvaluateDate(date);
            if (firedMilestones.Count > 0)
            {
                _state.ActiveRuleset = _timeline.CurrentRuleset.Clone();
                _state.TriggeredMilestoneIds = new List<string>(_timeline.TriggeredMilestoneIds);
            }

            for (int i = 0; i < firedMilestones.Count; i++)
            {
                TimelineMilestone milestone = firedMilestones[i];
                _state.NewsFeed.Insert(0, new NewsItem
                {
                    Id = "news_ms_" + milestone.Id,
                    DateIso = date.ToIsoString(),
                    Category = NewsCategory.EraMilestone,
                    Headline = milestone.Title,
                    Body = milestone.Description,
                    RelatedOrgId = string.Empty
                });
            }

            TrainingService.ProcessDailyTraining(_state, date, _rng);
            PlayerProgressionService.ProcessDay(_state, date, _rng);
            TransferService.ProcessDailyTransfersAndScouting(_state, date);
            AiWorldCoordinator.ProcessDay(_state, date, _rng);
            TournamentCoordinator.ProcessDay(_state, date, _calendar, _rng, allowAutoResolvePlayerFixtures);
            FinanceService.ProcessDay(_state, date, _rng);

            // Annual HLTV Top 20 award ceremony on January 1st
            if (date.Month == 1 && date.Day == 1 && date.Year > 2012)
            {
                TournamentCoordinator.AwardAnnualHltvTop20(_state, date.Year - 1, date);
            }

            // Weekly Monday HLTV/VRS ranking recalculation (and immediate recalculation on milestone shifts)
            if (date.DayOfWeek == DayOfWeek.Monday || firedMilestones.Count > 0)
            {
                RankingService.RecalculateAll(_state, date);
            }

            if (date.Day == 1)
            {
                TrimHistoryCollections();
            }

            // Record major scheduled events in the news feed when they arrive
            for (int i = 0; i < dayEvents.Count; i++)
            {
                CalendarEvent evt = dayEvents[i];
                if (evt.Category == CalendarEventCategory.General ||
                    evt.Category == CalendarEventCategory.TournamentStart)
                {
                    _state.NewsFeed.Insert(0, new NewsItem
                    {
                        Id = "news_evt_" + evt.Id,
                        DateIso = date.ToIsoString(),
                        Category = NewsCategory.Organization,
                        Headline = evt.Title,
                        Body = $"Scheduled event triggered on {date.ToIsoString()}.",
                        RelatedOrgId = evt.ReferenceId
                    });
                }
            }

            return firedMilestones.Count > 0;
        }

        private void TrimHistoryCollections()
        {
            if (_state.NewsFeed.Count > 150)
            {
                _state.NewsFeed.RemoveRange(150, _state.NewsFeed.Count - 150);
            }
            if (_state.CompletedTournaments.Count > 200)
            {
                _state.CompletedTournaments.RemoveRange(200, _state.CompletedTournaments.Count - 200);
            }
            for (int i = 0; i < _state.Organizations.Count; i++)
            {
                var mem = _state.Organizations[i].AiProfile?.Memory;
                if (mem != null && mem.Count > 20)
                {
                    mem.RemoveRange(0, mem.Count - 20);
                }
            }
        }

        private void SyncRuntimeToState()
        {
            _state.CurrentDateIso = _calendar.CurrentDate.ToIsoString();
            _state.RngState = _rng.State;
            _state.ActiveRuleset = _timeline.CurrentRuleset.Clone();
            _state.TriggeredMilestoneIds = new List<string>(_timeline.TriggeredMilestoneIds);

            // Persist all remaining future events from calendar
            IReadOnlyList<CalendarEvent> remaining = _calendar.GetUpcomingEvents(3650);
            _state.ScheduledEvents.Clear();
            for (int i = 0; i < remaining.Count; i++)
            {
                CalendarEvent e = remaining[i];
                _state.ScheduledEvents.Add(new ScheduledEventRecord
                {
                    Id = e.Id,
                    DateIso = e.Date.ToIsoString(),
                    Category = e.Category,
                    Title = e.Title,
                    ReferenceId = e.ReferenceId,
                    InterruptsFastForward = e.InterruptsFastForward
                });
            }
        }
    }
}
