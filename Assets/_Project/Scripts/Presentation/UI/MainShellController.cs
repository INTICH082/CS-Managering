using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Simulation;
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
        private Label _rankingsHeader;
        private ScrollView _rankingsScroll;
        private ScrollView _fullNewsScroll;
        private TextField _inputSaveSlotName;
        private ScrollView _campaignSavesScroll;
        private Label _modulePreviewTitle;
        private Label _modulePreviewBody;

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
            _views["SaveLoad"] = root.Q<VisualElement>("ViewSaveLoad");
            _views["ModulePreview"] = root.Q<VisualElement>("ViewModulePreview");

            BindNav(root, "NavDashboard", "Dashboard");
            BindNav(root, "NavCalendar", "Calendar");
            BindNav(root, "NavOrganization", "Organization");
            BindNav(root, "NavCompetitions", "Competitions");
            BindNav(root, "NavNews", "News");
            BindNav(root, "NavSaveLoad", "SaveLoad");

            BindUpcomingNav(root, "NavSquad", "Squad & Player Profiles", "Этап 2: 13 игровых + 8 психологических статов, 6 ролей, развитие, старение, усталость и мораль.");
            BindUpcomingNav(root, "NavTransfers", "Transfer Market & Scouting", "Этап 4: покупка/продажа/аренда, выкупы, переговоры с агентами, скаутинг с туманом войны.");
            BindUpcomingNav(root, "NavTraining", "Training Planner", "Этап 4: календарное расписание тренировок (10 типов), буткемпы и восстановление.");
            BindUpcomingNav(root, "NavTactics", "Tactical Editor", "Этапы 4 и 8: выходы на точки, ротации, ретейки и правила экономики (Pistol/Force/Eco/Save).");
            BindUpcomingNav(root, "NavMatches", "Match Engine & Viewer", "Этапы 3 и 8: пораундовая симуляция (MR15/MR12), Instant, Live Text Commentary и 2D Match Viewer.");
            BindUpcomingNav(root, "NavFinance", "Finance & Academy", "Этап 7: бюджет, спонсоры с KPI, инфраструктура и молодёжная академия.");
            BindUpcomingNav(root, "NavSocial", "Social Media & PR", "Этап 7: посты, анонсы трансферов, интервью, реакции фанатов и рост аудитории.");
            BindUpcomingNav(root, "NavStaff", "Staff Management", "Этап 4: 8 специализаций (Head Coach, Scout, Analyst, Psychologist, PR и др.).");
            BindUpcomingNav(root, "NavAnalytics", "Analytics Center", "Этап 8: HLTV/VRS тренды, статистика карт T/CT, сравнение игроков и отчёты.");

            _dashEraSummary = root.Q<Label>("DashEraSummary");
            _dashMapPool = root.Q<Label>("DashMapPool");
            _dashUpcomingScroll = root.Q<ScrollView>("DashUpcomingScroll");
            _dashNewsScroll = root.Q<ScrollView>("DashNewsScroll");

            _inputTargetDate = root.Q<TextField>("InputTargetDate");
            root.Q<Button>("BtnJumpToDate").clicked += OnJumpToDateClicked;
            _calendarEventsScroll = root.Q<ScrollView>("CalendarEventsScroll");
            _calendarMilestonesScroll = root.Q<ScrollView>("CalendarMilestonesScroll");

            _orgDetailsText = root.Q<Label>("OrgDetailsText");
            _rankingsHeader = root.Q<Label>("RankingsHeader");
            _rankingsScroll = root.Q<ScrollView>("RankingsScroll");
            _fullNewsScroll = root.Q<ScrollView>("FullNewsScroll");

            _inputSaveSlotName = root.Q<TextField>("InputSaveSlotName");
            root.Q<Button>("BtnSaveCustomSlot").clicked += OnSaveCustomSlotClicked;
            _campaignSavesScroll = root.Q<ScrollView>("CampaignSavesScroll");

            _modulePreviewTitle = root.Q<Label>("ModulePreviewTitle");
            _modulePreviewBody = root.Q<Label>("ModulePreviewBody");
        }

        private void BindNav(VisualElement root, string buttonName, string viewKey)
        {
            Button btn = root.Q<Button>(buttonName);
            _navButtons[viewKey] = btn;
            btn.clicked += () => SwitchView(viewKey);
        }

        private void BindUpcomingNav(VisualElement root, string buttonName, string moduleTitle, string description)
        {
            Button btn = root.Q<Button>(buttonName);
            _navButtons[buttonName] = btn;
            btn.clicked += () =>
            {
                _modulePreviewTitle.text = moduleTitle.ToUpperInvariant();
                _modulePreviewBody.text = description;
                SwitchView("ModulePreview", buttonName);
            };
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
                    $"Команд в структуре: {playerOrg.TeamIds.Count}";
            }

            _topDateLabel.text = $"{session.CurrentDate} ({session.CurrentDate.DayOfWeek.ToString().Substring(0, 3)})";
            _topRulesetBadge.text = $"MR{rules.RoundsPerHalf} | {(rules.IsCs2Engine ? "CS2" : "CS:GO")} | {(rules.HasVrsRanking ? "VRS+HLTV" : "HLTV")}";

            _dashEraSummary.text =
                $"Эпоха: {rules.EraName}\n" +
                $"Формат матчей: MR{rules.RoundsPerHalf} (победа на {rules.RoundsToWinRegulation}, OT MR{rules.OvertimeRoundsPerHalf})\n" +
                $"Major-система: {(rules.HasMajorSystem ? "Активна" : "Ещё не введена")}\n" +
                $"Рейтинг VRS: {(rules.HasVrsRanking ? "Активен" : "Ожидается в 2025")}\n" +
                $"Активных команд в мире: {session.State.Teams.Count}";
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

            // World Rankings Table
            _rankingsHeader.text = $"МИРОВОЙ РЕЙТИНГ КОМАНД ({session.State.Teams.Count} команд)";
            _rankingsScroll.Clear();
            var sortedTeams = new List<Team>(session.State.Teams);
            sortedTeams.Sort((a, b) =>
            {
                double scoreA = rules.HasVrsRanking ? a.VrsPoints : a.HltvPoints;
                double scoreB = rules.HasVrsRanking ? b.VrsPoints : b.HltvPoints;
                return scoreB.CompareTo(scoreA);
            });

            int displayLimit = Mathf.Min(100, sortedTeams.Count);
            for (int i = 0; i < displayLimit; i++)
            {
                Team t = sortedTeams[i];
                var row = new VisualElement();
                row.AddToClassList("csm-table-row");
                row.Add(new Label($"#{i + 1}") { style = { width = 45 } });
                row.Add(new Label($"{t.Name} [{t.Tag}]") { style = { width = 220 } });
                row.Add(new Label(t.InspiredBy) { style = { width = 220, color = new StyleColor(new Color(0.61f, 0.65f, 0.71f)) } });
                row.Add(new Label(t.Region.ToString()) { style = { width = 110 } });
                row.Add(new Label($"{t.HltvPoints:F0}") { style = { width = 90 } });
                row.Add(new Label(rules.HasVrsRanking ? $"{t.VrsPoints:F0}" : "—") { style = { width = 90 } });
                _rankingsScroll.Add(row);
            }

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
    }
}
