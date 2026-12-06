using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.MatchEngine;
using CSManager.Simulation.Players;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Controller binding the UI Toolkit MainShell.uxml document to CampaignServiceHost.
    /// Keeps all game state mutations inside Simulation/UnityAdapters.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainShellController : MonoBehaviour
    {
        [SerializeField] private CampaignServiceHost serviceHost;

        private UIDocument _document;
        private VisualElement _mainMenuScreen;
        private VisualElement _campaignScreen;

        // Main Menu Elements
        private ScrollView _eraListScroll;
        private Label _eraDetailsTitle;
        private Label _eraDetailsBody;
        private Button _btnModeExisting;
        private Button _btnModeCreate;
        private VisualElement _panelModeExisting;
        private VisualElement _panelModeCreate;
        private Label _existingOrgCountLabel;
        private ScrollView _existingOrgScroll;
        private TextField _inputCampaignName;
        private TextField _inputSeed;
        private TextField _inputCustomOrgName;
        private TextField _inputCustomOrgTag;
        private TextField _inputCustomCountry;
        private DropdownField _dropCustomRegion;
        private DropdownField _dropCustomDifficulty;
        private DropdownField _dropCustomPalette;
        private ScrollView _menuSavesScroll;
        private Label _menuStatusLabel;

        // Campaign TopBar & Nav
        private VisualElement _orgColorAccent;
        private Label _topOrgName;
        private Label _topOrgMetrics;
        private Label _topRulesetBadge;
        private Label _topDateLabel;
        private Label _toastBanner;

        private readonly Dictionary<string, VisualElement> _views = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();

        // Campaign Views
        private Label _dashEraSummary;
        private Label _dashMapPool;
        private ScrollView _dashUpcomingScroll;
        private ScrollView _dashNewsScroll;
        private TextField _inputTargetDate;
        private ScrollView _calendarEventsScroll;
        private ScrollView _calendarMilestonesScroll;
        private Label _orgDetailsText;
        private ScrollView _fullNewsScroll;
        private TextField _inputSaveSlotName;
        private ScrollView _campaignSavesScroll;

        // Squad & Player Profile Views
        private Label _squadHeaderTitle;
        private Label _squadSummaryLabel;
        private Button _btnSquadShowMyTeam;
        private Button _btnSquadShowFreeAgents;
        private ScrollView _squadListScroll;
        private ScrollView _playerProfileScroll;
        private string _inspectedTeamId;
        private bool _showingFreeAgents;
        private string _selectedPlayerId;

        // Matches View
        private DropdownField _dropMatchOpponent;
        private DropdownField _dropMatchFormat;
        private Label _matchHeaderScore;
        private VisualElement _matchLiveControls;
        private VisualElement _matchMapTabsRow;
        private ScrollView _matchRoundsScroll;
        private ScrollView _matchScoreboardScroll;
        private ScrollView _matchCommentaryScroll;
        private readonly List<Team> _matchOpponentCandidates = new List<Team>();
        private MatchSimulationResult _activeMatchResult;
        private int _activeMapIndex;
        private int _liveRevealedRounds;
        private bool _liveModeActive;
        private bool _liveAutoPlaying;
        private IVisualElementScheduledItem _liveTimerItem;
        private ManagementViewsPresenter _managementPresenter;
        private CompetitionsViewPresenter _competitionsPresenter;
        private BusinessMediaPresenter _businessPresenter;
        private AnalyticsViewPresenter _analyticsPresenter;

        // 2D Match Viewer
        private VisualElement _panelMatchViewer2D;
        private Label _viewerRoundTimerLabel;
        private Label _viewerEconomyLabel;
        private DropdownField _dropViewerPov;
        private Button _btnViewerSpeed;
        private MatchViewer2DElement _matchViewer2D;
        private bool _viewerModeActive;
        private bool _viewerPlaying;
        private int _viewerRoundIndex;
        private float _viewerClockSeconds;
        private float _viewerSpeed = 1f;
        private IVisualElementScheduledItem _viewerTimerItem;

        // Menu Selection State
        private IReadOnlyList<EraPreset> _eraPresets;
        private int _selectedEraIndex;
        private CareerStartMode _selectedMode = CareerStartMode.ExistingOrganization;
        private string _selectedExistingOrgId;
        private string _activeViewKey = "Dashboard";

        private static readonly (string Name, BrandColors Colors)[] ColorPalettes =
        {
            ("Amber Gold", new BrandColors("#F59E0B", "#151C26", "#F0F6FC")),
            ("Electric Blue", new BrandColors("#3B82F6", "#0F172A", "#F8FAFC")),
            ("Crimson Strike", new BrandColors("#EF4444", "#18181B", "#FFFFFF")),
            ("Emerald Pulse", new BrandColors("#10B981", "#064E3B", "#ECFDF5")),
            ("Royal Violet", new BrandColors("#8B5CF6", "#1E1B4B", "#FFFFFF"))
        };

        public void Initialize(CampaignServiceHost host)
        {
            serviceHost = host;
            BindIfReady();
        }

        private void OnEnable()
        {
            BindIfReady();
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
                return; // already bound
            }

            QueryElements(root);
            SetupMainMenuControls();
            SetupCampaignControls();

            serviceHost.SessionChanged += OnSessionChanged;
            serviceHost.StatusMessageEmitted += ShowToast;

            ShowMainMenu();
        }

        private void OnDisable()
        {
            if (serviceHost != null)
            {
                serviceHost.SessionChanged -= OnSessionChanged;
                serviceHost.StatusMessageEmitted -= ShowToast;
            }
        }

        private void QueryElements(VisualElement root)
        {
            _mainMenuScreen = root.Q<VisualElement>("MainMenuScreen");
            _campaignScreen = root.Q<VisualElement>("CampaignScreen");

            _eraListScroll = root.Q<ScrollView>("EraListScroll");
            _eraDetailsTitle = root.Q<Label>("EraDetailsTitle");
            _eraDetailsBody = root.Q<Label>("EraDetailsBody");
            _btnModeExisting = root.Q<Button>("BtnModeExisting");
            _btnModeCreate = root.Q<Button>("BtnModeCreate");
            _panelModeExisting = root.Q<VisualElement>("PanelModeExisting");
            _panelModeCreate = root.Q<VisualElement>("PanelModeCreate");
            _existingOrgCountLabel = root.Q<Label>("ExistingOrgCountLabel");
            _existingOrgScroll = root.Q<ScrollView>("ExistingOrgScroll");
            _inputCampaignName = root.Q<TextField>("InputCampaignName");
            _inputSeed = root.Q<TextField>("InputSeed");
            _inputCustomOrgName = root.Q<TextField>("InputCustomOrgName");
            _inputCustomOrgTag = root.Q<TextField>("InputCustomOrgTag");
            _inputCustomCountry = root.Q<TextField>("InputCustomCountry");
            _dropCustomRegion = root.Q<DropdownField>("DropCustomRegion");
            _dropCustomDifficulty = root.Q<DropdownField>("DropCustomDifficulty");
            _dropCustomPalette = root.Q<DropdownField>("DropCustomPalette");
            _menuSavesScroll = root.Q<ScrollView>("MenuSavesScroll");
            _menuStatusLabel = root.Q<Label>("MenuStatusLabel");

            root.Q<Button>("BtnStartCampaign").clicked += OnStartCampaignClicked;
            root.Q<Button>("BtnRefreshSaves").clicked += RefreshMenuSaves;

            _orgColorAccent = root.Q<VisualElement>("OrgColorAccent");
            _topOrgName = root.Q<Label>("TopOrgName");
            _topOrgMetrics = root.Q<Label>("TopOrgMetrics");
            _topRulesetBadge = root.Q<Label>("TopRulesetBadge");
            _topDateLabel = root.Q<Label>("TopDateLabel");
            _toastBanner = root.Q<Label>("ToastBanner");

            root.Q<Button>("BtnNextDay").clicked += () => AdvanceDays(1);
            root.Q<Button>("BtnFastForward7").clicked += () => FastForwardDays(7);
            root.Q<Button>("BtnFastForward30").clicked += () => FastForwardDays(30);
            root.Q<Button>("BtnFastForwardEvent").clicked += FastForwardToNextEvent;
            root.Q<Button>("BtnQuickSave").clicked += () =>
            {
                serviceHost.SaveToSlot("quicksave");
                RefreshSaveLists();
            };
            root.Q<Button>("BtnBackToMenu").clicked += ShowMainMenu;

            _views["Dashboard"] = root.Q<VisualElement>("ViewDashboard");
            _views["Calendar"] = root.Q<VisualElement>("ViewCalendar");
            _views["Organization"] = root.Q<VisualElement>("ViewOrganization");
            _views["Competitions"] = root.Q<VisualElement>("ViewCompetitions");
            _views["News"] = root.Q<VisualElement>("ViewNews");
            _views["Squad"] = root.Q<VisualElement>("ViewSquad");
            _views["Transfers"] = root.Q<VisualElement>("ViewTransfers");
            _views["Training"] = root.Q<VisualElement>("ViewTraining");
            _views["Tactics"] = root.Q<VisualElement>("ViewTactics");
            _views["Staff"] = root.Q<VisualElement>("ViewStaff");
            _views["Matches"] = root.Q<VisualElement>("ViewMatches");
            _views["Finance"] = root.Q<VisualElement>("ViewFinance");
            _views["Social"] = root.Q<VisualElement>("ViewSocial");
            _views["Analytics"] = root.Q<VisualElement>("ViewAnalytics");
            _views["SaveLoad"] = root.Q<VisualElement>("ViewSaveLoad");

            BindNav(root, "NavDashboard", "Dashboard");
            BindNav(root, "NavCalendar", "Calendar");
            BindNav(root, "NavOrganization", "Organization");
            BindNav(root, "NavCompetitions", "Competitions");
            BindNav(root, "NavNews", "News");
            BindNav(root, "NavSquad", "Squad");
            BindNav(root, "NavTransfers", "Transfers");
            BindNav(root, "NavTraining", "Training");
            BindNav(root, "NavTactics", "Tactics");
            BindNav(root, "NavStaff", "Staff");
            BindNav(root, "NavMatches", "Matches");
            BindNav(root, "NavFinance", "Finance");
            BindNav(root, "NavSocial", "Social");
            BindNav(root, "NavAnalytics", "Analytics");
            BindNav(root, "NavSaveLoad", "SaveLoad");

            _managementPresenter = new ManagementViewsPresenter(
                serviceHost,
                () =>
                {
                    serviceHost.AutoSave();
                    RefreshCampaignUI();
                },
                ShowToast);
            _managementPresenter.Bind(root);

            _competitionsPresenter = new CompetitionsViewPresenter(
                serviceHost,
                () =>
                {
                    serviceHost.AutoSave();
                    RefreshCampaignUI();
                },
                ShowToast,
                teamId =>
                {
                    _showingFreeAgents = false;
                    _inspectedTeamId = teamId;
                    SwitchView("Squad");
                    RefreshSquadView();
                },
                matchResult =>
                {
                    StopLiveTimer();
                    _activeMatchResult = matchResult;
                    _activeMapIndex = 0;
                    _liveModeActive = false;
                    _liveRevealedRounds = matchResult.Maps.Count > 0 ? matchResult.Maps[0].Rounds.Count : 0;
                    SwitchView("Matches");
                    RenderActiveMatch();
                });
            _competitionsPresenter.Bind(root);

            _businessPresenter = new BusinessMediaPresenter(
                serviceHost,
                () =>
                {
                    serviceHost.AutoSave();
                    RefreshCampaignUI();
                },
                ShowToast);
            _businessPresenter.Bind(root);

            _analyticsPresenter = new AnalyticsViewPresenter(serviceHost);
            _analyticsPresenter.Bind(root);

            _dashEraSummary = root.Q<Label>("DashEraSummary");
            _dashMapPool = root.Q<Label>("DashMapPool");
            _dashUpcomingScroll = root.Q<ScrollView>("DashUpcomingScroll");
            _dashNewsScroll = root.Q<ScrollView>("DashNewsScroll");

            _inputTargetDate = root.Q<TextField>("InputTargetDate");
            root.Q<Button>("BtnJumpToDate").clicked += OnJumpToDateClicked;
            _calendarEventsScroll = root.Q<ScrollView>("CalendarEventsScroll");
            _calendarMilestonesScroll = root.Q<ScrollView>("CalendarMilestonesScroll");

            _orgDetailsText = root.Q<Label>("OrgDetailsText");
            _fullNewsScroll = root.Q<ScrollView>("FullNewsScroll");

            _inputSaveSlotName = root.Q<TextField>("InputSaveSlotName");
            root.Q<Button>("BtnSaveCustomSlot").clicked += OnSaveCustomSlotClicked;
            _campaignSavesScroll = root.Q<ScrollView>("CampaignSavesScroll");

            _squadHeaderTitle = root.Q<Label>("SquadHeaderTitle");
            _squadSummaryLabel = root.Q<Label>("SquadSummaryLabel");
            _btnSquadShowMyTeam = root.Q<Button>("BtnSquadShowMyTeam");
            _btnSquadShowFreeAgents = root.Q<Button>("BtnSquadShowFreeAgents");
            _squadListScroll = root.Q<ScrollView>("SquadListScroll");
            _playerProfileScroll = root.Q<ScrollView>("PlayerProfileScroll");

            _btnSquadShowMyTeam.clicked += () =>
            {
                _showingFreeAgents = false;
                _inspectedTeamId = null;
                RefreshSquadView();
            };
            _btnSquadShowFreeAgents.clicked += () =>
            {
                _showingFreeAgents = true;
                RefreshSquadView();
            };

            _dropMatchOpponent = root.Q<DropdownField>("DropMatchOpponent");
            _dropMatchFormat = root.Q<DropdownField>("DropMatchFormat");
            _dropMatchFormat.choices = new List<string> { "Bo1", "Bo3", "Bo5" };
            _dropMatchFormat.index = 1;
            _matchHeaderScore = root.Q<Label>("MatchHeaderScore");
            _matchLiveControls = root.Q<VisualElement>("MatchLiveControls");
            _matchMapTabsRow = root.Q<VisualElement>("MatchMapTabsRow");
            _matchRoundsScroll = root.Q<ScrollView>("MatchRoundsScroll");
            _matchScoreboardScroll = root.Q<ScrollView>("MatchScoreboardScroll");
            _matchCommentaryScroll = root.Q<ScrollView>("MatchCommentaryScroll");

            root.Q<Button>("BtnMatchInstant").clicked += () => StartExhibitionMatch(liveMode: false, viewer2d: false);
            root.Q<Button>("BtnMatchLive").clicked += () => StartExhibitionMatch(liveMode: true, viewer2d: false);
            root.Q<Button>("BtnMatchViewer2D").clicked += () => StartExhibitionMatch(liveMode: false, viewer2d: true);
            root.Q<Button>("BtnLiveNextRound").clicked += AdvanceLiveCommentaryRound;
            root.Q<Button>("BtnLiveToggleAuto").clicked += ToggleLiveAutoPlay;
            root.Q<Button>("BtnLiveFinish").clicked += FinishLiveCommentaryMap;

            _panelMatchViewer2D = root.Q<VisualElement>("PanelMatchViewer2D");
            _viewerRoundTimerLabel = root.Q<Label>("ViewerRoundTimerLabel");
            _viewerEconomyLabel = root.Q<Label>("ViewerEconomyLabel");
            _dropViewerPov = root.Q<DropdownField>("DropViewerPov");
            _btnViewerSpeed = root.Q<Button>("BtnViewerSpeed");

            VisualElement viewerHost = root.Q<VisualElement>("MatchViewerCanvasHost");
            if (viewerHost != null)
            {
                _matchViewer2D = new MatchViewer2DElement();
                viewerHost.Add(_matchViewer2D);
            }

            root.Q<Button>("BtnViewerPlayPause").clicked += ToggleViewer2DPlayPause;
            root.Q<Button>("BtnViewerPrevRound").clicked += () => StepViewer2DRound(-1);
            root.Q<Button>("BtnViewerNextRound").clicked += () => StepViewer2DRound(1);
            _btnViewerSpeed.clicked += CycleViewer2DSpeed;
            _dropViewerPov.RegisterValueChangedCallback(_ => RefreshViewer2DFrame());
        }

        private void BindNav(VisualElement root, string buttonName, string viewKey)
        {
            Button btn = root.Q<Button>(buttonName);
            _navButtons[viewKey] = btn;
            btn.clicked += () => SwitchView(viewKey);
        }

        private void SetupMainMenuControls()
        {
            _eraPresets = HistoricalTimelineCatalog.GetStartEraPresets();
            _btnModeExisting.clicked += () => SetStartMode(CareerStartMode.ExistingOrganization);
            _btnModeCreate.clicked += () => SetStartMode(CareerStartMode.CreateYourOrganization);

            _dropCustomRegion.choices = new List<string>(Enum.GetNames(typeof(EsportsRegion)));
            _dropCustomRegion.index = 0;

            _dropCustomDifficulty.choices = new List<string>(Enum.GetNames(typeof(StartDifficulty)));
            _dropCustomDifficulty.index = 0;

            var paletteNames = new List<string>();
            for (int i = 0; i < ColorPalettes.Length; i++)
            {
                paletteNames.Add(ColorPalettes[i].Name);
            }
            _dropCustomPalette.choices = paletteNames;
            _dropCustomPalette.index = 0;

            RebuildEraList();
            SelectEra(0);
            SetStartMode(CareerStartMode.ExistingOrganization);
        }

        private void SetupCampaignControls()
        {
            SwitchView("Dashboard");
        }

        private void RebuildEraList()
        {
            _eraListScroll.Clear();
            for (int i = 0; i < _eraPresets.Count; i++)
            {
                int index = i;
                EraPreset preset = _eraPresets[i];
                var card = new Button(() => SelectEra(index))
                {
                    text = $"{preset.DisplayName}\nStart: {preset.StartDate}"
                };
                card.AddToClassList("csm-card");
                card.style.unityTextAlign = TextAnchor.MiddleLeft;
                if (i == _selectedEraIndex)
                {
                    card.AddToClassList("csm-card--selected");
                }
                _eraListScroll.Add(card);
            }
        }

        private void SelectEra(int index)
        {
            _selectedEraIndex = index;
            EraPreset preset = _eraPresets[index];
            _eraDetailsTitle.text = $"{preset.DisplayName} ({preset.StartDate})";

            var previewTimeline = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                preset.StartDate);

            EraRuleset r = previewTimeline.CurrentRuleset;
            _eraDetailsBody.text =
                $"{preset.Summary}\n" +
                $"Формат: MR{r.RoundsPerHalf} (до {r.RoundsToWinRegulation} раундов) | Движок: {(r.IsCs2Engine ? "CS2" : "CS:GO")}\n" +
                $"Команд в мире: ~{r.TargetWorldTeamCount} | VRS: {(r.HasVrsRanking ? "Активен" : "Появится в 2025")}\n" +
                $"Карты: {string.Join(", ", r.ActiveMapPool)}";

            _inputSeed.value = (preset.StartDate.Year * 10000 + preset.StartDate.Month * 100 + preset.StartDate.Day).ToString();
            RebuildEraList();
            RebuildExistingOrgsForEra(preset.StartDate.Year);
        }

        private void RebuildExistingOrgsForEra(int startYear)
        {
            _existingOrgScroll.Clear();
            IReadOnlyList<HistoricalOrgTemplate> templates = HistoricalOrgCatalog.GetAllTemplates();
            int count = 0;
            string firstAvailable = null;

            for (int i = 0; i < templates.Count; i++)
            {
                HistoricalOrgTemplate t = templates[i];
                if (t.ActiveFromYear > startYear)
                {
                    continue;
                }

                count++;
                if (firstAvailable == null)
                {
                    firstAvailable = t.TemplateId;
                }

                if (string.IsNullOrEmpty(_selectedExistingOrgId))
                {
                    _selectedExistingOrgId = t.TemplateId;
                }

                string capturedId = t.TemplateId;
                var card = new Button(() =>
                {
                    _selectedExistingOrgId = capturedId;
                    RebuildExistingOrgsForEra(startYear);
                })
                {
                    text = $"[{t.Tag}] {t.Name}  •  {t.Region} ({t.Tier})\nПрототип: {t.InspiredBy}  |  Rep: {t.BaseReputation}"
                };
                card.AddToClassList("csm-card");
                card.style.unityTextAlign = TextAnchor.MiddleLeft;
                if (string.Equals(_selectedExistingOrgId, capturedId, StringComparison.Ordinal))
                {
                    card.AddToClassList("csm-card--selected");
                }
                _existingOrgScroll.Add(card);
            }

            if (_selectedExistingOrgId == null || !IsTemplateAvailableInYear(templates, _selectedExistingOrgId, startYear))
            {
                _selectedExistingOrgId = firstAvailable;
                if (firstAvailable != null && count > 0)
                {
                    // Ensure first item highlights cleanly
                    foreach (VisualElement child in _existingOrgScroll.Children())
                    {
                        child.AddToClassList("csm-card--selected");
                        break;
                    }
                }
            }

            _existingOrgCountLabel.text = $"Активных исторических организаций в {startYear} году: {count}";
        }

        private static bool IsTemplateAvailableInYear(IReadOnlyList<HistoricalOrgTemplate> templates, string id, int year)
        {
            for (int i = 0; i < templates.Count; i++)
            {
                if (string.Equals(templates[i].TemplateId, id, StringComparison.Ordinal) && templates[i].ActiveFromYear <= year)
                {
                    return true;
                }
            }
            return false;
        }

        private void SetStartMode(CareerStartMode mode)
        {
            _selectedMode = mode;
            if (mode == CareerStartMode.ExistingOrganization)
            {
                _panelModeExisting.RemoveFromClassList("csm-hidden");
                _panelModeCreate.AddToClassList("csm-hidden");
                _btnModeExisting.AddToClassList("csm-button--primary");
                _btnModeCreate.RemoveFromClassList("csm-button--primary");
            }
            else
            {
                _panelModeCreate.RemoveFromClassList("csm-hidden");
                _panelModeExisting.AddToClassList("csm-hidden");
                _btnModeCreate.AddToClassList("csm-button--primary");
                _btnModeExisting.RemoveFromClassList("csm-button--primary");
            }
        }

        private void OnStartCampaignClicked()
        {
            EraPreset preset = _eraPresets[_selectedEraIndex];
            if (!ulong.TryParse(_inputSeed.value, out ulong seed) || seed == 0)
            {
                seed = 20120821UL;
            }

            var config = new CampaignCreateConfig
            {
                CampaignName = _inputCampaignName.value,
                Seed = seed,
                StartMode = _selectedMode,
                StartDateIso = preset.StartDate.ToIsoString(),
                SelectedExistingOrgTemplateId = _selectedExistingOrgId,
                CustomOrgName = _inputCustomOrgName.value,
                CustomOrgTag = _inputCustomOrgTag.value,
                CustomCountryCode = _inputCustomCountry.value,
                CustomRegion = (EsportsRegion)_dropCustomRegion.index,
                Difficulty = (StartDifficulty)_dropCustomDifficulty.index,
                CustomColors = ColorPalettes[Mathf.Clamp(_dropCustomPalette.index, 0, ColorPalettes.Length - 1)].Colors.Clone()
            };

            serviceHost.StartNewCampaign(config);
        }

        private void ShowMainMenu()
        {
            _campaignScreen.AddToClassList("csm-hidden");
            _mainMenuScreen.RemoveFromClassList("csm-hidden");
            RefreshMenuSaves();
        }

        private void OnSessionChanged(CampaignSession session)
        {
            _mainMenuScreen.AddToClassList("csm-hidden");
            _campaignScreen.RemoveFromClassList("csm-hidden");
            RefreshCampaignUI();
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

        private void OnJumpToDateClicked()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            if (!GameDate.TryParse(_inputTargetDate.value, out GameDate targetDate))
            {
                ShowToast("Неверный формат даты. Используйте YYYY-MM-DD.");
                return;
            }

            if (targetDate <= session.CurrentDate)
            {
                ShowToast($"Целевая дата должна быть позже {session.CurrentDate}.");
                return;
            }

            FastForwardResult result = session.FastForwardTo(targetDate);
            ReportFastForwardResult(result);
            serviceHost.AutoSave();
            RefreshCampaignUI();
        }

        private void ReportFastForwardResult(FastForwardResult result)
        {
            if (result.StopReason == FastForwardStopReason.InterruptedByEvent && result.InterruptingEvents.Count > 0)
            {
                ShowToast($"Пауза ({result.EndDate}): {result.InterruptingEvents[0].Title}");
            }
            else if (result.StopReason == FastForwardStopReason.InterruptedByCallback)
            {
                ShowToast($"Историческая веха достигнута ({result.EndDate})!");
            }
            else
            {
                ShowToast($"Перемотано {result.DaysSimulated} дн. до {result.EndDate}.");
            }
        }

        private void RefreshCampaignUI()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null) return;

            Organization playerOrg = session.GetPlayerOrganization();
            EraRuleset rules = session.CurrentRuleset;

            if (playerOrg != null)
            {
                _topOrgName.text = $"{playerOrg.Name} [{playerOrg.Tag}]";
                _topOrgMetrics.text = $"Budget: ${playerOrg.Balance:N0}  |  Rep: {playerOrg.Reputation}  |  Fans: {playerOrg.FanBase:N0}";
                if (ColorUtility.TryParseHtmlString(playerOrg.Colors.PrimaryHex, out Color accentColor))
                {
                    _orgColorAccent.style.backgroundColor = new StyleColor(accentColor);
                }

                _orgDetailsText.text =
                    $"Организация: {playerOrg.Name} [{playerOrg.Tag}]\n" +
                    $"Прототип: {playerOrg.InspiredBy}\n" +
                    $"Регион / Страна: {playerOrg.Region} ({playerOrg.CountryCode})\n" +
                    $"Основана: {playerOrg.FoundedDateIso}\n" +
                    $"Бюджет: ${playerOrg.Balance:N0}\n" +
                    $"Репутация: {playerOrg.Reputation} / 1000\n" +
                    $"Фанаты: {playerOrg.FanBase:N0}\n" +
                    $"Команд в структуре: {playerOrg.TeamIds.Count}\n" +
                    $"Трофеи: {(playerOrg.Achievements != null && playerOrg.Achievements.Count > 0 ? string.Join(" | ", playerOrg.Achievements) : "Пока нет")}";
            }

            _topDateLabel.text = $"{session.CurrentDate} ({session.CurrentDate.DayOfWeek.ToString().Substring(0, 3)})";
            _topRulesetBadge.text = $"MR{rules.RoundsPerHalf} | {(rules.IsCs2Engine ? "CS2" : "CS:GO")} | {(rules.HasVrsRanking ? "VRS+HLTV" : "HLTV")}";

            Team myTeam = session.GetPlayerMainTeam();
            int starterCount = myTeam != null ? myTeam.StarterSlots.Count : 0;
            int pendingInvites = session.State.PendingInvites.FindAll(i => !i.IsAccepted && !i.IsDeclined).Count;
            string balanceWarning = playerOrg != null && playerOrg.Balance < 0 ? "  |  ВНИМАНИЕ: ОТРИЦАТЕЛЬНЫЙ БАЛАНС!" : "";
            string rosterWarning = starterCount < 5 ? $"  |  В ОСНОВЕ {starterCount}/5 ИГРОКОВ!" : "";

            _dashEraSummary.text =
                $"Эпоха: {rules.EraName}\n" +
                $"Формат матчей: MR{rules.RoundsPerHalf} (победа на {rules.RoundsToWinRegulation}, OT MR{rules.OvertimeRoundsPerHalf})\n" +
                $"Major-система: {(rules.HasMajorSystem ? "Активна" : "Ещё не введена")}  |  VRS: {(rules.HasVrsRanking ? "Активен" : "Ожидается в 2025")}\n" +
                $"Команд в мире: {session.State.Teams.Count}  |  Турнирных инвайтов: {pendingInvites}{balanceWarning}{rosterWarning}";
            _dashMapPool.text = string.Join("  •  ", rules.ActiveMapPool);

            // Upcoming events
            _dashUpcomingScroll.Clear();
            _calendarEventsScroll.Clear();
            IReadOnlyList<CalendarEvent> upcoming = session.Calendar.GetUpcomingEvents(180);
            for (int i = 0; i < upcoming.Count; i++)
            {
                CalendarEvent e = upcoming[i];
                string line = $"{e.Date}  [{e.Category}]  {e.Title}";
                if (i < 6)
                {
                    var card = new Label(line);
                    card.AddToClassList("csm-card");
                    _dashUpcomingScroll.Add(card);
                }

                var calCard = new Label(line + (e.InterruptsFastForward ? "  [PAUSE]" : ""));
                calCard.AddToClassList("csm-card");
                _calendarEventsScroll.Add(calCard);
            }

            // Upcoming global historical milestones
            _calendarMilestonesScroll.Clear();
            var timelinePreview = new TimelineService(
                rules,
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                session.CurrentDate,
                alreadyTriggeredIds: session.State.TriggeredMilestoneIds);
            IReadOnlyList<TimelineMilestone> milestones = timelinePreview.GetUpcomingMilestones(session.CurrentDate);
            for (int i = 0; i < milestones.Count; i++)
            {
                TimelineMilestone m = milestones[i];
                var mCard = new Label($"{m.TriggerDate} — {m.Title}\n{m.Description}");
                mCard.AddToClassList("csm-card");
                mCard.style.whiteSpace = WhiteSpace.Normal;
                _calendarMilestonesScroll.Add(mCard);
            }

            // Default suggested target date to next milestone if any
            if (milestones.Count > 0)
            {
                _inputTargetDate.value = milestones[0].TriggerDate.ToIsoString();
            }

            // News Feed
            _dashNewsScroll.Clear();
            _fullNewsScroll.Clear();
            List<NewsItem> news = session.State.NewsFeed;
            for (int i = 0; i < news.Count; i++)
            {
                NewsItem n = news[i];
                var newsLabel = new Label($"[{n.DateIso}] {n.Headline}\n{n.Body}");
                newsLabel.AddToClassList("csm-card");
                newsLabel.style.whiteSpace = WhiteSpace.Normal;
                if (i < 12)
                {
                    _dashNewsScroll.Add(newsLabel);
                }

                var fullLabel = new Label($"[{n.DateIso}] ({n.Category}) {n.Headline}\n{n.Body}");
                fullLabel.AddToClassList("csm-card");
                fullLabel.style.whiteSpace = WhiteSpace.Normal;
                _fullNewsScroll.Add(fullLabel);
            }

            _competitionsPresenter?.RefreshAll();
            _businessPresenter?.RefreshAll();
            _analyticsPresenter?.RefreshAll();
            RefreshSquadView();
            RefreshMatchesView();
            _managementPresenter?.RefreshAll();
            RefreshSaveLists();
        }

        private void SwitchView(string viewKey, string activeNavOverride = null)
        {
            _activeViewKey = viewKey;
            foreach (KeyValuePair<string, VisualElement> pair in _views)
            {
                if (pair.Key == viewKey)
                {
                    pair.Value.RemoveFromClassList("csm-hidden");
                }
                else
                {
                    pair.Value.AddToClassList("csm-hidden");
                }
            }

            string navKey = activeNavOverride ?? viewKey;
            foreach (KeyValuePair<string, Button> pair in _navButtons)
            {
                if (pair.Key == navKey)
                {
                    pair.Value.AddToClassList("csm-nav-btn--active");
                }
                else
                {
                    pair.Value.RemoveFromClassList("csm-nav-btn--active");
                }
            }
        }

        private void OnSaveCustomSlotClicked()
        {
            string slotName = string.IsNullOrWhiteSpace(_inputSaveSlotName.value)
                ? "manual_slot"
                : _inputSaveSlotName.value.Trim();
            serviceHost.SaveToSlot(slotName, isAutoSave: false);
            RefreshSaveLists();
        }

        private void RefreshMenuSaves()
        {
            PopulateSaveScroll(_menuSavesScroll);
        }

        private void RefreshSaveLists()
        {
            PopulateSaveScroll(_campaignSavesScroll);
            PopulateSaveScroll(_menuSavesScroll);
        }

        private void PopulateSaveScroll(ScrollView scroll)
        {
            if (scroll == null || serviceHost == null) return;
            scroll.Clear();

            IReadOnlyList<SaveSlotSummary> slots = serviceHost.ListSaveSlots();
            if (slots.Count == 0)
            {
                var empty = new Label("Нет сохранённых кампаний.");
                empty.AddToClassList("csm-label-muted");
                scroll.Add(empty);
                return;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                SaveSlotSummary slot = slots[i];
                string capturedId = slot.SaveId;

                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.Add(new Label($"{slot.CampaignName} ({(slot.IsAutoSave ? "Auto" : slot.SaveId)})")
                {
                    style = { unityFontStyleAndWeight = FontStyle.Bold }
                });
                card.Add(new Label($"Date: {slot.GameDateIso}  |  v{slot.SchemaVersion}")
                {
                    style = { fontSize = 11, marginBottom = 6, color = new StyleColor(new Color(0.61f, 0.65f, 0.71f)) }
                });

                var actions = new VisualElement();
                actions.AddToClassList("csm-row");
                var btnLoad = new Button(() => serviceHost.LoadFromSlot(capturedId)) { text = "Загрузить" };
                btnLoad.AddToClassList("csm-button");
                btnLoad.AddToClassList("csm-button--primary");
                var btnDel = new Button(() =>
                {
                    serviceHost.DeleteSaveSlot(capturedId);
                    RefreshSaveLists();
                }) { text = "Удалить" };
                btnDel.AddToClassList("csm-button");

                actions.Add(btnLoad);
                actions.Add(btnDel);
                card.Add(actions);
                scroll.Add(card);
            }
        }

        private void ShowToast(string message)
        {
            if (_menuStatusLabel != null)
            {
                _menuStatusLabel.text = message;
            }

            if (_toastBanner != null)
            {
                _toastBanner.text = message;
                _toastBanner.RemoveFromClassList("csm-hidden");
            }
        }

        private void RefreshSquadView()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null || _squadListScroll == null) return;

            _squadListScroll.Clear();
            Organization playerOrg = session.GetPlayerOrganization();
            string myTeamId = playerOrg != null && playerOrg.TeamIds.Count > 0 ? playerOrg.TeamIds[0] : null;

            if (_showingFreeAgents)
            {
                _btnSquadShowFreeAgents.AddToClassList("csm-button--primary");
                _btnSquadShowMyTeam.RemoveFromClassList("csm-button--primary");
                _squadHeaderTitle.text = "СВОБОДНЫЕ АГЕНТЫ И МОЛОДЫЕ ТАЛАНТЫ";

                List<Player> freeAgents = TeamRosterService.GetFreeAgents(session.State, 60);
                _squadSummaryLabel.text = $"Свободных агентов показано: {freeAgents.Count} (топ по рейтингу)";

                for (int i = 0; i < freeAgents.Count; i++)
                {
                    AddPlayerCard(freeAgents[i], null, isPlayerTeam: false);
                }

                if (freeAgents.Count > 0 && (string.IsNullOrEmpty(_selectedPlayerId) || !freeAgents.Exists(p => p.Id == _selectedPlayerId)))
                {
                    _selectedPlayerId = freeAgents[0].Id;
                }
                RefreshPlayerProfile();
                return;
            }

            _btnSquadShowMyTeam.AddToClassList("csm-button--primary");
            _btnSquadShowFreeAgents.RemoveFromClassList("csm-button--primary");

            string targetTeamId = string.IsNullOrEmpty(_inspectedTeamId) ? myTeamId : _inspectedTeamId;
            Team targetTeam = session.State.Teams.Find(t => string.Equals(t.Id, targetTeamId, StringComparison.Ordinal));
            if (targetTeam == null) return;

            bool isOwnTeam = string.Equals(targetTeam.Id, myTeamId, StringComparison.Ordinal);
            _squadHeaderTitle.text = isOwnTeam ? "МОЙ СОСТАВ И ПРОФИЛИ" : $"СОСТАВ: {targetTeam.Name.ToUpperInvariant()} [{targetTeam.Tag}]";

            TeamEvaluationSummary eval = TeamRosterService.EvaluateTeam(session.State, targetTeam);
            _squadSummaryLabel.text =
                $"Effective Rating: {eval.EffectiveRating:F1}  |  Avg: {eval.AverageStarterRating:F1}  |  " +
                $"Synergy: {targetTeam.TeamSynergy:F0}%  |  IGL: {(eval.HasIgl ? "Yes" : "MISSING")}  |  AWP: {(eval.HasAwper ? "Yes" : "MISSING")}";

            if (!isOwnTeam)
            {
                Organization rivalOrg = session.State.Organizations.Find(o => string.Equals(o.Id, targetTeam.OrganizationId, StringComparison.Ordinal));
                if (rivalOrg?.AiProfile != null)
                {
                    var aiCard = new Label(
                        $"AI Стратегия: {rivalOrg.AiProfile.Goal}  |  Трансферы: {rivalOrg.AiProfile.TransferPolicy}  |  Финансы: {rivalOrg.AiProfile.FinancialStrategy}\n" +
                        $"Уверенность в составе: {rivalOrg.AiProfile.RosterConfidence:F0}%  |  Бюджет: ${rivalOrg.Balance:N0}");
                    aiCard.AddToClassList("csm-card");
                    aiCard.style.whiteSpace = WhiteSpace.Normal;
                    _squadListScroll.Add(aiCard);
                }
            }

            List<Player> players = TeamRosterService.GetTeamPlayers(session.State, targetTeam.Id);
            for (int i = 0; i < players.Count; i++)
            {
                Player p = players[i];
                TeamRoleSlot slot = targetTeam.StarterSlots.Find(s => string.Equals(s.PlayerId, p.Id, StringComparison.Ordinal));
                AddPlayerCard(p, slot, isOwnTeam);
            }

            if (players.Count > 0 && (string.IsNullOrEmpty(_selectedPlayerId) || !players.Exists(p => p.Id == _selectedPlayerId)))
            {
                _selectedPlayerId = players[0].Id;
            }

            RefreshPlayerProfile();
        }

        private void AddPlayerCard(Player p, TeamRoleSlot slot, bool isPlayerTeam)
        {
            CampaignSession session = serviceHost.ActiveSession;
            int age = session.CurrentDate.CalculateAge(GameDate.Parse(p.BirthDateIso));
            PlayerRole displayRole = slot != null ? slot.AssignedRole : p.PrimaryRole;
            float roleRating = PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, displayRole);

            var card = new VisualElement();
            card.AddToClassList("csm-card");
            if (string.Equals(_selectedPlayerId, p.Id, StringComparison.Ordinal))
            {
                card.AddToClassList("csm-card--selected");
            }

            var topRow = new VisualElement();
            topRow.AddToClassList("csm-row");
            topRow.style.justifyContent = Justify.SpaceBetween;

            var selectBtn = new Button(() =>
            {
                _selectedPlayerId = p.Id;
                RefreshSquadView();
            })
            {
                text = $"{p.Nickname} ({p.FirstName} {p.LastName}) • {p.Nationality} • {age} y/o"
            };
            selectBtn.style.backgroundColor = Color.clear;
            selectBtn.style.borderLeftWidth = 0;
            selectBtn.style.borderRightWidth = 0;
            selectBtn.style.borderTopWidth = 0;
            selectBtn.style.borderBottomWidth = 0;
            selectBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            selectBtn.style.color = new StyleColor(new Color(0.94f, 0.96f, 0.99f));

            var ratingBadge = new Label($"OVR {roleRating:F0}");
            ratingBadge.AddToClassList("csm-badge");
            ratingBadge.AddToClassList("csm-badge--accent");

            topRow.Add(selectBtn);
            topRow.Add(ratingBadge);
            card.Add(topRow);

            var metaLabel = new Label(
                $"Role: {displayRole}  |  Form: {p.CurrentForm:F0}  |  Fatigue: {p.Fatigue:F0}%  |  Morale: {p.Morale:F0}  |  Value: ${p.MarketValue:N0}");
            metaLabel.AddToClassList("csm-label-muted");
            card.Add(metaLabel);

            if (isPlayerTeam && slot != null)
            {
                var roleNames = new List<string>(Enum.GetNames(typeof(PlayerRole)));
                var roleDropdown = new DropdownField("Позиция в составе", roleNames, (int)slot.AssignedRole);
                roleDropdown.AddToClassList("csm-input");
                roleDropdown.style.marginTop = 6;
                string capturedPlayerId = p.Id;
                string capturedTeamId = p.TeamId;
                roleDropdown.RegisterValueChangedCallback(evt =>
                {
                    if (Enum.TryParse(evt.newValue, out PlayerRole newRole))
                    {
                        TeamRosterService.SetStarterRole(session.State, capturedTeamId, capturedPlayerId, newRole);
                        RefreshSquadView();
                    }
                });
                card.Add(roleDropdown);
            }
            else if (isPlayerTeam && slot == null)
            {
                string capturedSubId = p.Id;
                string capturedTeamId = p.TeamId;
                var promoteBtn = new Button(() =>
                {
                    Team myTeam = session.GetPlayerMainTeam();
                    if (myTeam == null) return;

                    // Swap with the lowest-rated starter if 5 starters already exist
                    string swapTargetId = null;
                    if (myTeam.StarterSlots.Count >= 5)
                    {
                        float lowest = float.MaxValue;
                        for (int i = 0; i < myTeam.StarterSlots.Count; i++)
                        {
                            Player st = session.State.Players.Find(x => x.Id == myTeam.StarterSlots[i].PlayerId);
                            float r = st != null ? st.OverallRating : 0f;
                            if (r < lowest)
                            {
                                lowest = r;
                                swapTargetId = myTeam.StarterSlots[i].PlayerId;
                            }
                        }
                    }

                    if (TeamRosterService.PromoteSubToStarter(session.State, capturedTeamId, capturedSubId, swapTargetId))
                    {
                        ShowToast($"{p.Nickname} переведён в стартовую пятёрку!");
                        serviceHost.AutoSave();
                        RefreshSquadView();
                    }
                }) { text = "Поставить в стартовую пятёрку" };
                promoteBtn.AddToClassList("csm-button");
                promoteBtn.style.marginTop = 6;
                card.Add(promoteBtn);
            }

            _squadListScroll.Add(card);
        }

        private void RefreshPlayerProfile()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null || _playerProfileScroll == null) return;

            _playerProfileScroll.Clear();
            Player p = session.State.Players.Find(x => string.Equals(x.Id, _selectedPlayerId, StringComparison.Ordinal));
            if (p == null)
            {
                _playerProfileScroll.Add(new Label("Выберите игрока для просмотра профиля."));
                return;
            }

            int age = session.CurrentDate.CalculateAge(GameDate.Parse(p.BirthDateIso));
            var header = new Label($"{p.FullName}  [{p.Nationality}, {age} лет]");
            header.AddToClassList("csm-title-md");
            _playerProfileScroll.Add(header);

            string contractLine = p.Status == RosterStatus.FreeAgent
                ? "Статус: Свободный агент"
                : $"Зарплата: ${p.Contract.MonthlySalary:N0}/мес  |  Выкуп: ${p.Contract.BuyoutClause:N0}  |  До {p.Contract.ExpiryDateIso}";

            var bio = new Label(
                $"Прототип: {p.InspiredBy}\n" +
                $"Роли: {p.PrimaryRole} / {p.SecondaryRole}  |  Потенциал: {p.Potential:F0}  |  Цена: ${p.MarketValue:N0}\n" +
                $"{contractLine}");
            bio.AddToClassList("csm-label-muted");
            bio.style.whiteSpace = WhiteSpace.Normal;
            bio.style.marginBottom = 10;
            _playerProfileScroll.Add(bio);

            AddSectionHeader(_playerProfileScroll, "СОСТОЯНИЕ И РОЛИ");
            AddStatBar(_playerProfileScroll, "Current Form", p.CurrentForm);
            AddStatBar(_playerProfileScroll, "Morale", p.Morale);
            AddStatBar(_playerProfileScroll, "Fatigue", p.Fatigue);

            AddSectionHeader(_playerProfileScroll, "ВЛАДЕНИЕ РОЛЯМИ (0-100)");
            AddStatBar(_playerProfileScroll, "IGL", p.Roles.IGL);
            AddStatBar(_playerProfileScroll, "AWPer", p.Roles.AWPer);
            AddStatBar(_playerProfileScroll, "Entry Fragger", p.Roles.EntryFragger);
            AddStatBar(_playerProfileScroll, "Support", p.Roles.Support);
            AddStatBar(_playerProfileScroll, "Lurker", p.Roles.Lurker);
            AddStatBar(_playerProfileScroll, "Rifler", p.Roles.Rifler);

            AddSectionHeader(_playerProfileScroll, "ИГРОВЫЕ ХАРАКТЕРИСТИКИ (13)");
            AddStatBar(_playerProfileScroll, "Aim", p.Gameplay.Aim);
            AddStatBar(_playerProfileScroll, "Reflexes", p.Gameplay.Reflexes);
            AddStatBar(_playerProfileScroll, "Movement", p.Gameplay.Movement);
            AddStatBar(_playerProfileScroll, "Crosshair", p.Gameplay.CrosshairPlacement);
            AddStatBar(_playerProfileScroll, "Game Sense", p.Gameplay.GameSense);
            AddStatBar(_playerProfileScroll, "Positioning", p.Gameplay.Positioning);
            AddStatBar(_playerProfileScroll, "Utility Usage", p.Gameplay.UtilityUsage);
            AddStatBar(_playerProfileScroll, "Clutch", p.Gameplay.Clutch);
            AddStatBar(_playerProfileScroll, "Entry Fragging", p.Gameplay.EntryFragging);
            AddStatBar(_playerProfileScroll, "Trading", p.Gameplay.Trading);
            AddStatBar(_playerProfileScroll, "Communication", p.Gameplay.Communication);
            AddStatBar(_playerProfileScroll, "Consistency", p.Gameplay.Consistency);
            AddStatBar(_playerProfileScroll, "Adaptability", p.Gameplay.Adaptability);

            AddSectionHeader(_playerProfileScroll, "ПСИХОЛОГИЯ (8)");
            AddStatBar(_playerProfileScroll, "Confidence", p.Mental.Confidence);
            AddStatBar(_playerProfileScroll, "Discipline", p.Mental.Discipline);
            AddStatBar(_playerProfileScroll, "Leadership", p.Mental.Leadership);
            AddStatBar(_playerProfileScroll, "Ambition", p.Mental.Ambition);
            AddStatBar(_playerProfileScroll, "Teamwork", p.Mental.Teamwork);
            AddStatBar(_playerProfileScroll, "Stress Resist", p.Mental.StressResistance);
            AddStatBar(_playerProfileScroll, "Motivation", p.Mental.Motivation);
            AddStatBar(_playerProfileScroll, "Temperament", p.Mental.Temperament);

            List<string> strengths = PlayerRatingCalculator.ExtractTopStrengths(p.Gameplay);
            List<string> weaknesses = PlayerRatingCalculator.ExtractWeaknesses(p.Gameplay);
            var swLabel = new Label($"Сильные: {string.Join(", ", strengths)}\nСлабые: {string.Join(", ", weaknesses)}");
            swLabel.AddToClassList("csm-card");
            swLabel.style.whiteSpace = WhiteSpace.Normal;
            swLabel.style.marginTop = 8;
            _playerProfileScroll.Add(swLabel);

            if (p.CareerHistory != null && p.CareerHistory.Count > 0)
            {
                AddSectionHeader(_playerProfileScroll, "ИСТОРИЯ КАРЬЕРЫ");
                for (int i = p.CareerHistory.Count - 1; i >= 0; i--)
                {
                    CareerHistoryEntry ch = p.CareerHistory[i];
                    string years = ch.ToYear == 0 ? $"{ch.FromYear}–н.в." : $"{ch.FromYear}–{ch.ToYear}";
                    var chLbl = new Label($"{years}  •  {ch.TeamName} ({ch.Role})  |  Maps: {ch.MapsPlayed}  |  Avg Rating: {ch.AverageRating:F2}");
                    chLbl.AddToClassList("csm-label-muted");
                    chLbl.style.marginBottom = 2;
                    _playerProfileScroll.Add(chLbl);
                }
            }
        }

        private static void AddSectionHeader(VisualElement parent, string title)
        {
            var lbl = new Label(title);
            lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            lbl.style.marginTop = 8;
            lbl.style.marginBottom = 4;
            lbl.style.color = new StyleColor(new Color(0.96f, 0.62f, 0.04f));
            parent.Add(lbl);
        }

        private static void AddStatBar(VisualElement parent, string labelText, float value)
        {
            float clamped = Mathf.Clamp(value, 0f, 100f);
            var row = new VisualElement();
            row.AddToClassList("csm-stat-row");

            var lbl = new Label(labelText);
            lbl.AddToClassList("csm-stat-label");

            var barBg = new VisualElement();
            barBg.AddToClassList("csm-stat-bar-bg");

            var barFill = new VisualElement();
            barFill.AddToClassList("csm-stat-bar-fill");
            barFill.style.width = Length.Percent(clamped);

            Color fillColor = clamped >= 80f
                ? new Color(0.13f, 0.77f, 0.37f)
                : (clamped >= 62f ? new Color(0.96f, 0.62f, 0.04f) : new Color(0.42f, 0.46f, 0.52f));
            barFill.style.backgroundColor = new StyleColor(fillColor);

            barBg.Add(barFill);

            var valLbl = new Label($"{clamped:F0}");
            valLbl.AddToClassList("csm-stat-value");

            row.Add(lbl);
            row.Add(barBg);
            row.Add(valLbl);
            parent.Add(row);
        }

        private void RefreshMatchesView()
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null || _dropMatchOpponent == null) return;

            Team myTeam = session.GetPlayerMainTeam();
            _matchOpponentCandidates.Clear();
            var choices = new List<string>();

            var sorted = new List<Team>(session.State.Teams);
            sorted.Sort((a, b) => b.HltvPoints.CompareTo(a.HltvPoints));

            for (int i = 0; i < sorted.Count && _matchOpponentCandidates.Count < 40; i++)
            {
                Team t = sorted[i];
                if (myTeam != null && string.Equals(t.Id, myTeam.Id, StringComparison.Ordinal)) continue;
                _matchOpponentCandidates.Add(t);
                choices.Add($"[{t.Tag}] {t.Name} ({t.Tier})");
            }

            int prevIndex = _dropMatchOpponent.index;
            _dropMatchOpponent.choices = choices;
            if (choices.Count > 0)
            {
                _dropMatchOpponent.index = (prevIndex >= 0 && prevIndex < choices.Count) ? prevIndex : 0;
            }

            if (_activeMatchResult == null)
            {
                RenderRecentMatchesInCommentary(session);
            }
            else
            {
                RenderActiveMatch();
            }
        }

        private void StartExhibitionMatch(bool liveMode, bool viewer2d)
        {
            CampaignSession session = serviceHost.ActiveSession;
            if (session == null || _matchOpponentCandidates.Count == 0) return;

            Team myTeam = session.GetPlayerMainTeam();
            if (myTeam == null) return;

            int idx = Mathf.Clamp(_dropMatchOpponent.index, 0, _matchOpponentCandidates.Count - 1);
            Team opponent = _matchOpponentCandidates[idx];

            SeriesFormat fmt = _dropMatchFormat.index == 0
                ? SeriesFormat.Bo1
                : (_dropMatchFormat.index == 2 ? SeriesFormat.Bo5 : SeriesFormat.Bo3);

            StopLiveTimer();
            StopViewer2DTimer();
            _activeMatchResult = session.PlayMatchSeries(myTeam, opponent, fmt);
            _activeMapIndex = 0;
            _liveModeActive = liveMode;
            _liveAutoPlaying = liveMode;
            _viewerModeActive = viewer2d;

            if (_activeMatchResult.Maps.Count > 0)
            {
                _liveRevealedRounds = liveMode ? 1 : _activeMatchResult.Maps[0].Rounds.Count;
            }

            serviceHost.AutoSave();
            RefreshCampaignUI();

            if (liveMode)
            {
                _panelMatchViewer2D?.AddToClassList("csm-hidden");
                StartLiveTimer();
            }
            else if (viewer2d)
            {
                StartViewer2D();
            }
            else
            {
                _panelMatchViewer2D?.AddToClassList("csm-hidden");
            }
        }

        private void StartViewer2D()
        {
            if (_activeMatchResult == null || _activeMatchResult.Maps.Count == 0 || _panelMatchViewer2D == null) return;

            MapMatchResult map = _activeMatchResult.Maps[Mathf.Clamp(_activeMapIndex, 0, _activeMatchResult.Maps.Count - 1)];
            _panelMatchViewer2D.RemoveFromClassList("csm-hidden");

            var povChoices = new List<string> { "All (Broadcast)" };
            for (int i = 0; i < map.PlayerStats.Count; i++)
            {
                povChoices.Add(map.PlayerStats[i].PlayerNickname);
            }
            _dropViewerPov.choices = povChoices;
            _dropViewerPov.index = 0;

            _viewerRoundIndex = 0;
            _viewerClockSeconds = 0f;
            _viewerPlaying = true;
            _liveModeActive = true;
            _liveRevealedRounds = 1;

            StartViewer2DTimer();
            RefreshViewer2DFrame();
        }

        private void StartViewer2DTimer()
        {
            StopViewer2DTimer();
            if (_matchViewer2D == null) return;
            _viewerPlaying = true;
            _viewerTimerItem = _matchViewer2D.schedule.Execute(() =>
            {
                if (!_viewerPlaying || _activeMatchResult == null || _activeMapIndex >= _activeMatchResult.Maps.Count) return;

                MapMatchResult map = _activeMatchResult.Maps[_activeMapIndex];
                if (_viewerRoundIndex >= map.Rounds.Count)
                {
                    StopViewer2DTimer();
                    return;
                }

                RoundRecord round = map.Rounds[_viewerRoundIndex];
                float maxRoundSeconds = 10f;
                for (int i = 0; i < round.Events.Count; i++)
                {
                    if (round.Events[i].RoundSecondsElapsed > maxRoundSeconds)
                    {
                        maxRoundSeconds = round.Events[i].RoundSecondsElapsed;
                    }
                }

                _viewerClockSeconds += 1.6f * _viewerSpeed;
                if (_viewerClockSeconds > maxRoundSeconds + 2.5f)
                {
                    if (_viewerRoundIndex + 1 < map.Rounds.Count)
                    {
                        _viewerRoundIndex++;
                        _viewerClockSeconds = 0f;
                        _liveRevealedRounds = _viewerRoundIndex + 1;
                        RenderActiveMatch();
                    }
                    else
                    {
                        _viewerPlaying = false;
                        StopViewer2DTimer();
                    }
                }

                RefreshViewer2DFrame();
            }).Every(100);
        }

        private void StopViewer2DTimer()
        {
            _viewerPlaying = false;
            _viewerTimerItem?.Pause();
            _viewerTimerItem = null;
        }

        private void ToggleViewer2DPlayPause()
        {
            if (!_viewerModeActive) return;
            if (_viewerPlaying)
            {
                StopViewer2DTimer();
            }
            else
            {
                StartViewer2DTimer();
            }
        }

        private void StepViewer2DRound(int delta)
        {
            if (_activeMatchResult == null || _activeMapIndex >= _activeMatchResult.Maps.Count) return;
            MapMatchResult map = _activeMatchResult.Maps[_activeMapIndex];
            _viewerRoundIndex = Mathf.Clamp(_viewerRoundIndex + delta, 0, Mathf.Max(0, map.Rounds.Count - 1));
            _viewerClockSeconds = 0f;
            _liveRevealedRounds = _viewerRoundIndex + 1;
            RenderActiveMatch();
            RefreshViewer2DFrame();
        }

        private void CycleViewer2DSpeed()
        {
            _viewerSpeed = _viewerSpeed < 1.5f ? 2f : (_viewerSpeed < 3f ? 4f : 1f);
            if (_btnViewerSpeed != null)
            {
                _btnViewerSpeed.text = $"{_viewerSpeed:0}x";
            }
        }

        private void RefreshViewer2DFrame()
        {
            if (_matchViewer2D == null || _activeMatchResult == null || _activeMapIndex >= _activeMatchResult.Maps.Count) return;

            MapMatchResult mapRes = _activeMatchResult.Maps[_activeMapIndex];
            if (_viewerRoundIndex < 0 || _viewerRoundIndex >= mapRes.Rounds.Count) return;

            RoundRecord round = mapRes.Rounds[_viewerRoundIndex];
            MapGraph graph = MapGraphCatalog.GetMap(mapRes.MapId);

            string povId = null;
            if (_dropViewerPov != null && _dropViewerPov.index > 0 && _dropViewerPov.index - 1 < mapRes.PlayerStats.Count)
            {
                povId = mapRes.PlayerStats[_dropViewerPov.index - 1].PlayerId;
            }

            int remaining = Mathf.Max(0, 115 - Mathf.RoundToInt(_viewerClockSeconds));
            _viewerRoundTimerLabel.text = $"R{round.RoundNumber} ({round.TeamASide})  |  {remaining / 60}:{remaining % 60:D2}";
            _viewerEconomyLabel.text = $"{_activeMatchResult.TeamAName}: {round.TeamABuy} (${round.TeamAStartMoney:N0}) vs {_activeMatchResult.TeamBName}: {round.TeamBBuy} (${round.TeamBStartMoney:N0})";

            _matchViewer2D.SetFrame(graph, round, mapRes.PlayerStats, _activeMatchResult.TeamAId, _viewerClockSeconds, povId);
        }

        private void SelectMatchMap(int mapIndex)
        {
            if (_activeMatchResult == null || mapIndex < 0 || mapIndex >= _activeMatchResult.Maps.Count) return;
            _activeMapIndex = mapIndex;
            _liveRevealedRounds = _liveModeActive ? 1 : _activeMatchResult.Maps[mapIndex].Rounds.Count;
            RenderActiveMatch();
        }

        private void AdvanceLiveCommentaryRound()
        {
            if (_activeMatchResult == null || _activeMapIndex >= _activeMatchResult.Maps.Count) return;
            MapMatchResult map = _activeMatchResult.Maps[_activeMapIndex];
            if (_liveRevealedRounds < map.Rounds.Count)
            {
                _liveRevealedRounds++;
                RenderActiveMatch();
            }
            else
            {
                StopLiveTimer();
            }
        }

        private void ToggleLiveAutoPlay()
        {
            if (!_liveModeActive) return;
            _liveAutoPlaying = !_liveAutoPlaying;
            if (_liveAutoPlaying) StartLiveTimer();
            else StopLiveTimer();
        }

        private void FinishLiveCommentaryMap()
        {
            if (_activeMatchResult == null || _activeMapIndex >= _activeMatchResult.Maps.Count) return;
            StopLiveTimer();
            _liveModeActive = false;
            _liveRevealedRounds = _activeMatchResult.Maps[_activeMapIndex].Rounds.Count;
            RenderActiveMatch();
        }

        private void StartLiveTimer()
        {
            StopLiveTimer();
            if (_matchCommentaryScroll == null) return;
            _liveTimerItem = _matchCommentaryScroll.schedule.Execute(() =>
            {
                if (_liveAutoPlaying)
                {
                    AdvanceLiveCommentaryRound();
                }
            }).Every(700);
        }

        private void StopLiveTimer()
        {
            _liveAutoPlaying = false;
            _liveTimerItem?.Pause();
            _liveTimerItem = null;
        }

        private void RenderActiveMatch()
        {
            if (_activeMatchResult == null || _activeMatchResult.Maps.Count == 0) return;

            MapMatchResult map = _activeMatchResult.Maps[Mathf.Clamp(_activeMapIndex, 0, _activeMatchResult.Maps.Count - 1)];
            int visibleRounds = _liveModeActive ? Mathf.Clamp(_liveRevealedRounds, 1, map.Rounds.Count) : map.Rounds.Count;

            int shownA = 0;
            int shownB = 0;
            for (int i = 0; i < visibleRounds; i++)
            {
                if (string.Equals(map.Rounds[i].WinnerTeamId, _activeMatchResult.TeamAId, StringComparison.Ordinal)) shownA++;
                else shownB++;
            }

            string seriesLine = $"{_activeMatchResult.TeamAName} [{_activeMatchResult.TeamAMapsWon}:{_activeMatchResult.TeamBMapsWon}] {_activeMatchResult.TeamBName}";
            _matchHeaderScore.text = $"{seriesLine}   •   {map.MapDisplayName} ({shownA}:{shownB})  [MR{_activeMatchResult.RoundsPerHalf}]";

            if (_liveModeActive && visibleRounds < map.Rounds.Count)
            {
                _matchLiveControls.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _matchLiveControls.AddToClassList("csm-hidden");
            }

            // Map Tabs
            _matchMapTabsRow.Clear();
            for (int i = 0; i < _activeMatchResult.Maps.Count; i++)
            {
                int capturedIdx = i;
                MapMatchResult m = _activeMatchResult.Maps[i];
                var tab = new Button(() => SelectMatchMap(capturedIdx))
                {
                    text = $"Map {i + 1}: {m.MapDisplayName} ({m.TeamAScore}:{m.TeamBScore})"
                };
                tab.AddToClassList("csm-button");
                if (i == _activeMapIndex) tab.AddToClassList("csm-button--primary");
                _matchMapTabsRow.Add(tab);
            }

            // Rounds Strip
            _matchRoundsScroll.Clear();
            for (int i = 0; i < visibleRounds; i++)
            {
                RoundRecord r = map.Rounds[i];
                bool aWon = string.Equals(r.WinnerTeamId, _activeMatchResult.TeamAId, StringComparison.Ordinal);
                string winnerTag = aWon ? _activeMatchResult.TeamAName : _activeMatchResult.TeamBName;
                var rLbl = new Label($"R{r.RoundNumber}: {winnerTag} ({r.WinnerSide}, {r.EndReason})  |  Buys: {r.TeamABuy} vs {r.TeamBBuy}");
                rLbl.AddToClassList("csm-label-muted");
                rLbl.style.marginBottom = 2;
                _matchRoundsScroll.Add(rLbl);
            }

            // Scoreboard (shown once map ends or live progress)
            _matchScoreboardScroll.Clear();
            for (int i = 0; i < map.PlayerStats.Count; i++)
            {
                PlayerMatchStats st = map.PlayerStats[i];
                var row = new VisualElement();
                row.AddToClassList("csm-table-row");
                row.Add(new Label(st.PlayerNickname) { style = { width = 145, unityFontStyleAndWeight = FontStyle.Bold } });
                row.Add(new Label(st.AssignedRole) { style = { width = 85 } });
                row.Add(new Label($"{st.Kills}-{st.Deaths}") { style = { width = 65 } });
                row.Add(new Label($"{st.Assists}") { style = { width = 35 } });
                row.Add(new Label($"{st.Adr:F0}") { style = { width = 55 } });
                row.Add(new Label($"{st.KastPercent:F0}%") { style = { width = 55 } });
                row.Add(new Label($"{st.Rating:F2}") { style = { width = 55, color = new StyleColor(st.Rating >= 1.10f ? new Color(0.13f, 0.77f, 0.37f) : new Color(0.94f, 0.96f, 0.99f)) } });
                _matchScoreboardScroll.Add(row);
            }

            // Live Text Commentary
            _matchCommentaryScroll.Clear();
            List<CommentaryLine> lines = LiveCommentaryGenerator.BuildMapCommentary(map);
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                CommentaryLine line = lines[i];
                if (line.RoundNumber > visibleRounds) continue;

                var lbl = new Label($"{line.TimestampLabel}  {line.Text}");
                lbl.style.whiteSpace = WhiteSpace.Normal;
                lbl.style.marginBottom = 4;
                if (line.IsHighlight)
                {
                    lbl.style.color = new StyleColor(new Color(0.98f, 0.75f, 0.15f));
                }
                else
                {
                    lbl.AddToClassList("csm-label-muted");
                }
                _matchCommentaryScroll.Add(lbl);
            }
        }

        private void RenderRecentMatchesInCommentary(CampaignSession session)
        {
            _matchCommentaryScroll.Clear();
            List<MatchSummaryRecord> recent = session.State.RecentMatches;
            if (recent == null || recent.Count == 0)
            {
                _matchCommentaryScroll.Add(new Label("Пока не сыграно ни одного матча."));
                return;
            }

            for (int i = 0; i < recent.Count; i++)
            {
                MatchSummaryRecord rec = recent[i];
                var card = new Label($"[{rec.DateIso}] {rec.TeamAName} {rec.TeamAMapsWon}:{rec.TeamBMapsWon} {rec.TeamBName}\n{rec.MapScoresSummary}  |  MVP: {rec.MvpPlayerNickname} ({rec.MvpRating:F2})");
                card.AddToClassList("csm-card");
                card.style.whiteSpace = WhiteSpace.Normal;
                _matchCommentaryScroll.Add(card);
            }
        }
    }
}
