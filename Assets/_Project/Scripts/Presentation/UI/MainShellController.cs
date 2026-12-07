using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Time;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Players;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Slim shell coordinator binding MainShell.uxml, TopBar, Sidebar Navigation, Overlays,
    /// Settings, Pause Menu, Match Day Briefing, Selective View Refresh, and Localization.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainShellController : MonoBehaviour
    {
        private const string LangPrefKey = "csm_ui_language";

        private static readonly string[] AllViewKeys =
        {
            "Dashboard", "Calendar", "Organization", "News",
            "Squad", "Transfers", "Training", "Tactics", "Staff",
            "Matches", "Competitions", "Analytics",
            "Finance", "Social", "SaveLoad"
        };

        [SerializeField] private CampaignServiceHost serviceHost;

        private UIDocument _document;
        private VisualElement _mainMenuScreen;
        private VisualElement _campaignScreen;
        private UiOverlayService _overlay;
        private SettingsModalPresenter _settingsPresenter;

        // TopBar & Sidebar
        private ClubBadgeElement _topClubBadge;
        private VisualElement _topClubInfoHost;
        private Label _topOrgName;
        private Label _topOrgMetrics;
        private Button _btnTopNextFocus;
        private Label _topRulesetBadge;
        private Label _topDateLabel;
        private Button _btnNextDay;
        private Button _btnFf7;
        private Button _btnFf30;
        private Button _btnFfEvent;
        private Button _btnLangToggle;
        private Button _btnQuickSave;
        private Button _btnOpenSettings;
        private Button _btnBackToMenu;

        private Label _navGroupHQ;
        private Label _navGroupTeam;
        private Label _navGroupEsports;
        private Label _navGroupBusiness;

        private readonly Dictionary<string, VisualElement> _views = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, (string LocKey, string BadgeText)> _navMeta = new Dictionary<string, (string, string)>();
        private readonly HashSet<string> _dirtyViews = new HashSet<string>(StringComparer.Ordinal);

        // Presenters
        private MainMenuPresenter _menuPresenter;
        private DashboardAndInfoPresenter _dashInfoPresenter;
        private SquadPresenter _squadPresenter;
        private MatchesPresenter _matchesPresenter;
        private ManagementViewsPresenter _managementPresenter;
        private CompetitionsViewPresenter _competitionsPresenter;
        private BusinessMediaPresenter _businessPresenter;
        private AnalyticsViewPresenter _analyticsPresenter;

        private string _activeViewKey = "Dashboard";

        public void Initialize(CampaignServiceHost host)
        {
            serviceHost = host;
            BindIfReady();
        }

        private void OnEnable()
        {
            BindIfReady();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= OnLanguageChanged;
            if (serviceHost != null)
            {
                serviceHost.SessionChanged -= OnSessionChanged;
                serviceHost.StatusMessageEmitted -= OnStatusMessage;
            }
        }

        private void Update()
        {
            GameSettingsService.RefreshAutoScaleIfScreenChanged();

            Keyboard kb = Keyboard.current;
            if (kb == null || _overlay == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (_overlay.IsModalOpen)
                {
                    _overlay.CloseModal();
                }
                else if (_campaignScreen != null && !_campaignScreen.ClassListContains("csm-hidden"))
                {
                    ShowPauseMenu();
                }
                return;
            }

            if (_campaignScreen != null && !_campaignScreen.ClassListContains("csm-hidden") && !_overlay.IsModalOpen)
            {
                if (kb.f5Key.wasPressedThisFrame)
                {
                    PerformQuickSave();
                    return;
                }

                if (kb.spaceKey.wasPressedThisFrame && !IsTypingInTextField())
                {
                    AdvanceDays(1);
                }
            }
        }

        private bool IsTypingInTextField()
        {
            if (_document == null || _document.rootVisualElement == null) return false;
            Focusable focused = _document.rootVisualElement.focusController?.focusedElement;
            if (focused is VisualElement ve)
            {
                return ve is TextField || ve.GetFirstAncestorOfType<TextField>() != null;
            }
            return false;
        }

        private void BindIfReady()
        {
            if (serviceHost == null)
            {
                serviceHost = FindAnyObjectByType<CampaignServiceHost>();
            }

            _document = GetComponent<UIDocument>();
            if (_document == null || _document.rootVisualElement == null || serviceHost == null)
            {
                return;
            }

            VisualElement root = _document.rootVisualElement;
            if (_mainMenuScreen != null)
            {
                return;
            }

            int savedLang = PlayerPrefs.GetInt(LangPrefKey, (int)GameLanguage.Ru);
            Loc.SetLanguage(savedLang == (int)GameLanguage.En ? GameLanguage.En : GameLanguage.Ru);
            UiFonts.ApplyRootDefaults(root);

            _overlay = new UiOverlayService(root);
            _settingsPresenter = new SettingsModalPresenter(_overlay, ToggleLanguage);

            QueryShellElements(root);
            BindPresenters(root);
            BindTooltips();
            ApplyShellLocalization();

            Loc.LanguageChanged += OnLanguageChanged;
            serviceHost.SessionChanged += OnSessionChanged;
            serviceHost.StatusMessageEmitted += OnStatusMessage;

            SwitchView("Dashboard");
            ShowMainMenu();
        }

        private void QueryShellElements(VisualElement root)
        {
            _mainMenuScreen = root.Q<VisualElement>("MainMenuScreen");
            _campaignScreen = root.Q<VisualElement>("CampaignScreen");

            VisualElement topBadgeHost = root.Q<VisualElement>("TopClubBadgeHost");
            if (topBadgeHost != null)
            {
                _topClubBadge = new ClubBadgeElement(38f);
                topBadgeHost.Add(_topClubBadge);
            }

            _topClubInfoHost = root.Q<VisualElement>("TopClubInfoHost");
            _topOrgName = root.Q<Label>("TopOrgName");
            _topOrgMetrics = root.Q<Label>("TopOrgMetrics");
            _btnTopNextFocus = root.Q<Button>("BtnTopNextFocus");
            _topRulesetBadge = root.Q<Label>("TopRulesetBadge");
            _topDateLabel = root.Q<Label>("TopDateLabel");
            _btnNextDay = root.Q<Button>("BtnNextDay");
            _btnFf7 = root.Q<Button>("BtnFastForward7");
            _btnFf30 = root.Q<Button>("BtnFastForward30");
            _btnFfEvent = root.Q<Button>("BtnFastForwardEvent");
            _btnLangToggle = root.Q<Button>("BtnLangToggle");
            _btnQuickSave = root.Q<Button>("BtnQuickSave");
            _btnOpenSettings = root.Q<Button>("BtnOpenSettings");
            _btnBackToMenu = root.Q<Button>("BtnBackToMenu");

            UiFonts.ApplyDisplay(_topOrgName, bold: true);
            UiFonts.ApplyMono(_topOrgMetrics);
            UiFonts.ApplyMono(_topDateLabel, bold: true);

            _btnNextDay.clicked += () => AdvanceDays(1);
            _btnFf7.clicked += () => FastForwardDays(7);
            _btnFf30.clicked += () => FastForwardDays(30);
            _btnFfEvent.clicked += FastForwardToNextEvent;
            _btnLangToggle.clicked += ToggleLanguage;
            _btnQuickSave.clicked += PerformQuickSave;
            if (_btnOpenSettings != null) _btnOpenSettings.clicked += () => _settingsPresenter.Open();
            _btnBackToMenu.clicked += ShowPauseMenu;
            _btnTopNextFocus.clicked += OnTopNextFocusClicked;

            _navGroupHQ = root.Q<Label>("NavGroupHQ");
            _navGroupTeam = root.Q<Label>("NavGroupTeam");
            _navGroupEsports = root.Q<Label>("NavGroupEsports");
            _navGroupBusiness = root.Q<Label>("NavGroupBusiness");

            _views["Dashboard"] = root.Q<VisualElement>("ViewDashboard");
            _views["Calendar"] = root.Q<VisualElement>("ViewCalendar");
            _views["Organization"] = root.Q<VisualElement>("ViewOrganization");
            _views["News"] = root.Q<VisualElement>("ViewNews");
            _views["Squad"] = root.Q<VisualElement>("ViewSquad");
            _views["Transfers"] = root.Q<VisualElement>("ViewTransfers");
            _views["Training"] = root.Q<VisualElement>("ViewTraining");
            _views["Tactics"] = root.Q<VisualElement>("ViewTactics");
            _views["Staff"] = root.Q<VisualElement>("ViewStaff");
            _views["Matches"] = root.Q<VisualElement>("ViewMatches");
            _views["Competitions"] = root.Q<VisualElement>("ViewCompetitions");
            _views["Analytics"] = root.Q<VisualElement>("ViewAnalytics");
            _views["Finance"] = root.Q<VisualElement>("ViewFinance");
            _views["Social"] = root.Q<VisualElement>("ViewSocial");
            _views["SaveLoad"] = root.Q<VisualElement>("ViewSaveLoad");

            BindNav(root, "NavDashboard", "Dashboard", "nav.dashboard");
            BindNav(root, "NavCalendar", "Calendar", "nav.calendar");
            BindNav(root, "NavOrganization", "Organization", "nav.organization");
            BindNav(root, "NavNews", "News", "nav.news");
            BindNav(root, "NavSquad", "Squad", "nav.squad");
            BindNav(root, "NavTransfers", "Transfers", "nav.transfers");
            BindNav(root, "NavTraining", "Training", "nav.training");
            BindNav(root, "NavTactics", "Tactics", "nav.tactics");
            BindNav(root, "NavStaff", "Staff", "nav.staff");
            BindNav(root, "NavMatches", "Matches", "nav.matches");
            BindNav(root, "NavCompetitions", "Competitions", "nav.competitions");
            BindNav(root, "NavAnalytics", "Analytics", "nav.analytics");
            BindNav(root, "NavFinance", "Finance", "nav.finance");
            BindNav(root, "NavSocial", "Social", "nav.social");
            BindNav(root, "NavSaveLoad", "SaveLoad", "nav.saveload");
        }

        private void BindNav(VisualElement root, string buttonName, string viewKey, string locKey)
        {
            Button btn = root.Q<Button>(buttonName);
            _navButtons[viewKey] = btn;
            _navMeta[viewKey] = (locKey, null);
            btn.clicked += () => SwitchView(viewKey);
        }

        private void BindTooltips()
        {
            _overlay.BindTooltip(_topClubInfoHost, "tt.budget", titleKeyOrText: "top.budget");
            _overlay.BindTooltip(_btnTopNextFocus, "tt.next_focus", titleKeyOrText: "dash.next_focus");
            _overlay.BindTooltip(_topRulesetBadge, "tt.ruleset", titleKeyOrText: "dash.kpi_era");
            _overlay.BindTooltip(_btnNextDay, "tt.next_day", titleKeyOrText: "top.next_day");
            _overlay.BindTooltip(_btnFf7, "tt.ff7", titleKeyOrText: "top.ff7");
            _overlay.BindTooltip(_btnFf30, "tt.ff30", titleKeyOrText: "top.ff30");
            _overlay.BindTooltip(_btnFfEvent, "tt.ff_event", titleKeyOrText: "top.ff_event");
            _overlay.BindTooltip(_btnQuickSave, "tt.quicksave", titleKeyOrText: "top.quicksave");
            _overlay.BindTooltip(_btnOpenSettings, "tt.settings", titleKeyOrText: "top.settings");
            _overlay.BindTooltip(_btnBackToMenu, "tt.menu", titleKeyOrText: "top.menu");

            BindNavTooltip("Dashboard", "tt.nav_dashboard", "nav.dashboard");
            BindNavTooltip("Calendar", "tt.nav_calendar", "nav.calendar");
            BindNavTooltip("Organization", "tt.nav_organization", "nav.organization");
            BindNavTooltip("News", "tt.nav_news", "nav.news");
            BindNavTooltip("Squad", "tt.nav_squad", "nav.squad");
            BindNavTooltip("Transfers", "tt.nav_transfers", "nav.transfers");
            BindNavTooltip("Training", "tt.nav_training", "nav.training");
            BindNavTooltip("Tactics", "tt.nav_tactics", "nav.tactics");
            BindNavTooltip("Staff", "tt.nav_staff", "nav.staff");
            BindNavTooltip("Matches", "tt.nav_matches", "nav.matches");
            BindNavTooltip("Competitions", "tt.nav_competitions", "nav.competitions");
            BindNavTooltip("Analytics", "tt.nav_analytics", "nav.analytics");
            BindNavTooltip("Finance", "tt.nav_finance", "nav.finance");
            BindNavTooltip("Social", "tt.nav_social", "nav.social");
            BindNavTooltip("SaveLoad", "tt.nav_saveload", "nav.saveload");
        }

        private void BindNavTooltip(string viewKey, string tooltipKey, string titleKey)
        {
            if (_navButtons.TryGetValue(viewKey, out Button btn) && btn != null)
            {
                _overlay.BindTooltip(btn, tooltipKey, isLocKey: true, titleKeyOrText: titleKey);
            }
        }

        private void BindPresenters(VisualElement root)
        {
            Action onMutated = () =>
            {
                RefreshCampaignUI(markAllDirty: true);
            };

            _menuPresenter = new MainMenuPresenter(
                serviceHost,
                _overlay,
                ToggleLanguage,
                () => _settingsPresenter.Open());
            _menuPresenter.Bind(root);

            Action<string> inspectPlayer = playerId =>
            {
                SwitchView("Squad");
                _squadPresenter?.InspectPlayer(playerId);
            };

            _dashInfoPresenter = new DashboardAndInfoPresenter(
                serviceHost,
                _overlay,
                onMutated,
                view => SwitchView(view),
                inspectPlayer,
                FastForwardToNextEvent,
                ShowPreMatchBriefingModal);
            _dashInfoPresenter.Bind(root);

            _squadPresenter = new SquadPresenter(
                serviceHost,
                _overlay,
                onMutated,
                playerId =>
                {
                    SwitchView("Transfers");
                    _managementPresenter?.FocusPlayerInTransfers(playerId);
                });
            _squadPresenter.Bind(root);

            _matchesPresenter = new MatchesPresenter(serviceHost, _overlay, () =>
            {
                AutoSaveIfAllowed(isDayOrMatch: true);
                RefreshCampaignUI(markAllDirty: true);
            }, inspectPlayer);
            _matchesPresenter.Bind(root);

            _managementPresenter = new ManagementViewsPresenter(serviceHost, _overlay, onMutated, inspectPlayer);
            _managementPresenter.Bind(root);

            _competitionsPresenter = new CompetitionsViewPresenter(
                serviceHost,
                _overlay,
                onMutated,
                teamId =>
                {
                    SwitchView("Squad");
                    _squadPresenter?.InspectTeam(teamId);
                },
                ShowPreMatchBriefingModal);
            _competitionsPresenter.Bind(root);

            _businessPresenter = new BusinessMediaPresenter(serviceHost, _overlay, onMutated);
            _businessPresenter.Bind(root);

            _analyticsPresenter = new AnalyticsViewPresenter(serviceHost);
            _analyticsPresenter.Bind(root);
        }

        private void PerformQuickSave()
        {
            if (serviceHost.ActiveSession == null) return;
            serviceHost.SaveToSlot("quicksave");
            _dashInfoPresenter?.RefreshSaves();
            _menuPresenter?.RefreshSaves();
        }

        private void AutoSaveIfAllowed(bool isDayOrMatch)
        {
            int mode = GameSettingsService.Current.AutoSaveMode;
            if (mode == 2) return; // Manual only
            if (mode == 1 && !isDayOrMatch) return;
            if (isDayOrMatch)
            {
                serviceHost.AutoSave();
            }
        }

        private void ToggleLanguage()
        {
            Loc.ToggleLanguage();
            PlayerPrefs.SetInt(LangPrefKey, (int)Loc.CurrentLanguage);
            PlayerPrefs.Save();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            ApplyShellLocalization();
            _menuPresenter?.ApplyLocalization();
            _dashInfoPresenter?.ApplyLocalization();
            _squadPresenter?.ApplyLocalization();
            _matchesPresenter?.ApplyLocalization();
            _managementPresenter?.ApplyLocalization();
            _competitionsPresenter?.ApplyLocalization();
            _businessPresenter?.ApplyLocalization();
            _analyticsPresenter?.ApplyLocalization();
            RefreshCampaignUI(markAllDirty: true);
        }

        private void ApplyShellLocalization()
        {
            _btnNextDay.text = Loc.Get("top.next_day");
            _btnFf7.text = Loc.Get("top.ff7");
            _btnFf30.text = Loc.Get("top.ff30");
            _btnFfEvent.text = Loc.Get("top.ff_event");
            _btnLangToggle.text = Loc.LanguageCode;
            _btnQuickSave.text = Loc.Get("top.quicksave");
            if (_btnOpenSettings != null) _btnOpenSettings.text = Loc.Get("top.settings");
            _btnBackToMenu.text = Loc.Get("top.menu");

            _navGroupHQ.text = Loc.Get("nav.group_hq");
            _navGroupTeam.text = Loc.Get("nav.group_team");
            _navGroupEsports.text = Loc.Get("nav.group_esports");
            _navGroupBusiness.text = Loc.Get("nav.group_business");

            RefreshNavLabels();
        }

        private void RefreshNavLabels()
        {
            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                if (_navMeta.TryGetValue(pair.Key, out (string LocKey, string BadgeText) meta))
                {
                    string baseText = Loc.Get(meta.LocKey);
                    pair.Value.text = string.IsNullOrEmpty(meta.BadgeText)
                        ? baseText
                        : $"{baseText}  [{meta.BadgeText}]";
                }
            }
        }

        private void ShowMainMenu()
        {
            _campaignScreen.AddToClassList("csm-hidden");
            _mainMenuScreen.RemoveFromClassList("csm-hidden");
            _menuPresenter?.ResetToHome();
        }

        private void ShowPauseMenu()
        {
            _overlay.ShowRichModal(
                Loc.Get("pause.title"),
                null,
                body =>
                {
                    void AddPauseBtn(string label, string cls, Action cb)
                    {
                        var btn = new Button(() =>
                        {
                            _overlay.CloseModal();
                            cb?.Invoke();
                        }) { text = label };
                        btn.AddToClassList("csm-menu-btn");
                        if (!string.IsNullOrEmpty(cls)) btn.AddToClassList(cls);
                        btn.style.marginBottom = 8;
                        body.Add(btn);
                    }

                    AddPauseBtn(Loc.Get("pause.resume"), "csm-menu-btn--primary", null);
                    AddPauseBtn(Loc.Get("pause.quicksave"), null, PerformQuickSave);
                    AddPauseBtn(Loc.Get("pause.settings"), null, () => _settingsPresenter.Open());
                    AddPauseBtn(Loc.Get("pause.main_menu"), null, ShowMainMenu);
                    AddPauseBtn(Loc.Get("pause.exit"), "csm-menu-btn--danger", () =>
                    {
                        _overlay.ShowConfirm(
                            Loc.Get("menu.exit_title"),
                            Loc.Get("menu.exit_msg"),
                            () =>
                            {
#if UNITY_EDITOR
                                UnityEditor.EditorApplication.isPlaying = false;
#else
                                Application.Quit();
#endif
                            },
                            isDanger: true,
                            confirmLabel: Loc.Get("menu.exit"));
                    });
                },
                width: 380f,
                showCancelButton: false);
        }

        private void OnSessionChanged(CampaignSession _)
        {
            _mainMenuScreen.AddToClassList("csm-hidden");
            _campaignScreen.RemoveFromClassList("csm-hidden");
            RefreshCampaignUI(markAllDirty: true);
        }

        private void OnStatusMessage(string message)
        {
            _menuPresenter?.SetStatus(message);
            _overlay?.ShowToast(message);
        }

        private void OnTopNextFocusClicked()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(session.State);
            if (nextFix != null && string.Compare(nextFix.ScheduledDateIso, session.CurrentDate.ToIsoString(), StringComparison.Ordinal) <= 0)
            {
                ShowPreMatchBriefingModal(nextFix);
            }
            else
            {
                SwitchView("Competitions");
            }
        }

        private void AdvanceDays(int days)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            // Block calendar skip if an unplayed match is already due today!
            if (CheckAndPromptMatchDay(session)) return;

            for (int i = 0; i < days; i++)
            {
                session.AdvanceOneDay();
                if (CheckAndPromptMatchDay(session)) break;
            }

            AutoSaveIfAllowed(isDayOrMatch: true);
            RefreshCampaignUI(markAllDirty: true);
        }

        private void FastForwardDays(int days)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            // Block fast-forward if an unplayed match is already due today!
            if (CheckAndPromptMatchDay(session)) return;

            for (int i = 0; i < days; i++)
            {
                IReadOnlyList<CalendarEvent> events = session.AdvanceOneDay();
                if (CheckAndPromptMatchDay(session))
                {
                    AutoSaveIfAllowed(isDayOrMatch: true);
                    RefreshCampaignUI(markAllDirty: true);
                    return;
                }

                for (int e = 0; e < events.Count; e++)
                {
                    if (events[e].InterruptsFastForward)
                    {
                        _overlay.ShowToast($"{session.CurrentDate}: {events[e].Title}");
                        AutoSaveIfAllowed(isDayOrMatch: true);
                        RefreshCampaignUI(markAllDirty: true);
                        return;
                    }
                }
            }

            _overlay.ShowToast($"+{days}d -> {session.CurrentDate}");
            AutoSaveIfAllowed(isDayOrMatch: true);
            RefreshCampaignUI(markAllDirty: true);
        }

        private void FastForwardToNextEvent()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            if (CheckAndPromptMatchDay(session)) return;

            FastForwardResult result = session.FastForwardToNextEvent();
            ReportFastForwardResult(result);
            AutoSaveIfAllowed(isDayOrMatch: true);
            RefreshCampaignUI(markAllDirty: true);
            CheckAndPromptMatchDay(session);
        }

        private bool CheckAndPromptMatchDay(CampaignSession session)
        {
            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(session.State);
            if (nextFix == null) return false;
            if (string.Compare(nextFix.ScheduledDateIso, session.CurrentDate.ToIsoString(), StringComparison.Ordinal) <= 0)
            {
                ShowPreMatchBriefingModal(nextFix);
                return true;
            }
            return false;
        }

        public void ShowPreMatchBriefingModal(TournamentFixture fixture)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null || fixture == null) return;

            Team teamA = session.State.Teams.Find(t => t.Id == fixture.TeamAId);
            Team teamB = session.State.Teams.Find(t => t.Id == fixture.TeamBId);
            if (teamA == null || teamB == null) return;

            Tournament trn = session.State.ActiveTournaments.Find(t => t.Id == fixture.TournamentId);
            Organization orgA = session.State.Organizations.Find(o => o.Id == teamA.OrganizationId);
            Organization orgB = session.State.Organizations.Find(o => o.Id == teamB.OrganizationId);
            TeamEvaluationSummary evalA = TeamRosterService.EvaluateTeam(session.State, teamA);
            TeamEvaluationSummary evalB = TeamRosterService.EvaluateTeam(session.State, teamB);

            string subtitle = Loc.Format(
                "matchday.subtitle",
                trn != null ? trn.Name : "Tournament",
                fixture.Label,
                fixture.Format);

            _overlay.ShowRichModal(
                Loc.Get("matchday.title"),
                subtitle,
                body =>
                {
                    var matchCard = new VisualElement();
                    matchCard.AddToClassList("csm-well");
                    matchCard.AddToClassList("csm-row");
                    matchCard.AddToClassList("csm-space-between");
                    matchCard.AddToClassList("csm-gap-md");
                    matchCard.style.paddingTop = 14;
                    matchCard.style.paddingBottom = 14;

                    VisualElement BuildSide(Team t, Organization org, TeamEvaluationSummary eval, bool alignRight)
                    {
                        var col = new VisualElement();
                        col.AddToClassList("csm-row");
                        if (alignRight) col.style.flexDirection = FlexDirection.RowReverse;

                        var badge = new ClubBadgeElement(48f);
                        badge.SetClub(org?.Id, org?.LogoPresetId, t.Tag, org?.Colors);
                        if (alignRight) badge.style.marginLeft = 10;
                        else badge.style.marginRight = 10;

                        var txt = new VisualElement();
                        if (alignRight) txt.style.alignItems = Align.FlexEnd;
                        var n = new Label($"{t.Name} [{t.Tag}]");
                        n.AddToClassList("csm-label-bold");
                        UiFonts.ApplyDisplay(n, bold: true);
                        var m = new Label($"OVR {eval.EffectiveRating:F1} · Syn {t.TeamSynergy:F0}%");
                        m.AddToClassList("csm-label-muted");
                        UiFonts.ApplyMono(m);
                        txt.Add(n);
                        txt.Add(m);

                        col.Add(badge);
                        col.Add(txt);
                        return col;
                    }

                    var vsLbl = new Label("VS");
                    vsLbl.AddToClassList("csm-title-display");
                    vsLbl.style.color = new StyleColor(new Color(0.96f, 0.62f, 0.04f));
                    UiFonts.ApplyDisplay(vsLbl, bold: true);

                    matchCard.Add(BuildSide(teamA, orgA, evalA, alignRight: false));
                    matchCard.Add(vsLbl);
                    matchCard.Add(BuildSide(teamB, orgB, evalB, alignRight: true));
                    body.Add(matchCard);

                    void LaunchMatch(MatchPresentationMode mode)
                    {
                        _overlay.CloseModal();
                        MatchSimulationResult res = session.PlayTournamentFixture(fixture);
                        if (res != null)
                        {
                            AutoSaveIfAllowed(isDayOrMatch: true);
                            RefreshCampaignUI(markAllDirty: true);
                            SwitchView("Matches");
                            _matchesPresenter?.OpenMatchResult(res, mode);
                            _overlay.ShowToast($"{res.TeamAName} {res.TeamAMapsWon}:{res.TeamBMapsWon} {res.TeamBName}", ToastKind.Success);
                        }
                    }

                    var btn2D = new Button(() => LaunchMatch(MatchPresentationMode.Viewer2D))
                    {
                        text = Loc.Get("matchday.watch_2d")
                    };
                    btn2D.AddToClassList("csm-menu-btn");
                    btn2D.AddToClassList("csm-menu-btn--primary");

                    var btnLive = new Button(() => LaunchMatch(MatchPresentationMode.LiveText))
                    {
                        text = Loc.Get("matchday.watch_live")
                    };
                    btnLive.AddToClassList("csm-menu-btn");

                    var btnInstant = new Button(() => LaunchMatch(MatchPresentationMode.Scoreboard))
                    {
                        text = Loc.Get("matchday.sim_instant")
                    };
                    btnInstant.AddToClassList("csm-menu-btn");

                    body.Add(btn2D);
                    body.Add(btnLive);
                    body.Add(btnInstant);
                },
                width: 580f,
                showCancelButton: true,
                cancelLabel: Loc.Get("matchday.later"));
        }

        private void ReportFastForwardResult(FastForwardResult result)
        {
            if (result.StopReason == FastForwardStopReason.InterruptedByEvent && result.InterruptingEvents.Count > 0)
            {
                _overlay.ShowToast($"{result.EndDate}: {result.InterruptingEvents[0].Title}");
            }
            else if (result.StopReason == FastForwardStopReason.InterruptedByCallback)
            {
                _overlay.ShowToast($"Milestone ({result.EndDate})!", ToastKind.Success);
            }
            else
            {
                _overlay.ShowToast($"+{result.DaysSimulated}d -> {result.EndDate}");
            }
        }

        private void RefreshCampaignUI(bool markAllDirty = true)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            Organization org = session.GetPlayerOrganization();
            Team myTeam = session.GetPlayerMainTeam();
            EraRuleset rules = session.CurrentRuleset;

            if (org != null)
            {
                _topClubBadge?.SetClub(org.Id, org.LogoPresetId, org.Tag, org.Colors);
                _topOrgName.text = $"{org.Name} [{org.Tag}]";
                _topOrgMetrics.text =
                    $"{Loc.Get("top.budget")}: ${org.Balance:N0}  ·  {Loc.Get("top.rep")}: {org.Reputation}  ·  {Loc.Get("top.fans")}: {org.FanBase:N0}";
            }

            _topDateLabel.text = $"{session.CurrentDate} ({session.CurrentDate.DayOfWeek.ToString().Substring(0, 3)})";
            _topRulesetBadge.text = $"MR{rules.RoundsPerHalf} · {(rules.IsCs2Engine ? "CS2" : "CS:GO")} · {(rules.HasVrsRanking ? "VRS+HLTV" : "HLTV")}";

            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(session.State);
            int pendingInvites = session.State.PendingInvites.FindAll(i => !i.IsAccepted && !i.IsDeclined).Count;
            if (nextFix != null && myTeam != null)
            {
                Team opp = session.State.Teams.Find(t => t.Id == (nextFix.TeamAId == myTeam.Id ? nextFix.TeamBId : nextFix.TeamAId));
                bool isToday = string.Compare(nextFix.ScheduledDateIso, session.CurrentDate.ToIsoString(), StringComparison.Ordinal) <= 0;
                _btnTopNextFocus.text = isToday
                    ? Loc.Format("top.match_day_pill", opp?.Tag ?? "?")
                    : Loc.Format("top.next_match_pill", opp?.Tag ?? "?", nextFix.ScheduledDateIso);
                if (isToday)
                {
                    _btnTopNextFocus.RemoveFromClassList("csm-button--ct");
                    _btnTopNextFocus.AddToClassList("csm-button--primary");
                }
                else
                {
                    _btnTopNextFocus.RemoveFromClassList("csm-button--primary");
                    _btnTopNextFocus.AddToClassList("csm-button--ct");
                }
            }
            else if (pendingInvites > 0)
            {
                _btnTopNextFocus.text = Loc.Format("top.pending_invites", pendingInvites);
                _btnTopNextFocus.RemoveFromClassList("csm-button--primary");
                _btnTopNextFocus.AddToClassList("csm-button--ct");
            }
            else
            {
                _btnTopNextFocus.text = Loc.Get("top.no_upcoming_match");
                _btnTopNextFocus.RemoveFromClassList("csm-button--primary");
                _btnTopNextFocus.AddToClassList("csm-button--ct");
            }

            int starterCount = myTeam != null ? myTeam.StarterSlots.Count : 0;
            _navMeta["Squad"] = ("nav.squad", starterCount < 5 ? $"{starterCount}/5!" : null);
            _navMeta["Competitions"] = ("nav.competitions", pendingInvites > 0 ? pendingInvites.ToString() : null);
            RefreshNavLabels();

            if (markAllDirty)
            {
                for (int i = 0; i < AllViewKeys.Length; i++)
                {
                    _dirtyViews.Add(AllViewKeys[i]);
                }
            }

            RefreshViewIfDirty(_activeViewKey);
        }

        private void RefreshViewIfDirty(string viewKey)
        {
            if (!_dirtyViews.Remove(viewKey)) return;
            if (serviceHost.ActiveSession == null) return;

            switch (viewKey)
            {
                case "Dashboard":
                case "Calendar":
                case "Organization":
                case "News":
                case "SaveLoad":
                    _dashInfoPresenter?.RefreshView(viewKey);
                    break;
                case "Squad":
                    _squadPresenter?.Refresh();
                    break;
                case "Matches":
                    _matchesPresenter?.Refresh();
                    break;
                case "Transfers":
                case "Training":
                case "Tactics":
                case "Staff":
                    _managementPresenter?.RefreshView(viewKey);
                    break;
                case "Competitions":
                    _competitionsPresenter?.RefreshAll();
                    break;
                case "Finance":
                case "Social":
                    _businessPresenter?.RefreshView(viewKey);
                    break;
                case "Analytics":
                    _analyticsPresenter?.RefreshAll();
                    break;
            }
        }

        private void SwitchView(string viewKey)
        {
            _activeViewKey = viewKey;
            foreach (KeyValuePair<string, VisualElement> pair in _views)
            {
                if (pair.Key == viewKey) pair.Value.RemoveFromClassList("csm-hidden");
                else pair.Value.AddToClassList("csm-hidden");
            }

            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                if (pair.Key == viewKey) pair.Value.AddToClassList("csm-nav-btn--active");
                else pair.Value.RemoveFromClassList("csm-nav-btn--active");
            }

            _overlay?.HideTooltip();
            RefreshViewIfDirty(viewKey);
        }
    }
}
