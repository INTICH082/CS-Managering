using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Time;
using CSManager.Domain.Competitions;
using CSManager.Domain.Finance;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Timeline;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Players;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for Headquarters screens: Dashboard, Calendar, Organization Profile, News Feed, and Save/Load.
    /// </summary>
    public sealed class DashboardAndInfoPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onStateMutated;
        private readonly Action<string> _switchView;
        private readonly Action<string> _inspectPlayer;
        private readonly Action _onFastForwardEvent;
        private readonly Action<TournamentFixture> _onRequestPlayFixture;

        // Dashboard
        private Label _dashHeaderTitle;
        private Label _dashEraBadge;
        private VisualElement _dashKpiRow;
        private VisualElement _dashAlertStrip;
        private VisualElement _dashChecklistHost;
        private Label _dashStartersTitle;
        private VisualElement _dashStartersHost;
        private Label _dashUpcomingTitle;
        private ScrollView _dashUpcomingScroll;
        private Label _dashMapPoolTitle;
        private VisualElement _dashMapChipsHost;
        private Label _dashNewsTitle;
        private ScrollView _dashNewsScroll;

        // Calendar
        private Label _calHeaderTitle;
        private TextField _inputTargetDate;
        private Button _btnJumpToDate;
        private CalendarGridElement _calendarGrid;
        private Label _calDayDetailsTitle;
        private ScrollView _calendarDayScroll;
        private Label _calUpcomingTitle;
        private ScrollView _calendarEventsScroll;
        private Label _calMilestonesTitle;
        private ScrollView _calendarMilestonesScroll;
        private GameDate _selectedCalendarDate;

        // Organization
        private Label _orgHeaderTitle;
        private VisualElement _orgHeroCard;
        private VisualElement _orgKpiRow;
        private Label _orgInfraTitle;
        private ScrollView _orgInfraScroll;
        private Label _orgSponsorsTitle;
        private ScrollView _orgSponsorsScroll;
        private Label _orgTrophiesTitle;
        private ScrollView _orgTrophiesScroll;

        // News
        private Label _newsHeaderTitle;
        private Button _btnNewsAll;
        private Button _btnNewsTransfers;
        private Button _btnNewsTournaments;
        private Button _btnNewsWorld;
        private ScrollView _fullNewsScroll;
        private NewsCategory? _newsFilter;

        // Save / Load
        private Label _saveHeaderTitle;
        private TextField _inputSaveSlotName;
        private Button _btnSaveCustomSlot;
        private ScrollView _campaignSavesScroll;

        public DashboardAndInfoPresenter(
            CampaignServiceHost host,
            UiOverlayService overlay,
            Action onStateMutated,
            Action<string> switchView,
            Action<string> inspectPlayer,
            Action onFastForwardEvent = null,
            Action<TournamentFixture> onRequestPlayFixture = null)
        {
            _host = host;
            _overlay = overlay;
            _onStateMutated = onStateMutated;
            _switchView = switchView;
            _inspectPlayer = inspectPlayer;
            _onFastForwardEvent = onFastForwardEvent;
            _onRequestPlayFixture = onRequestPlayFixture;
        }

        public void Bind(VisualElement root)
        {
            // Dashboard
            _dashHeaderTitle = root.Q<Label>("DashHeaderTitle");
            _dashEraBadge = root.Q<Label>("DashEraBadge");
            _dashKpiRow = root.Q<VisualElement>("DashKpiRow");
            _dashAlertStrip = root.Q<VisualElement>("DashAlertStrip");
            _dashChecklistHost = root.Q<VisualElement>("DashChecklistHost");
            _dashStartersTitle = root.Q<Label>("DashStartersTitle");
            _dashStartersHost = root.Q<VisualElement>("DashStartersHost");
            _dashUpcomingTitle = root.Q<Label>("DashUpcomingTitle");
            _dashUpcomingScroll = root.Q<ScrollView>("DashUpcomingScroll");
            _dashMapPoolTitle = root.Q<Label>("DashMapPoolTitle");
            _dashMapChipsHost = root.Q<VisualElement>("DashMapChipsHost");
            _dashNewsTitle = root.Q<Label>("DashNewsTitle");
            _dashNewsScroll = root.Q<ScrollView>("DashNewsScroll");
            UiFonts.ApplyDisplay(_dashHeaderTitle, bold: true);

            // Calendar
            _calHeaderTitle = root.Q<Label>("CalHeaderTitle");
            _inputTargetDate = root.Q<TextField>("InputTargetDate");
            _btnJumpToDate = root.Q<Button>("BtnJumpToDate");
            _calDayDetailsTitle = root.Q<Label>("CalDayDetailsTitle");
            _calendarDayScroll = root.Q<ScrollView>("CalendarDayScroll");
            _calUpcomingTitle = root.Q<Label>("CalUpcomingTitle");
            _calendarEventsScroll = root.Q<ScrollView>("CalendarEventsScroll");
            _calMilestonesTitle = root.Q<Label>("CalMilestonesTitle");
            _calendarMilestonesScroll = root.Q<ScrollView>("CalendarMilestonesScroll");
            UiFonts.ApplyDisplay(_calHeaderTitle, bold: true);

            VisualElement calHost = root.Q<VisualElement>("CalendarGridHost");
            if (calHost != null)
            {
                _calendarGrid = new CalendarGridElement();
                _calendarGrid.DaySelected += date =>
                {
                    _selectedCalendarDate = date;
                    RefreshSelectedDayEvents();
                };
                calHost.Add(_calendarGrid);
            }
            _btnJumpToDate.clicked += OnJumpToDateClicked;

            // Organization
            _orgHeaderTitle = root.Q<Label>("OrgHeaderTitle");
            _orgHeroCard = root.Q<VisualElement>("OrgHeroCard");
            _orgKpiRow = root.Q<VisualElement>("OrgKpiRow");
            _orgInfraTitle = root.Q<Label>("OrgInfraTitle");
            _orgInfraScroll = root.Q<ScrollView>("OrgInfraScroll");
            _orgSponsorsTitle = root.Q<Label>("OrgSponsorsTitle");
            _orgSponsorsScroll = root.Q<ScrollView>("OrgSponsorsScroll");
            _orgTrophiesTitle = root.Q<Label>("OrgTrophiesTitle");
            _orgTrophiesScroll = root.Q<ScrollView>("OrgTrophiesScroll");
            UiFonts.ApplyDisplay(_orgHeaderTitle, bold: true);

            // News
            _newsHeaderTitle = root.Q<Label>("NewsHeaderTitle");
            _btnNewsAll = root.Q<Button>("BtnNewsAll");
            _btnNewsTransfers = root.Q<Button>("BtnNewsTransfers");
            _btnNewsTournaments = root.Q<Button>("BtnNewsTournaments");
            _btnNewsWorld = root.Q<Button>("BtnNewsWorld");
            _fullNewsScroll = root.Q<ScrollView>("FullNewsScroll");
            UiFonts.ApplyDisplay(_newsHeaderTitle, bold: true);

            _btnNewsAll.clicked += () => SetNewsFilter(null);
            _btnNewsTransfers.clicked += () => SetNewsFilter(NewsCategory.Transfer);
            _btnNewsTournaments.clicked += () => SetNewsFilter(NewsCategory.Tournament);
            _btnNewsWorld.clicked += () => SetNewsFilter(NewsCategory.World);

            // Save / Load
            _saveHeaderTitle = root.Q<Label>("SaveLoadHeaderTitle");
            _inputSaveSlotName = root.Q<TextField>("InputSaveSlotName");
            _btnSaveCustomSlot = root.Q<Button>("BtnSaveCustomSlot");
            _campaignSavesScroll = root.Q<ScrollView>("CampaignSavesScroll");
            UiFonts.ApplyDisplay(_saveHeaderTitle, bold: true);
            _btnSaveCustomSlot.clicked += OnSaveCustomSlotClicked;

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_dashHeaderTitle == null) return;

            _dashHeaderTitle.text = Loc.Get("dash.title");
            _dashStartersTitle.text = Loc.Get("dash.starting_five");
            _dashUpcomingTitle.text = Loc.Get("dash.upcoming_events");
            _dashMapPoolTitle.text = Loc.Get("dash.map_pool");
            _dashNewsTitle.text = Loc.Get("dash.latest_news");

            _calHeaderTitle.text = Loc.Get("cal.title");
            _inputTargetDate.label = Loc.Get("cal.target_date");
            _btnJumpToDate.text = Loc.Get("cal.jump_btn");
            _calDayDetailsTitle.text = Loc.Get("cal.day_details");
            _calUpcomingTitle.text = Loc.Get("cal.upcoming");
            _calMilestonesTitle.text = Loc.Get("cal.milestones");

            _orgHeaderTitle.text = Loc.Get("org.title");
            _orgInfraTitle.text = Loc.Get("org.infra");
            _orgSponsorsTitle.text = Loc.Get("org.sponsors");
            _orgTrophiesTitle.text = Loc.Get("org.trophies");

            _newsHeaderTitle.text = Loc.Get("news.title");
            _btnNewsAll.text = Loc.Get("common.all");
            _btnNewsTransfers.text = Loc.Get("nav.transfers");
            _btnNewsTournaments.text = Loc.Get("nav.competitions");
            _btnNewsWorld.text = "CS2 World";

            _saveHeaderTitle.text = Loc.Get("save.title");
            _inputSaveSlotName.label = Loc.Get("save.slot_name");
            _btnSaveCustomSlot.text = Loc.Get("save.save_slot");
        }

        public void RefreshView(string viewKey)
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;

            switch (viewKey)
            {
                case "Dashboard": RefreshDashboard(session); break;
                case "Calendar": RefreshCalendar(session); break;
                case "Organization": RefreshOrganization(session); break;
                case "News": RefreshNews(session); break;
                case "SaveLoad": RefreshSaves(); break;
            }
        }

        public void RefreshAll()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;

            RefreshDashboard(session);
            RefreshCalendar(session);
            RefreshOrganization(session);
            RefreshNews(session);
            RefreshSaves();
        }

        public void RefreshSaves()
        {
            MainMenuPresenter.PopulateSaveScroll(_campaignSavesScroll, _host, _overlay, RefreshSaves);
        }

        private void RefreshDashboard(CampaignSession session)
        {
            Organization org = session.GetPlayerOrganization();
            Team myTeam = session.GetPlayerMainTeam();
            EraRuleset rules = session.CurrentRuleset;
            if (org == null) return;

            _dashEraBadge.text = $"{rules.EraName} · MR{rules.RoundsPerHalf}";

            // Compute Rank
            int worldRank = ComputeWorldRank(session, myTeam, rules);
            double rankPts = myTeam != null ? (rules.HasVrsRanking ? myTeam.VrsPoints : myTeam.HltvPoints) : 0;
            string rankKind = rules.HasVrsRanking ? "VRS" : "HLTV";

            MonthlyFinancialReport forecast = FinanceService.ForecastMonthlyReport(session.State, org, session.CurrentDate);
            string netSign = forecast.NetCashflow >= 0 ? "+" : "";
            TeamEvaluationSummary eval = myTeam != null ? TeamRosterService.EvaluateTeam(session.State, myTeam) : new TeamEvaluationSummary();

            _dashKpiRow.Clear();
            VisualElement kpiRank = UiWidgets.CreateKpiTile(
                Loc.Get("dash.kpi_rank"),
                worldRank > 0 ? $"#{worldRank}" : "—",
                $"{rankKind}: {rankPts:F0} pts",
                accentOverride: new Color(0.96f, 0.62f, 0.04f));
            _overlay.BindTooltip(kpiRank, rules.HasVrsRanking ? "tt.vrs" : "tt.hltv", titleKeyOrText: "dash.kpi_rank");
            _dashKpiRow.Add(kpiRank);

            VisualElement kpiBalance = UiWidgets.CreateKpiTile(
                Loc.Get("dash.kpi_balance"),
                $"${org.Balance:N0}",
                $"{netSign}${forecast.NetCashflow:N0}{Loc.Get("common.per_month")}",
                accentOverride: org.Balance < 0 ? new Color(0.94f, 0.27f, 0.27f) : new Color(0.13f, 0.77f, 0.37f));
            _overlay.BindTooltip(kpiBalance, "tt.budget", titleKeyOrText: "dash.kpi_balance");
            _dashKpiRow.Add(kpiBalance);

            VisualElement kpiTeam = UiWidgets.CreateKpiTile(
                Loc.Get("dash.kpi_team"),
                $"{eval.EffectiveRating:F1} OVR",
                Loc.Format("dash.synergy", myTeam != null ? myTeam.TeamSynergy : 0f),
                accentOverride: new Color(0.22f, 0.74f, 0.97f));
            _overlay.BindTooltip(kpiTeam, "tt.synergy", titleKeyOrText: "dash.kpi_team");
            _dashKpiRow.Add(kpiTeam);

            VisualElement kpiEra = UiWidgets.CreateKpiTile(
                Loc.Get("dash.kpi_era"),
                rules.IsCs2Engine ? $"CS2 · MR{rules.RoundsPerHalf}" : $"CS:GO · MR{rules.RoundsPerHalf}",
                $"Major: {(rules.HasMajorSystem ? Loc.Get("common.yes") : Loc.Get("common.no"))} · Teams: {session.State.Teams.Count}",
                isLast: true);
            _overlay.BindTooltip(kpiEra, "tt.ruleset", titleKeyOrText: "dash.kpi_era");
            _dashKpiRow.Add(kpiEra);

            // Alerts Strip
            _dashAlertStrip.Clear();
            int starterCount = myTeam != null ? myTeam.StarterSlots.Count : 0;
            int pendingInvites = session.State.PendingInvites.FindAll(i => !i.IsAccepted && !i.IsDeclined).Count;
            bool hasAlerts = false;

            if (org.Balance < 0)
            {
                hasAlerts = true;
                var pill = new Button(() => _switchView?.Invoke("Finance")) { text = Loc.Get("dash.alert_low_balance") };
                pill.AddToClassList("csm-alert-pill");
                _dashAlertStrip.Add(pill);
            }
            if (starterCount < 5)
            {
                hasAlerts = true;
                var pill = new Button(() => _switchView?.Invoke("Squad")) { text = Loc.Format("dash.alert_incomplete_roster", starterCount) };
                pill.AddToClassList("csm-alert-pill");
                _dashAlertStrip.Add(pill);
            }
            if (pendingInvites > 0)
            {
                hasAlerts = true;
                var pill = new Button(() => _switchView?.Invoke("Competitions")) { text = Loc.Format("dash.alert_invites", pendingInvites) };
                pill.AddToClassList("csm-alert-pill");
                pill.AddToClassList("csm-alert-pill--warn");
                _dashAlertStrip.Add(pill);
            }

            if (hasAlerts) _dashAlertStrip.RemoveFromClassList("csm-hidden");
            else _dashAlertStrip.AddToClassList("csm-hidden");

            // Manager Action Briefing
            RefreshManagerChecklist(session, org, myTeam, starterCount, pendingInvites);

            // Starting Five Strip
            _dashStartersHost.Clear();
            if (myTeam != null)
            {
                for (int i = 0; i < myTeam.StarterSlots.Count; i++)
                {
                    TeamRoleSlot slot = myTeam.StarterSlots[i];
                    Player p = session.State.Players.Find(x => x.Id == slot.PlayerId);
                    if (p == null) continue;

                    string capturedId = p.Id;
                    float roleOvr = PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, slot.AssignedRole);

                    var row = new Button(() => _inspectPlayer?.Invoke(capturedId));
                    row.AddToClassList("csm-card");
                    row.AddToClassList("csm-card--interactive");
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.Center;
                    row.style.justifyContent = Justify.SpaceBetween;
                    row.style.paddingTop = 6;
                    row.style.paddingBottom = 6;
                    row.style.marginBottom = 5;

                    var left = new VisualElement();
                    left.AddToClassList("csm-row");

                    var av = new PlayerAvatarElement(32f);
                    av.SetPlayer(p.Id, p.PortraitId, p.Nickname, p.Nationality, org.Colors);
                    av.style.marginRight = 8;

                    var nick = new Label(p.Nickname);
                    nick.AddToClassList("csm-label-bold");
                    nick.style.marginRight = 8;

                    left.Add(av);
                    left.Add(nick);
                    left.Add(UiWidgets.CreateRoleBadge(slot.AssignedRole));

                    var right = new VisualElement();
                    right.AddToClassList("csm-row");

                    var formLbl = new Label($"Form {p.CurrentForm:F0}");
                    formLbl.AddToClassList("csm-label-dim");
                    formLbl.style.marginRight = 8;
                    UiFonts.ApplyMono(formLbl);

                    var ovrBadge = new Label($"{roleOvr:F0}");
                    ovrBadge.AddToClassList("csm-badge");
                    ovrBadge.AddToClassList("csm-badge--accent");
                    ovrBadge.style.marginRight = 0;
                    UiFonts.ApplyMono(ovrBadge, bold: true);

                    right.Add(formLbl);
                    right.Add(ovrBadge);

                    row.Add(left);
                    row.Add(right);
                    _dashStartersHost.Add(row);
                }
            }

            // Map Pool Chips
            _dashMapChipsHost.Clear();
            for (int i = 0; i < rules.ActiveMapPool.Count; i++)
            {
                string mapId = rules.ActiveMapPool[i];
                var chip = new Label(mapId.Replace("de_", "").ToUpperInvariant());
                chip.AddToClassList("csm-badge");
                chip.AddToClassList("csm-badge--ct");
                chip.style.marginBottom = 4;
                UiFonts.ApplyMono(chip, bold: true);
                _dashMapChipsHost.Add(chip);
            }

            // Upcoming Events
            _dashUpcomingScroll.Clear();
            IReadOnlyList<CalendarEvent> upcoming = session.Calendar.GetUpcomingEvents(180);
            for (int i = 0; i < Math.Min(6, upcoming.Count); i++)
            {
                CalendarEvent e = upcoming[i];
                _dashUpcomingScroll.Add(BuildEventCard(e));
            }

            // Latest News
            _dashNewsScroll.Clear();
            List<NewsItem> news = session.State.NewsFeed;
            for (int i = 0; i < Math.Min(10, news.Count); i++)
            {
                _dashNewsScroll.Add(BuildNewsCard(news[i], compact: true));
            }
        }

        private void RefreshCalendar(CampaignSession session)
        {
            if (_selectedCalendarDate.Year == 0)
            {
                _selectedCalendarDate = session.CurrentDate;
            }

            IReadOnlyList<CalendarEvent> upcoming = session.Calendar.GetUpcomingEvents(365);
            _calendarGrid?.SetData(session.CurrentDate, _selectedCalendarDate, upcoming);
            RefreshSelectedDayEvents();

            _calendarEventsScroll.Clear();
            for (int i = 0; i < Math.Min(25, upcoming.Count); i++)
            {
                _calendarEventsScroll.Add(BuildEventCard(upcoming[i]));
            }

            _calendarMilestonesScroll.Clear();
            var timelinePreview = new TimelineService(
                session.CurrentRuleset,
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                session.CurrentDate,
                alreadyTriggeredIds: session.State.TriggeredMilestoneIds);

            IReadOnlyList<TimelineMilestone> milestones = timelinePreview.GetUpcomingMilestones(session.CurrentDate);
            for (int i = 0; i < milestones.Count; i++)
            {
                TimelineMilestone m = milestones[i];
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--accent-left");

                var hdr = new Label($"{m.TriggerDate}  ·  {m.Title}");
                hdr.AddToClassList("csm-label-bold");
                var body = new Label(m.Description);
                body.AddToClassList("csm-label-muted");
                body.AddToClassList("csm-text-wrap");
                body.style.marginTop = 2;

                card.Add(hdr);
                card.Add(body);
                _calendarMilestonesScroll.Add(card);
            }

            if (milestones.Count > 0)
            {
                _inputTargetDate.value = milestones[0].TriggerDate.ToIsoString();
            }
        }

        private void RefreshSelectedDayEvents()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _calendarDayScroll == null) return;

            _calDayDetailsTitle.text = $"{Loc.Get("cal.day_details")} ({_selectedCalendarDate})";
            _calendarDayScroll.Clear();

            IReadOnlyList<CalendarEvent> all = session.Calendar.GetUpcomingEvents(365);
            int count = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Date == _selectedCalendarDate)
                {
                    _calendarDayScroll.Add(BuildEventCard(all[i]));
                    count++;
                }
            }

            if (count == 0)
            {
                var empty = new Label(Loc.Get("cal.no_events_day"));
                empty.AddToClassList("csm-label-muted");
                _calendarDayScroll.Add(empty);
            }
        }

        private void RefreshOrganization(CampaignSession session)
        {
            Organization org = session.GetPlayerOrganization();
            if (org == null || _orgHeroCard == null) return;

            _orgHeroCard.Clear();
            if (ColorUtility.TryParseHtmlString(org.Colors.PrimaryHex, out Color clubColor))
            {
                _orgHeroCard.style.borderTopWidth = 3;
                _orgHeroCard.style.borderTopColor = new StyleColor(clubColor);
            }

            var left = new VisualElement();
            left.AddToClassList("csm-row");

            var badge = new ClubBadgeElement(60f);
            badge.SetClub(org.Id, org.LogoPresetId, org.Tag, org.Colors);
            badge.style.marginRight = 14;

            var info = new VisualElement();
            var nameLbl = new Label($"{org.Name} [{org.Tag}]");
            nameLbl.AddToClassList("csm-title-display");
            nameLbl.style.fontSize = 20;
            UiFonts.ApplyDisplay(nameLbl, bold: true);

            var subLbl = new Label(
                $"{Loc.Format("org.region", org.Region, org.CountryCode)}  ·  {Loc.Format("org.founded", org.FoundedDateIso)}  ·  {Loc.Get("common.prototype")}: {org.InspiredBy}");
            subLbl.AddToClassList("csm-label-muted");

            info.Add(nameLbl);
            info.Add(subLbl);
            left.Add(badge);
            left.Add(info);

            var rightBadge = new Label(Loc.Format("org.teams_count", org.TeamIds.Count));
            rightBadge.AddToClassList("csm-badge");
            rightBadge.AddToClassList("csm-badge--ct");
            rightBadge.style.marginRight = 0;

            _orgHeroCard.Add(left);
            _orgHeroCard.Add(rightBadge);

            // KPIs
            _orgKpiRow.Clear();
            _orgKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("top.budget"), $"${org.Balance:N0}", null, accentOverride: new Color(0.13f, 0.77f, 0.37f)));
            _orgKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("top.rep"), $"{org.Reputation} / 1000", null, accentOverride: new Color(0.96f, 0.62f, 0.04f)));
            _orgKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("top.fans"), $"{org.FanBase:N0}", null, accentOverride: new Color(0.22f, 0.74f, 0.97f)));
            _orgKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("org.trophies"), $"{org.Achievements?.Count ?? 0}", null, isLast: true));

            // Infrastructure
            _orgInfraScroll.Clear();
            OrganizationInfrastructure infra = org.Infrastructure ?? new OrganizationInfrastructure();
            AddInfraRow("Training Facility", infra.TrainingFacilityLevel);
            AddInfraRow("Media Studio", infra.MediaStudioLevel);
            AddInfraRow("Analytics Lab", infra.AnalyticsLabLevel);
            AddInfraRow("Youth Academy", infra.YouthAcademyLevel);

            // Sponsors
            _orgSponsorsScroll.Clear();
            if (org.Sponsors == null || org.Sponsors.Count == 0)
            {
                var empty = new Label(Loc.Get("org.no_sponsors"));
                empty.AddToClassList("csm-label-muted");
                _orgSponsorsScroll.Add(empty);
            }
            else
            {
                for (int i = 0; i < org.Sponsors.Count; i++)
                {
                    SponsorDeal d = org.Sponsors[i];
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.AddToClassList("csm-card--success-left");
                    card.Add(new Label($"{d.SponsorName} ({d.Industry})") { style = { unityFontStyleAndWeight = FontStyle.Bold } });
                    var meta = new Label($"${d.MonthlyBasePayment:N0}{Loc.Get("common.per_month")}  ·  KPI +${d.KpiBonusPayment:N0} (Top {d.TargetMaxRank})  ·  {d.ExpiryDateIso}");
                    meta.AddToClassList("csm-label-muted");
                    card.Add(meta);
                    _orgSponsorsScroll.Add(card);
                }
            }

            // Trophies
            _orgTrophiesScroll.Clear();
            if (org.Achievements == null || org.Achievements.Count == 0)
            {
                var empty = new Label(Loc.Get("org.no_trophies"));
                empty.AddToClassList("csm-label-muted");
                _orgTrophiesScroll.Add(empty);
            }
            else
            {
                for (int i = 0; i < org.Achievements.Count; i++)
                {
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.AddToClassList("csm-card--accent-left");
                    var lbl = new Label($"[TROPHY] {org.Achievements[i]}");
                    lbl.AddToClassList("csm-label-bold");
                    card.Add(lbl);
                    _orgTrophiesScroll.Add(card);
                }
            }
        }

        private void AddInfraRow(string name, int level)
        {
            var card = new VisualElement();
            card.AddToClassList("csm-card");
            card.style.flexDirection = FlexDirection.Row;
            card.style.justifyContent = Justify.SpaceBetween;
            card.style.alignItems = Align.Center;

            var lbl = new Label(name);
            lbl.AddToClassList("csm-label-bold");

            var right = new VisualElement();
            right.AddToClassList("csm-row");
            right.Add(UiWidgets.CreateLevelPips(level));
            var lvlLbl = new Label($"{level}/5");
            lvlLbl.AddToClassList("csm-label-muted");
            lvlLbl.style.marginLeft = 8;
            UiFonts.ApplyMono(lvlLbl, bold: true);
            right.Add(lvlLbl);

            card.Add(lbl);
            card.Add(right);
            _orgInfraScroll.Add(card);
        }

        private void SetNewsFilter(NewsCategory? category)
        {
            _newsFilter = category;
            SetSegActive(_btnNewsAll, category == null);
            SetSegActive(_btnNewsTransfers, category == NewsCategory.Transfer);
            SetSegActive(_btnNewsTournaments, category == NewsCategory.Tournament);
            SetSegActive(_btnNewsWorld, category == NewsCategory.World);

            if (_host.ActiveSession != null) RefreshNews(_host.ActiveSession);
        }

        private void RefreshNews(CampaignSession session)
        {
            if (_fullNewsScroll == null) return;
            _fullNewsScroll.Clear();

            List<NewsItem> news = session.State.NewsFeed;
            for (int i = 0; i < news.Count; i++)
            {
                NewsItem n = news[i];
                if (_newsFilter.HasValue && n.Category != _newsFilter.Value) continue;
                _fullNewsScroll.Add(BuildNewsCard(n, compact: false));
            }
        }

        private VisualElement BuildEventCard(CalendarEvent e)
        {
            var card = new VisualElement();
            card.AddToClassList("csm-card");
            card.AddToClassList(e.Category == CalendarEventCategory.Match || e.Category == CalendarEventCategory.TournamentStart
                ? "csm-card--accent-left"
                : (e.Category == CalendarEventCategory.FinanceWarning ? "csm-card--danger-left" : "csm-card--ct-left"));

            var top = new VisualElement();
            top.AddToClassList("csm-row");
            top.AddToClassList("csm-space-between");

            var dateLbl = new Label(e.Date.ToIsoString());
            dateLbl.AddToClassList("csm-label-dim");
            UiFonts.ApplyMono(dateLbl, bold: true);

            var catBadge = new Label(e.Category.ToString());
            catBadge.AddToClassList("csm-badge");
            if (e.InterruptsFastForward) catBadge.AddToClassList("csm-badge--accent");
            catBadge.style.marginRight = 0;

            top.Add(dateLbl);
            top.Add(catBadge);

            var title = new Label(e.Title);
            title.AddToClassList("csm-label-bold");
            title.AddToClassList("csm-text-wrap");
            title.style.marginTop = 3;

            card.Add(top);
            card.Add(title);
            return card;
        }

        private static VisualElement BuildNewsCard(NewsItem n, bool compact)
        {
            var card = new VisualElement();
            card.AddToClassList("csm-card");
            string leftCls = n.Category == NewsCategory.Transfer
                ? "csm-card--ct-left"
                : (n.Category == NewsCategory.Tournament ? "csm-card--accent-left" : "csm-card--success-left");
            card.AddToClassList(leftCls);

            var top = new VisualElement();
            top.AddToClassList("csm-row");
            top.AddToClassList("csm-space-between");

            var dateLbl = new Label(n.DateIso);
            dateLbl.AddToClassList("csm-label-dim");
            UiFonts.ApplyMono(dateLbl);

            var catBadge = new Label(n.Category.ToString().ToUpperInvariant());
            catBadge.AddToClassList("csm-badge");
            catBadge.style.marginRight = 0;

            top.Add(dateLbl);
            top.Add(catBadge);

            var head = new Label(n.Headline);
            head.AddToClassList("csm-label-bold");
            head.AddToClassList("csm-text-wrap");
            head.style.marginTop = 4;

            var body = new Label(n.Body);
            body.AddToClassList("csm-label-muted");
            body.AddToClassList("csm-text-wrap");
            body.style.marginTop = 2;
            if (compact) body.style.fontSize = 11;

            card.Add(top);
            card.Add(head);
            card.Add(body);
            return card;
        }

        private void RefreshManagerChecklist(
            CampaignSession session,
            Organization org,
            Team myTeam,
            int starterCount,
            int pendingInvites)
        {
            if (_dashChecklistHost == null) return;
            _dashChecklistHost.Clear();

            string todayIso = session.CurrentDate.ToIsoString();
            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(session.State);
            bool matchToday = nextFix != null && myTeam != null && string.Compare(nextFix.ScheduledDateIso, todayIso, StringComparison.Ordinal) <= 0;

            var row = new VisualElement();
            row.AddToClassList("csm-row");
            row.AddToClassList("csm-space-between");

            var left = new VisualElement();
            left.AddToClassList("csm-row");

            var tag = new Label(Loc.Get("dash.checklist_title"));
            tag.AddToClassList("csm-badge");
            tag.AddToClassList(matchToday ? "csm-badge--accent" : "csm-badge--ct");
            UiFonts.ApplyMono(tag, bold: true);

            string statusText;
            string btnText = Loc.Get("dash.go");
            Action action;

            if (matchToday)
            {
                Team opp = session.State.Teams.Find(t => t.Id == (nextFix.TeamAId == myTeam.Id ? nextFix.TeamBId : nextFix.TeamAId));
                statusText = Loc.Format("dash.act_match_today", opp?.Tag ?? "?");
                btnText = Loc.Get("dash.play_match");
                action = () => _onRequestPlayFixture?.Invoke(nextFix);
            }
            else if (pendingInvites > 0)
            {
                statusText = Loc.Format("dash.act_invites", pendingInvites);
                btnText = Loc.Get("dash.view_invites");
                action = () => _switchView?.Invoke("Competitions");
            }
            else if (starterCount < 5)
            {
                statusText = Loc.Format("dash.act_roster", starterCount);
                action = () => _switchView?.Invoke("Squad");
            }
            else if (org.Sponsors == null || org.Sponsors.Count == 0)
            {
                statusText = Loc.Get("dash.act_sponsor");
                action = () => _switchView?.Invoke("Finance");
            }
            else
            {
                statusText = Loc.Get("dash.act_advance");
                btnText = Loc.Get("top.ff_event");
                action = () => _onFastForwardEvent?.Invoke();
            }

            var msgLbl = new Label(statusText);
            msgLbl.AddToClassList("csm-label-bold");

            left.Add(tag);
            left.Add(msgLbl);

            var goBtn = new Button(action) { text = btnText };
            goBtn.AddToClassList("csm-button");
            goBtn.AddToClassList("csm-button--sm");
            goBtn.AddToClassList(matchToday ? "csm-button--primary" : "csm-button--ct");
            goBtn.style.marginRight = 0;

            row.Add(left);
            row.Add(goBtn);
            _dashChecklistHost.Add(row);
        }

        private void OnJumpToDateClicked()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;

            if (!GameDate.TryParse(_inputTargetDate.value, out GameDate targetDate))
            {
                _overlay.ShowToast("YYYY-MM-DD format required.", ToastKind.Danger);
                return;
            }

            if (targetDate <= session.CurrentDate)
            {
                _overlay.ShowToast($"Target date must be after {session.CurrentDate}.", ToastKind.Danger);
                return;
            }

            if (TournamentCoordinator.HasDuePlayerFixture(session.State, session.CurrentDate))
            {
                TournamentFixture due = TournamentCoordinator.FindNextPlayerFixture(session.State);
                if (due != null)
                {
                    _onRequestPlayFixture?.Invoke(due);
                    return;
                }
            }

            FastForwardResult result = session.FastForwardTo(targetDate);
            _overlay.ShowToast($"{result.EndDate} ({result.DaysSimulated}d)", ToastKind.Success);
            _host.AutoSave();
            _onStateMutated?.Invoke();

            if (TournamentCoordinator.HasDuePlayerFixture(session.State, session.CurrentDate))
            {
                TournamentFixture due = TournamentCoordinator.FindNextPlayerFixture(session.State);
                if (due != null) _onRequestPlayFixture?.Invoke(due);
            }
        }

        private void OnSaveCustomSlotClicked()
        {
            string slotName = string.IsNullOrWhiteSpace(_inputSaveSlotName.value)
                ? "manual_slot"
                : _inputSaveSlotName.value.Trim();
            _host.SaveToSlot(slotName, isAutoSave: false);
            RefreshSaves();
        }

        private static int ComputeWorldRank(CampaignSession session, Team myTeam, EraRuleset rules)
        {
            if (myTeam == null) return 0;
            var sorted = new List<Team>(session.State.Teams);
            sorted.Sort((a, b) =>
            {
                double pa = rules.HasVrsRanking ? a.VrsPoints : a.HltvPoints;
                double pb = rules.HasVrsRanking ? b.VrsPoints : b.HltvPoints;
                return pb.CompareTo(pa);
            });
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].Id == myTeam.Id) return i + 1;
            }
            return 0;
        }

        private static void SetSegActive(Button btn, bool active)
        {
            if (btn == null) return;
            if (active) btn.AddToClassList("csm-seg-btn--active");
            else btn.RemoveFromClassList("csm-seg-btn--active");
        }
    }
}
