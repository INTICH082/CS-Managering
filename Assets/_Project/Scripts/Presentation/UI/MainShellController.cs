using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Time;
using CSManager.Domain.Competitions;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Slim shell coordinator binding MainShell.uxml, TopBar, Sidebar Navigation, Overlays,
    /// Localization, and modular view presenters.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainShellController : MonoBehaviour
    {
        private const string LangPrefKey = "csm_ui_language";

        [SerializeField] private CampaignServiceHost serviceHost;

        private UIDocument _document;
        private VisualElement _mainMenuScreen;
        private VisualElement _campaignScreen;
        private UiOverlayService _overlay;

        // TopBar & Sidebar
        private ClubBadgeElement _topClubBadge;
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
        private Button _btnBackToMenu;

        private Label _navGroupHQ;
        private Label _navGroupTeam;
        private Label _navGroupEsports;
        private Label _navGroupBusiness;

        private readonly Dictionary<string, VisualElement> _views = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, (string LocKey, string BadgeText)> _navMeta = new Dictionary<string, (string, string)>();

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

            QueryShellElements(root);
            BindPresenters(root);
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
            _btnBackToMenu = root.Q<Button>("BtnBackToMenu");

            UiFonts.ApplyDisplay(_topOrgName, bold: true);
            UiFonts.ApplyMono(_topOrgMetrics);
            UiFonts.ApplyMono(_topDateLabel, bold: true);

            _btnNextDay.clicked += () => AdvanceDays(1);
            _btnFf7.clicked += () => FastForwardDays(7);
            _btnFf30.clicked += () => FastForwardDays(30);
            _btnFfEvent.clicked += FastForwardToNextEvent;
            _btnLangToggle.clicked += ToggleLanguage;
            _btnQuickSave.clicked += () =>
            {
                serviceHost.SaveToSlot("quicksave");
                _dashInfoPresenter?.RefreshSaves();
                _menuPresenter?.RefreshSaves();
            };
            _btnBackToMenu.clicked += () =>
            {
                _overlay.ShowConfirm(
                    Loc.Get("modal.back_menu_title"),
                    Loc.Get("modal.back_menu_msg"),
                    ShowMainMenu,
                    isDanger: false);
            };
            _btnTopNextFocus.clicked += () => SwitchView("Competitions");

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

        private void BindPresenters(VisualElement root)
        {
            Action onMutated = () =>
            {
                serviceHost.AutoSave();
                RefreshCampaignUI();
            };

            _menuPresenter = new MainMenuPresenter(serviceHost, _overlay, ToggleLanguage);
            _menuPresenter.Bind(root);

            _dashInfoPresenter = new DashboardAndInfoPresenter(
                serviceHost,
                _overlay,
                onMutated,
                view => SwitchView(view),
                playerId =>
                {
                    SwitchView("Squad");
                    _squadPresenter?.InspectOwnPlayer(playerId);
                });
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

            _matchesPresenter = new MatchesPresenter(serviceHost, _overlay, onMutated);
            _matchesPresenter.Bind(root);

            _managementPresenter = new ManagementViewsPresenter(serviceHost, _overlay, onMutated);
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
                matchResult =>
                {
                    SwitchView("Matches");
                    _matchesPresenter?.OpenMatchResult(matchResult);
                });
            _competitionsPresenter.Bind(root);

            _businessPresenter = new BusinessMediaPresenter(serviceHost, _overlay, onMutated);
            _businessPresenter.Bind(root);

            _analyticsPresenter = new AnalyticsViewPresenter(serviceHost);
            _analyticsPresenter.Bind(root);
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
            RefreshCampaignUI();
        }

        private void ApplyShellLocalization()
        {
            _btnNextDay.text = Loc.Get("top.next_day");
            _btnFf7.text = Loc.Get("top.ff7");
            _btnFf30.text = Loc.Get("top.ff30");
            _btnFfEvent.text = Loc.Get("top.ff_event");
            _btnLangToggle.text = Loc.LanguageCode;
            _btnQuickSave.text = Loc.Get("top.quicksave");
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
            _menuPresenter?.RefreshSaves();
        }

        private void OnSessionChanged(CampaignSession _)
        {
            _mainMenuScreen.AddToClassList("csm-hidden");
            _campaignScreen.RemoveFromClassList("csm-hidden");
            RefreshCampaignUI();
        }

        private void OnStatusMessage(string message)
        {
            _menuPresenter?.SetStatus(message);
            _overlay?.ShowToast(message);
        }

        private void AdvanceDays(int days)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            for (int i = 0; i < days; i++)
            {
                session.AdvanceOneDay();
            }

            serviceHost.AutoSave();
            RefreshCampaignUI();
        }

        private void FastForwardDays(int days)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            FastForwardResult result = session.FastForwardDays(days);
            ReportFastForwardResult(result);
            serviceHost.AutoSave();
            RefreshCampaignUI();
        }

        private void FastForwardToNextEvent()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            FastForwardResult result = session.FastForwardToNextEvent();
            ReportFastForwardResult(result);
            serviceHost.AutoSave();
            RefreshCampaignUI();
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

        private void RefreshCampaignUI()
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
                _btnTopNextFocus.text = Loc.Format("top.next_match_pill", opp?.Tag ?? "?", nextFix.ScheduledDateIso);
            }
            else if (pendingInvites > 0)
            {
                _btnTopNextFocus.text = Loc.Format("top.pending_invites", pendingInvites);
            }
            else
            {
                _btnTopNextFocus.text = Loc.Get("top.no_upcoming_match");
            }

            int starterCount = myTeam != null ? myTeam.StarterSlots.Count : 0;
            _navMeta["Squad"] = ("nav.squad", starterCount < 5 ? $"{starterCount}/5!" : null);
            _navMeta["Competitions"] = ("nav.competitions", pendingInvites > 0 ? pendingInvites.ToString() : null);
            RefreshNavLabels();

            _dashInfoPresenter?.RefreshAll();
            _squadPresenter?.Refresh();
            _matchesPresenter?.Refresh();
            _managementPresenter?.RefreshAll();
            _competitionsPresenter?.RefreshAll();
            _businessPresenter?.RefreshAll();
            _analyticsPresenter?.RefreshAll();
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
        }
    }
}
