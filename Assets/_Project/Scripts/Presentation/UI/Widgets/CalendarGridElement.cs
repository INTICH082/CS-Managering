using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Time;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// Interactive 7-column monthly calendar grid displaying scheduled events and day selection.
    /// </summary>
    public sealed class CalendarGridElement : VisualElement
    {
        private readonly Label _monthTitle;
        private readonly VisualElement _weekdaysRow;
        private readonly VisualElement _weeksContainer;

        private int _viewYear;
        private int _viewMonth;
        private GameDate _today;
        private GameDate _selectedDate;
        private readonly List<CalendarEvent> _events = new List<CalendarEvent>();

        public event Action<GameDate> DaySelected;

        public CalendarGridElement()
        {
            style.flexDirection = FlexDirection.Column;
            style.flexGrow = 1;

            var header = new VisualElement();
            header.AddToClassList("csm-row");
            header.AddToClassList("csm-space-between");
            header.style.marginBottom = 8;

            var btnPrev = new Button(() => ShiftMonth(-1)) { text = "◀" };
            btnPrev.AddToClassList("csm-button");
            btnPrev.AddToClassList("csm-button--sm");

            _monthTitle = new Label();
            _monthTitle.AddToClassList("csm-title-md");
            _monthTitle.style.marginBottom = 0;
            UiFonts.ApplyDisplay(_monthTitle, bold: true);

            var btnNext = new Button(() => ShiftMonth(1)) { text = "▶" };
            btnNext.AddToClassList("csm-button");
            btnNext.AddToClassList("csm-button--sm");
            btnNext.style.marginRight = 0;

            header.Add(btnPrev);
            header.Add(_monthTitle);
            header.Add(btnNext);
            Add(header);

            _weekdaysRow = new VisualElement();
            _weekdaysRow.AddToClassList("csm-cal-weekday-row");
            Add(_weekdaysRow);

            _weeksContainer = new VisualElement();
            _weeksContainer.style.flexGrow = 1;
            Add(_weeksContainer);
        }

        public void SetData(GameDate today, GameDate selectedDate, IReadOnlyList<CalendarEvent> events)
        {
            _today = today;
            if (_viewYear == 0)
            {
                _viewYear = today.Year;
                _viewMonth = today.Month;
            }
            _selectedDate = selectedDate;

            _events.Clear();
            if (events != null)
            {
                _events.AddRange(events);
            }

            RebuildGrid();
        }

        public void FocusDate(GameDate date)
        {
            _viewYear = date.Year;
            _viewMonth = date.Month;
            _selectedDate = date;
            RebuildGrid();
        }

        private void ShiftMonth(int delta)
        {
            _viewMonth += delta;
            if (_viewMonth < 1)
            {
                _viewMonth = 12;
                _viewYear--;
            }
            else if (_viewMonth > 12)
            {
                _viewMonth = 1;
                _viewYear++;
            }
            RebuildGrid();
        }

        private void RebuildGrid()
        {
            _weekdaysRow.Clear();
            string[] dayNames = Loc.CurrentLanguage == GameLanguage.Ru
                ? new[] { "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ", "ВС" }
                : new[] { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" };

            for (int i = 0; i < 7; i++)
            {
                var wd = new Label(dayNames[i]);
                wd.AddToClassList("csm-cal-weekday");
                UiFonts.ApplyMono(wd, bold: true);
                _weekdaysRow.Add(wd);
            }

            string[] monthNamesRu =
            {
                "", "ЯНВАРЬ", "ФЕВРАЛЬ", "МАРТ", "АПРЕЛЬ", "МАЙ", "ИЮНЬ",
                "ИЮЛЬ", "АВГУСТ", "СЕНТЯБРЬ", "ОКТЯБРЬ", "НОЯБРЬ", "ДЕКАБРЬ"
            };
            string[] monthNamesEn =
            {
                "", "JANUARY", "FEBRUARY", "MARCH", "APRIL", "MAY", "JUNE",
                "JULY", "AUGUST", "SEPTEMBER", "OCTOBER", "NOVEMBER", "DECEMBER"
            };
            string monthLabel = Loc.CurrentLanguage == GameLanguage.Ru ? monthNamesRu[_viewMonth] : monthNamesEn[_viewMonth];
            _monthTitle.text = $"{monthLabel} {_viewYear}";

            _weeksContainer.Clear();
            var firstOfMonth = new GameDate(_viewYear, _viewMonth, 1);
            int mondayIndex = ((int)firstOfMonth.DayOfWeek + 6) % 7; // Mon=0..Sun=6
            GameDate cursor = firstOfMonth.AddDays(-mondayIndex);

            for (int week = 0; week < 6; week++)
            {
                var row = new VisualElement();
                row.AddToClassList("csm-cal-week-row");

                for (int d = 0; d < 7; d++)
                {
                    GameDate cellDate = cursor;
                    bool isOtherMonth = cellDate.Month != _viewMonth;
                    bool isToday = cellDate == _today;
                    bool isSelected = cellDate == _selectedDate;

                    var cell = new Button(() =>
                    {
                        _selectedDate = cellDate;
                        RebuildGrid();
                        DaySelected?.Invoke(cellDate);
                    });
                    cell.AddToClassList("csm-cal-cell");
                    if (isOtherMonth) cell.AddToClassList("csm-cal-cell--other-month");
                    if (isToday) cell.AddToClassList("csm-cal-cell--today");
                    else if (isSelected) cell.AddToClassList("csm-cal-cell--selected");

                    var dayNum = new Label(cellDate.Day.ToString());
                    dayNum.style.fontSize = 11;
                    dayNum.style.color = new StyleColor(isToday
                        ? new Color(0.98f, 0.75f, 0.15f)
                        : new Color(0.84f, 0.89f, 0.94f));
                    UiFonts.ApplyMono(dayNum, bold: isToday);
                    cell.Add(dayNum);

                    int shown = 0;
                    for (int e = 0; e < _events.Count && shown < 2; e++)
                    {
                        if (_events[e].Date != cellDate) continue;
                        shown++;
                        CalendarEvent ev = _events[e];
                        var dot = new Label(ev.Title);
                        dot.AddToClassList("csm-cal-event-dot");
                        dot.style.backgroundColor = new StyleColor(GetCategoryColor(ev.Category));
                        cell.Add(dot);
                    }

                    row.Add(cell);
                    cursor = cursor.AddDays(1);
                }

                _weeksContainer.Add(row);
            }
        }

        private static Color GetCategoryColor(CalendarEventCategory cat)
        {
            switch (cat)
            {
                case CalendarEventCategory.Match: return new Color(0.92f, 0.35f, 0.14f);
                case CalendarEventCategory.TournamentStart:
                case CalendarEventCategory.TournamentInvite: return new Color(0.85f, 0.55f, 0.05f);
                case CalendarEventCategory.EraMilestone: return new Color(0.55f, 0.36f, 0.90f);
                case CalendarEventCategory.FinanceWarning: return new Color(0.82f, 0.22f, 0.22f);
                default: return new Color(0.18f, 0.48f, 0.78f);
            }
        }
    }
}
