using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Persistence;
using CSManager.Domain.Common;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Timeline;
using CSManager.Domain.World;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for the Main Menu Landing Screen, New Career Wizard (with live Roster Preview), and Load Career Screen.
    /// </summary>
    public sealed class MainMenuPresenter
    {
        private static readonly (string Name, BrandColors Colors)[] ColorPalettes =
        {
            ("Amber Gold", new BrandColors("#F59E0B", "#151C26", "#F0F6FC")),
            ("Electric Blue", new BrandColors("#3B82F6", "#0F172A", "#F8FAFC")),
            ("Crimson Strike", new BrandColors("#EF4444", "#18181B", "#FFFFFF")),
            ("Emerald Pulse", new BrandColors("#10B981", "#064E3B", "#ECFDF5")),
            ("Royal Violet", new BrandColors("#8B5CF6", "#1E1B4B", "#FFFFFF"))
        };

        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onToggleLanguage;
        private readonly Action _onOpenSettings;

        // Top Header & Sub-screens
        private Label _appTitle;
        private Label _appSubtitle;
        private Label _menuStatusLabel;
        private Button _btnMenuSettings;
        private Button _btnLangToggle;

        private VisualElement _panelHome;
        private VisualElement _panelNewCareer;
        private VisualElement _panelLoad;

        // Home Landing Screen
        private Button _btnHomeContinue;
        private Label _homeContinueSubLabel;
        private Button _btnHomeNewCareer;
        private Button _btnHomeLoadCareer;
        private Button _btnHomeSettings;
        private Button _btnHomeExit;
        private Label _homeHeroTag;
        private Label _homeHeroTitle;
        private Label _homeHeroDesc;
        private Label _homeFeat1;
        private Label _homeFeat2;
        private Label _homeFeat3;

        // New Career Wizard
        private Button _btnNewCareerBack;
        private Button _btnStartCampaign;
        private Label _step1Title;
        private Label _step2Title;
        private ScrollView _eraListScroll;
        private Label _eraDetailsTitle;
        private Label _eraDetailsBody;
        private VisualElement _eraMapChipsRow;

        private Button _btnModeExisting;
        private Button _btnModeCreate;
        private VisualElement _panelModeExisting;
        private VisualElement _panelModeCreate;
        private TextField _inputCampaignName;
        private TextField _inputSeed;
        private Label _existingOrgCountLabel;
        private ScrollView _existingOrgScroll;

        private VisualElement _customClubPreviewCard;
        private ClubBadgeElement _customPreviewBadge;
        private Label _customPreviewName;
        private Label _customPreviewMeta;
        private TextField _inputCustomOrgName;
        private TextField _inputCustomOrgTag;
        private TextField _inputCustomCountry;
        private DropdownField _dropCustomRegion;
        private DropdownField _dropCustomDifficulty;
        private DropdownField _dropCustomPalette;
        private DropdownField _dropCustomLogo;

        // Column 3: Live Club & Roster Preview
        private Label _menuPreviewTitle;
        private VisualElement _menuClubPreviewHost;
        private Label _menuRosterPreviewTitle;
        private ScrollView _menuRosterPreviewScroll;

        // Load Career Screen
        private Button _btnLoadBack;
        private Label _step3Title;
        private ScrollView _menuSavesScroll;
        private Button _btnRefreshSaves;

        private IReadOnlyList<EraPreset> _eraPresets;
        private int _selectedEraIndex;
        private CareerStartMode _selectedMode = CareerStartMode.ExistingOrganization;
        private string _selectedExistingOrgId;
        private string _latestSaveId;

        private readonly List<Button> _eraButtons = new List<Button>();
        private readonly Dictionary<string, Button> _existingOrgButtons = new Dictionary<string, Button>(StringComparer.Ordinal);

        public MainMenuPresenter(
            CampaignServiceHost host,
            UiOverlayService overlay,
            Action onToggleLanguage,
            Action onOpenSettings)
        {
            _host = host;
            _overlay = overlay;
            _onToggleLanguage = onToggleLanguage;
            _onOpenSettings = onOpenSettings;
        }

        public void Bind(VisualElement root)
        {
            VisualElement backdropHost = root.Q<VisualElement>("MenuBackdropHost");
            if (backdropHost != null)
            {
                backdropHost.Clear();
                backdropHost.Add(new MenuBackdropElement());
            }

            _appTitle = root.Q<Label>("MenuAppTitle");
            _appSubtitle = root.Q<Label>("MenuAppSubtitle");
            _menuStatusLabel = root.Q<Label>("MenuStatusLabel");
            _btnMenuSettings = root.Q<Button>("BtnMenuSettings");
            _btnLangToggle = root.Q<Button>("BtnMenuLangToggle");

            _panelHome = root.Q<VisualElement>("PanelMenuHome");
            _panelNewCareer = root.Q<VisualElement>("PanelMenuNewCareer");
            _panelLoad = root.Q<VisualElement>("PanelMenuLoad");

            _btnHomeContinue = root.Q<Button>("BtnHomeContinue");
            _homeContinueSubLabel = root.Q<Label>("HomeContinueSubLabel");
            _btnHomeNewCareer = root.Q<Button>("BtnHomeNewCareer");
            _btnHomeLoadCareer = root.Q<Button>("BtnHomeLoadCareer");
            _btnHomeSettings = root.Q<Button>("BtnHomeSettings");
            _btnHomeExit = root.Q<Button>("BtnHomeExit");
            _homeHeroTag = root.Q<Label>("HomeHeroTag");
            _homeHeroTitle = root.Q<Label>("HomeHeroTitle");
            _homeHeroDesc = root.Q<Label>("HomeHeroDesc");
            _homeFeat1 = root.Q<Label>("HomeFeat1");
            _homeFeat2 = root.Q<Label>("HomeFeat2");
            _homeFeat3 = root.Q<Label>("HomeFeat3");

            _btnNewCareerBack = root.Q<Button>("BtnNewCareerBack");
            _btnStartCampaign = root.Q<Button>("BtnStartCampaign");
            _step1Title = root.Q<Label>("MenuStep1Title");
            _step2Title = root.Q<Label>("MenuStep2Title");
            _step3Title = root.Q<Label>("MenuStep3Title");

            UiFonts.ApplyDisplay(_appTitle, bold: true);
            UiFonts.ApplyDisplay(_homeHeroTitle, bold: true);
            UiFonts.ApplyDisplay(_step1Title, bold: true);
            UiFonts.ApplyDisplay(_step2Title, bold: true);
            UiFonts.ApplyDisplay(_step3Title, bold: true);

            _eraListScroll = root.Q<ScrollView>("EraListScroll");
            _eraDetailsTitle = root.Q<Label>("EraDetailsTitle");
            _eraDetailsBody = root.Q<Label>("EraDetailsBody");
            _eraMapChipsRow = root.Q<VisualElement>("EraMapChipsRow");

            _btnModeExisting = root.Q<Button>("BtnModeExisting");
            _btnModeCreate = root.Q<Button>("BtnModeCreate");
            _panelModeExisting = root.Q<VisualElement>("PanelModeExisting");
            _panelModeCreate = root.Q<VisualElement>("PanelModeCreate");
            _inputCampaignName = root.Q<TextField>("InputCampaignName");
            _inputSeed = root.Q<TextField>("InputSeed");
            _existingOrgCountLabel = root.Q<Label>("ExistingOrgCountLabel");
            _existingOrgScroll = root.Q<ScrollView>("ExistingOrgScroll");

            _customClubPreviewCard = root.Q<VisualElement>("CustomClubPreviewCard");
            _inputCustomOrgName = root.Q<TextField>("InputCustomOrgName");
            _inputCustomOrgTag = root.Q<TextField>("InputCustomOrgTag");
            _inputCustomCountry = root.Q<TextField>("InputCustomCountry");
            _dropCustomRegion = root.Q<DropdownField>("DropCustomRegion");
            _dropCustomDifficulty = root.Q<DropdownField>("DropCustomDifficulty");
            _dropCustomPalette = root.Q<DropdownField>("DropCustomPalette");
            _dropCustomLogo = root.Q<DropdownField>("DropCustomLogo");

            _menuPreviewTitle = root.Q<Label>("MenuPreviewTitle");
            _menuClubPreviewHost = root.Q<VisualElement>("MenuClubPreviewHost");
            _menuRosterPreviewTitle = root.Q<Label>("MenuRosterPreviewTitle");
            _menuRosterPreviewScroll = root.Q<ScrollView>("MenuRosterPreviewScroll");
            UiFonts.ApplyDisplay(_menuPreviewTitle, bold: true);

            _btnLoadBack = root.Q<Button>("BtnLoadBack");
            _menuSavesScroll = root.Q<ScrollView>("MenuSavesScroll");
            _btnRefreshSaves = root.Q<Button>("BtnRefreshSaves");

            BuildCustomPreviewCard();

            _eraPresets = HistoricalTimelineCatalog.GetStartEraPresets();
            _btnLangToggle.clicked += () => _onToggleLanguage?.Invoke();
            _btnMenuSettings.clicked += () => _onOpenSettings?.Invoke();

            _btnHomeContinue.clicked += () =>
            {
                if (!string.IsNullOrEmpty(_latestSaveId))
                {
                    _host.LoadFromSlot(_latestSaveId);
                }
            };
            _btnHomeNewCareer.clicked += ShowNewCareer;
            _btnHomeLoadCareer.clicked += ShowLoadCareer;
            _btnHomeSettings.clicked += () => _onOpenSettings?.Invoke();
            _btnHomeExit.clicked += OnExitClicked;

            _btnNewCareerBack.clicked += ShowHome;
            _btnLoadBack.clicked += ShowHome;

            _btnModeExisting.clicked += () => SetStartMode(CareerStartMode.ExistingOrganization);
            _btnModeCreate.clicked += () => SetStartMode(CareerStartMode.CreateYourOrganization);
            _btnStartCampaign.clicked += OnStartCampaignClicked;
            _btnRefreshSaves.clicked += RefreshSaves;

            _dropCustomRegion.choices = new List<string>(Enum.GetNames(typeof(EsportsRegion)));
            _dropCustomRegion.index = 0;

            _dropCustomDifficulty.choices = new List<string>(Enum.GetNames(typeof(StartDifficulty)));
            _dropCustomDifficulty.index = 0;

            var paletteNames = new List<string>();
            for (int i = 0; i < ColorPalettes.Length; i++) paletteNames.Add(ColorPalettes[i].Name);
            _dropCustomPalette.choices = paletteNames;
            _dropCustomPalette.index = 0;

            _dropCustomLogo.choices = new List<string> { "Shield", "Hexagon", "Crest", "Chevron", "Diamond", "Crown" };
            _dropCustomLogo.index = 0;

            _inputCustomOrgName.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });
            _inputCustomOrgTag.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });
            _inputCustomCountry.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });
            _dropCustomRegion.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });
            _dropCustomDifficulty.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });
            _dropCustomPalette.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });
            _dropCustomLogo.RegisterValueChangedCallback(_ => { UpdateCustomPreview(); UpdateClubAndRosterPreview(); });

            _overlay.BindTooltip(_btnMenuSettings, "tt.settings", titleKeyOrText: "set.title");
            _overlay.BindTooltip(_btnHomeSettings, "tt.settings", titleKeyOrText: "set.title");

            SelectEra(0);
            SetStartMode(CareerStartMode.ExistingOrganization);
            ApplyLocalization();
            ShowHome();
        }

        public void ResetToHome()
        {
            RefreshSaves();
            ShowHome();
        }

        private void ShowHome()
        {
            _panelHome.RemoveFromClassList("csm-hidden");
            _panelNewCareer.AddToClassList("csm-hidden");
            _panelLoad.AddToClassList("csm-hidden");
            RefreshHomeContinueState();
        }

        private void ShowNewCareer()
        {
            _panelHome.AddToClassList("csm-hidden");
            _panelNewCareer.RemoveFromClassList("csm-hidden");
            _panelLoad.AddToClassList("csm-hidden");
            UpdateClubAndRosterPreview();
        }

        private void ShowLoadCareer()
        {
            _panelHome.AddToClassList("csm-hidden");
            _panelNewCareer.AddToClassList("csm-hidden");
            _panelLoad.RemoveFromClassList("csm-hidden");
            RefreshSaves();
        }

        public void ApplyLocalization()
        {
            if (_appTitle == null) return;
            _appTitle.text = Loc.Get("app.title");
            _appSubtitle.text = Loc.Get("app.subtitle");
            _menuStatusLabel.text = Loc.Get("menu.status_ready");
            _btnMenuSettings.text = Loc.Get("top.settings");
            _btnLangToggle.text = Loc.LanguageCode;

            _btnHomeContinue.text = Loc.Get("menu.continue");
            _btnHomeNewCareer.text = Loc.Get("menu.new_career");
            _btnHomeLoadCareer.text = Loc.Get("menu.load_career");
            _btnHomeSettings.text = Loc.Get("menu.settings");
            _btnHomeExit.text = Loc.Get("menu.exit");
            _homeHeroTag.text = Loc.Get("menu.hero_tag");
            _homeHeroTitle.text = Loc.Get("app.title");
            _homeHeroDesc.text = Loc.Get("menu.hero_desc");
            _homeFeat1.text = Loc.Get("menu.feat_1");
            _homeFeat2.text = Loc.Get("menu.feat_2");
            _homeFeat3.text = Loc.Get("menu.feat_3");

            _btnNewCareerBack.text = Loc.Get("menu.back");
            _btnLoadBack.text = Loc.Get("menu.back");

            _step1Title.text = Loc.Get("menu.step1_era");
            _step2Title.text = Loc.Get("menu.step2_org");
            _step3Title.text = Loc.Get("menu.step3_saves");
            _menuPreviewTitle.text = Loc.Get("menu.preview_title");
            _menuRosterPreviewTitle.text = Loc.Get("menu.preview_roster");

            _btnModeExisting.text = Loc.Get("menu.mode_existing");
            _btnModeCreate.text = Loc.Get("menu.mode_create");
            _inputCampaignName.label = Loc.Get("menu.campaign_name");
            _inputSeed.label = Loc.Get("menu.world_seed");

            _inputCustomOrgName.label = Loc.Get("menu.org_name");
            _inputCustomOrgTag.label = Loc.Get("menu.org_tag");
            _inputCustomCountry.label = Loc.Get("menu.org_country");
            _dropCustomRegion.label = Loc.Get("menu.org_region");
            _dropCustomDifficulty.label = Loc.Get("menu.org_difficulty");
            _dropCustomPalette.label = Loc.Get("menu.org_palette");
            _dropCustomLogo.label = Loc.Get("menu.org_logo");

            _btnStartCampaign.text = Loc.Get("menu.start_career");
            _btnRefreshSaves.text = Loc.Get("menu.refresh_saves");

            SelectEra(_selectedEraIndex);
            UpdateCustomPreview();
            UpdateClubAndRosterPreview();
            RefreshSaves();
        }

        public void SetStatus(string msg)
        {
            if (_menuStatusLabel != null && !string.IsNullOrEmpty(msg))
            {
                _menuStatusLabel.text = msg;
            }
        }

        public void RefreshSaves()
        {
            PopulateSaveScroll(_menuSavesScroll, _host, _overlay, RefreshSaves);
            RefreshHomeContinueState();
        }

        private void RefreshHomeContinueState()
        {
            if (_btnHomeContinue == null || _host == null) return;
            IReadOnlyList<SaveSlotSummary> slots = _host.ListSaveSlots();
            if (slots.Count > 0)
            {
                SaveSlotSummary latest = slots[0];
                _latestSaveId = latest.SaveId;
                _btnHomeContinue.SetEnabled(true);
                _homeContinueSubLabel.text = Loc.Format("menu.last_save", latest.CampaignName, latest.GameDateIso);
            }
            else
            {
                _latestSaveId = null;
                _btnHomeContinue.SetEnabled(false);
                _homeContinueSubLabel.text = Loc.Get("menu.continue_none");
            }
        }

        private void OnExitClicked()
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
        }

        public static void PopulateSaveScroll(ScrollView scroll, CampaignServiceHost host, UiOverlayService overlay, Action onDeleted)
        {
            if (scroll == null || host == null) return;
            scroll.Clear();

            IReadOnlyList<SaveSlotSummary> slots = host.ListSaveSlots();
            if (slots.Count == 0)
            {
                var empty = new Label(Loc.Get("menu.no_saves"));
                empty.AddToClassList("csm-label-muted");
                empty.style.paddingTop = 12;
                scroll.Add(empty);
                return;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                SaveSlotSummary slot = slots[i];
                string capturedId = slot.SaveId;

                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList(slot.IsAutoSave ? "csm-card--ct-left" : "csm-card--accent-left");

                var topRow = new VisualElement();
                topRow.AddToClassList("csm-row");
                topRow.AddToClassList("csm-space-between");

                var titleLbl = new Label(slot.CampaignName);
                titleLbl.AddToClassList("csm-label-bold");

                var tagBadge = new Label(slot.IsAutoSave ? "AUTO" : slot.SaveId);
                tagBadge.AddToClassList("csm-badge");
                if (!slot.IsAutoSave) tagBadge.AddToClassList("csm-badge--accent");
                tagBadge.style.marginRight = 0;

                topRow.Add(titleLbl);
                topRow.Add(tagBadge);
                card.Add(topRow);

                var metaLbl = new Label($"{slot.GameDateIso}  ·  v{slot.SchemaVersion}");
                metaLbl.AddToClassList("csm-label-dim");
                metaLbl.style.marginTop = 3;
                metaLbl.style.marginBottom = 8;
                UiFonts.ApplyMono(metaLbl);
                card.Add(metaLbl);

                var actions = new VisualElement();
                actions.AddToClassList("csm-row");

                var btnLoad = new Button(() => host.LoadFromSlot(capturedId)) { text = Loc.Get("common.load") };
                btnLoad.AddToClassList("csm-button");
                btnLoad.AddToClassList("csm-button--sm");
                btnLoad.AddToClassList("csm-button--primary");

                var btnDel = new Button(() =>
                {
                    overlay.ShowConfirm(
                        Loc.Get("modal.delete_save_title"),
                        Loc.Format("modal.delete_save_msg", capturedId),
                        () =>
                        {
                            host.DeleteSaveSlot(capturedId);
                            onDeleted?.Invoke();
                        },
                        isDanger: true,
                        confirmLabel: Loc.Get("common.delete"));
                }) { text = Loc.Get("common.delete") };
                btnDel.AddToClassList("csm-button");
                btnDel.AddToClassList("csm-button--sm");
                btnDel.AddToClassList("csm-button--danger");
                btnDel.style.marginRight = 0;

                actions.Add(btnLoad);
                actions.Add(btnDel);
                card.Add(actions);
                scroll.Add(card);
            }
        }

        private void BuildCustomPreviewCard()
        {
            _customClubPreviewCard.Clear();
            _customPreviewBadge = new ClubBadgeElement(46f);
            _customPreviewBadge.style.marginRight = 12;

            var infoCol = new VisualElement();
            infoCol.AddToClassList("csm-grow");
            _customPreviewName = new Label("Vanguard Five [V5]");
            _customPreviewName.AddToClassList("csm-label-bold");
            UiFonts.ApplyDisplay(_customPreviewName, bold: true);

            _customPreviewMeta = new Label("Europe (RU) · Grassroots");
            _customPreviewMeta.AddToClassList("csm-label-muted");

            infoCol.Add(_customPreviewName);
            infoCol.Add(_customPreviewMeta);

            _customClubPreviewCard.Add(_customPreviewBadge);
            _customClubPreviewCard.Add(infoCol);
        }

        private void UpdateCustomPreview()
        {
            if (_customPreviewBadge == null) return;
            string orgName = string.IsNullOrWhiteSpace(_inputCustomOrgName.value) ? "Vanguard Five" : _inputCustomOrgName.value.Trim();
            string tag = string.IsNullOrWhiteSpace(_inputCustomOrgTag.value) ? "V5" : _inputCustomOrgTag.value.Trim().ToUpperInvariant();
            string country = string.IsNullOrWhiteSpace(_inputCustomCountry.value) ? "RU" : _inputCustomCountry.value.Trim().ToUpperInvariant();
            BrandColors colors = ColorPalettes[Mathf.Clamp(_dropCustomPalette.index, 0, ColorPalettes.Length - 1)].Colors;
            string logoId = ClubBadgeElement.LogoPresetIds[Mathf.Clamp(_dropCustomLogo.index, 0, ClubBadgeElement.LogoPresetIds.Length - 1)];

            _customPreviewBadge.SetClub(null, logoId, tag, colors);
            _customPreviewName.text = $"{orgName} [{tag}]";
            _customPreviewMeta.text = $"{(EsportsRegion)_dropCustomRegion.index} ({country}) · {(StartDifficulty)_dropCustomDifficulty.index}";
        }

        private void RebuildEraList()
        {
            if (_eraButtons.Count == _eraPresets.Count)
            {
                for (int i = 0; i < _eraButtons.Count; i++)
                {
                    if (i == _selectedEraIndex) _eraButtons[i].AddToClassList("csm-card--selected");
                    else _eraButtons[i].RemoveFromClassList("csm-card--selected");
                }
                return;
            }

            _eraListScroll.Clear();
            _eraButtons.Clear();
            for (int i = 0; i < _eraPresets.Count; i++)
            {
                int index = i;
                EraPreset preset = _eraPresets[i];

                var card = new Button(() => SelectEra(index));
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--interactive");
                if (i == _selectedEraIndex) card.AddToClassList("csm-card--selected");
                card.style.flexDirection = FlexDirection.Row;
                card.style.justifyContent = Justify.SpaceBetween;
                card.style.alignItems = Align.Center;

                var left = new VisualElement();
                var nameLbl = new Label(preset.DisplayName);
                nameLbl.AddToClassList("csm-label-bold");
                var dateLbl = new Label(preset.StartDate.ToIsoString());
                dateLbl.AddToClassList("csm-label-dim");
                UiFonts.ApplyMono(dateLbl);
                left.Add(nameLbl);
                left.Add(dateLbl);

                bool isCs2 = preset.StartDate.Year >= 2023;
                var engineBadge = new Label(isCs2 ? "CS2 · MR12" : "CS:GO · MR15");
                engineBadge.AddToClassList("csm-badge");
                engineBadge.AddToClassList(isCs2 ? "csm-badge--accent" : "csm-badge--ct");
                engineBadge.style.marginRight = 0;

                card.Add(left);
                card.Add(engineBadge);
                _eraListScroll.Add(card);
                _eraButtons.Add(card);
            }
        }

        private void SelectEra(int index)
        {
            _selectedEraIndex = Mathf.Clamp(index, 0, _eraPresets.Count - 1);
            EraPreset preset = _eraPresets[_selectedEraIndex];
            _eraDetailsTitle.text = $"{preset.DisplayName} ({preset.StartDate})";

            var previewTimeline = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                preset.StartDate);

            EraRuleset r = previewTimeline.CurrentRuleset;
            string vrsText = r.HasVrsRanking ? Loc.Get("menu.vrs_active") : Loc.Get("menu.vrs_future");
            _eraDetailsBody.text =
                $"{preset.Summary}\n" +
                Loc.Format("menu.era_format", r.RoundsPerHalf, r.RoundsToWinRegulation, r.IsCs2Engine ? "CS2" : "CS:GO") + "\n" +
                Loc.Format("menu.era_world", r.TargetWorldTeamCount, vrsText);

            _eraMapChipsRow.Clear();
            for (int i = 0; i < r.ActiveMapPool.Count; i++)
            {
                var chip = new Label(r.ActiveMapPool[i].Replace("de_", "").ToUpperInvariant());
                chip.AddToClassList("csm-badge");
                chip.style.marginBottom = 4;
                UiFonts.ApplyMono(chip, bold: true);
                _eraMapChipsRow.Add(chip);
            }

            _inputSeed.value = (preset.StartDate.Year * 10000 + preset.StartDate.Month * 100 + preset.StartDate.Day).ToString();
            RebuildEraList();
            RebuildExistingOrgsForEra(preset.StartDate.Year);
            UpdateClubAndRosterPreview();
        }

        private void RebuildExistingOrgsForEra(int startYear)
        {
            _existingOrgScroll.Clear();
            _existingOrgButtons.Clear();

            IReadOnlyList<HistoricalOrgTemplate> templates = HistoricalOrgCatalog.GetAllTemplates();
            int count = 0;
            string firstAvailable = null;

            for (int i = 0; i < templates.Count; i++)
            {
                if (templates[i].ActiveFromYear <= startYear)
                {
                    count++;
                    if (firstAvailable == null) firstAvailable = templates[i].TemplateId;
                }
            }

            if (string.IsNullOrEmpty(_selectedExistingOrgId) || !IsTemplateAvailableInYear(templates, _selectedExistingOrgId, startYear))
            {
                _selectedExistingOrgId = firstAvailable;
            }

            for (int i = 0; i < templates.Count; i++)
            {
                HistoricalOrgTemplate t = templates[i];
                if (t.ActiveFromYear > startYear) continue;

                string capturedId = t.TemplateId;
                var card = new Button(() =>
                {
                    _selectedExistingOrgId = capturedId;
                    UpdateExistingOrgSelectionHighlight();
                    UpdateClubAndRosterPreview();
                });
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--interactive");
                if (string.Equals(_selectedExistingOrgId, capturedId, StringComparison.Ordinal))
                {
                    card.AddToClassList("csm-card--selected");
                }
                card.style.flexDirection = FlexDirection.Row;
                card.style.alignItems = Align.Center;

                var badge = new ClubBadgeElement(38f);
                badge.SetClub(t.TemplateId, "logo_" + t.TemplateId, t.Tag, t.Colors);
                badge.style.marginRight = 10;

                var info = new VisualElement();
                info.AddToClassList("csm-grow");
                var nameRow = new VisualElement();
                nameRow.AddToClassList("csm-row");
                nameRow.AddToClassList("csm-space-between");

                var nameLbl = new Label($"{t.Name} [{t.Tag}]");
                nameLbl.AddToClassList("csm-label-bold");

                var tierBadge = new Label(t.Tier.ToString());
                tierBadge.AddToClassList("csm-badge");
                tierBadge.AddToClassList(t.Tier == TeamTier.Tier1 ? "csm-badge--accent" : "csm-badge--ct");
                tierBadge.style.marginRight = 0;

                nameRow.Add(nameLbl);
                nameRow.Add(tierBadge);

                var subLbl = new Label($"{t.Region} · {Loc.Get("common.prototype")}: {t.InspiredBy} · Rep {t.BaseReputation}");
                subLbl.AddToClassList("csm-label-muted");
                subLbl.style.fontSize = 11.5f;

                info.Add(nameRow);
                info.Add(subLbl);

                card.Add(badge);
                card.Add(info);
                _existingOrgScroll.Add(card);
                _existingOrgButtons[capturedId] = card;
            }

            _existingOrgCountLabel.text = Loc.Format("menu.available_orgs", startYear, count);
        }

        private void UpdateExistingOrgSelectionHighlight()
        {
            foreach (KeyValuePair<string, Button> pair in _existingOrgButtons)
            {
                if (string.Equals(pair.Key, _selectedExistingOrgId, StringComparison.Ordinal))
                    pair.Value.AddToClassList("csm-card--selected");
                else
                    pair.Value.RemoveFromClassList("csm-card--selected");
            }
        }

        private void UpdateClubAndRosterPreview()
        {
            if (_menuClubPreviewHost == null || _menuRosterPreviewScroll == null) return;
            _menuClubPreviewHost.Clear();
            _menuRosterPreviewScroll.Clear();

            EraPreset preset = _eraPresets[Mathf.Clamp(_selectedEraIndex, 0, _eraPresets.Count - 1)];
            int startYear = preset.StartDate.Year;

            var previewTimeline = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                preset.StartDate);
            float economyScale = previewTimeline.CurrentRuleset.EconomyScaleMultiplier;

            if (_selectedMode == CareerStartMode.CreateYourOrganization)
            {
                string orgName = string.IsNullOrWhiteSpace(_inputCustomOrgName.value) ? "Vanguard Five" : _inputCustomOrgName.value.Trim();
                string tag = string.IsNullOrWhiteSpace(_inputCustomOrgTag.value) ? "V5" : _inputCustomOrgTag.value.Trim().ToUpperInvariant();
                BrandColors colors = ColorPalettes[Mathf.Clamp(_dropCustomPalette.index, 0, ColorPalettes.Length - 1)].Colors;
                string logoId = ClubBadgeElement.LogoPresetIds[Mathf.Clamp(_dropCustomLogo.index, 0, ClubBadgeElement.LogoPresetIds.Length - 1)];
                StartDifficulty diff = (StartDifficulty)_dropCustomDifficulty.index;

                double baseBal = diff == StartDifficulty.TycoonInvestor ? 3_000_000 :
                    (diff == StartDifficulty.ProContender ? 1_200_000 :
                    (diff == StartDifficulty.Challenger ? 450_000 : 120_000));
                double startBudget = Math.Round(baseBal * economyScale, 0);
                int startRep = diff == StartDifficulty.TycoonInvestor ? 550 :
                    (diff == StartDifficulty.ProContender ? 420 :
                    (diff == StartDifficulty.Challenger ? 260 : 120));

                var topRow = new VisualElement();
                topRow.AddToClassList("csm-row");
                topRow.AddToClassList("csm-gap-sm");

                var badge = new ClubBadgeElement(50f);
                badge.SetClub(null, logoId, tag, colors);
                badge.style.marginRight = 12;

                var info = new VisualElement();
                var titleLbl = new Label($"{orgName} [{tag}]");
                titleLbl.AddToClassList("csm-title-md");
                titleLbl.style.marginBottom = 2;
                titleLbl.style.color = new StyleColor(new Color(0.95f, 0.96f, 0.98f));
                UiFonts.ApplyDisplay(titleLbl, bold: true);

                var metaLbl = new Label($"{(EsportsRegion)_dropCustomRegion.index} · {diff}");
                metaLbl.AddToClassList("csm-label-muted");

                info.Add(titleLbl);
                info.Add(metaLbl);
                topRow.Add(badge);
                topRow.Add(info);
                _menuClubPreviewHost.Add(topRow);

                var statsLbl = new Label($"{Loc.Get("menu.preview_budget")}: ~${startBudget:N0}   ·   {Loc.Get("menu.preview_rep")}: {startRep}");
                statsLbl.AddToClassList("csm-label-primary");
                UiFonts.ApplyMono(statsLbl);
                _menuClubPreviewHost.Add(statsLbl);

                var hint = new Label(Loc.Get("menu.preview_custom_hint"));
                hint.AddToClassList("csm-label-muted");
                hint.AddToClassList("csm-text-wrap");
                _menuRosterPreviewScroll.Add(hint);
                return;
            }

            IReadOnlyList<HistoricalOrgTemplate> orgs = HistoricalOrgCatalog.GetAllTemplates();
            HistoricalOrgTemplate selected = null;
            for (int i = 0; i < orgs.Count; i++)
            {
                if (string.Equals(orgs[i].TemplateId, _selectedExistingOrgId, StringComparison.Ordinal))
                {
                    selected = orgs[i];
                    break;
                }
            }
            if (selected == null) return;

            var headerRow = new VisualElement();
            headerRow.AddToClassList("csm-row");
            headerRow.AddToClassList("csm-gap-sm");

            var clubBadge = new ClubBadgeElement(50f);
            clubBadge.SetClub(selected.TemplateId, "logo_" + selected.TemplateId, selected.Tag, selected.Colors);
            clubBadge.style.marginRight = 12;

            var col = new VisualElement();
            col.AddToClassList("csm-grow");
            var orgTitle = new Label($"{selected.Name} [{selected.Tag}]");
            orgTitle.AddToClassList("csm-title-md");
            orgTitle.style.marginBottom = 2;
            orgTitle.style.color = new StyleColor(new Color(0.95f, 0.96f, 0.98f));
            UiFonts.ApplyDisplay(orgTitle, bold: true);

            var orgSub = new Label($"{selected.Region} ({selected.CountryCode}) · {Loc.Get("common.prototype")}: {selected.InspiredBy}");
            orgSub.AddToClassList("csm-label-muted");
            orgSub.AddToClassList("csm-text-wrap");

            col.Add(orgTitle);
            col.Add(orgSub);
            headerRow.Add(clubBadge);
            headerRow.Add(col);
            _menuClubPreviewHost.Add(headerRow);

            double eraBudget = Math.Round(selected.BaseBalance2025 * economyScale, 0);
            var metricsLbl = new Label(
                $"{Loc.Get("menu.preview_budget")}: ${eraBudget:N0}   ·   {Loc.Get("menu.preview_rep")}: {selected.BaseReputation}   ·   {selected.Tier}");
            metricsLbl.AddToClassList("csm-label-primary");
            metricsLbl.AddToClassList("csm-text-wrap");
            UiFonts.ApplyMono(metricsLbl);
            _menuClubPreviewHost.Add(metricsLbl);

            // Roster preview from HistoricalPlayerCatalog
            IReadOnlyList<HistoricalPlayerTemplate> players = HistoricalPlayerCatalog.GetAllTemplates();
            var matched = new List<HistoricalPlayerTemplate>();
            for (int i = 0; i < players.Count; i++)
            {
                HistoricalPlayerTemplate p = players[i];
                if (string.Equals(p.PreferredOrgTemplateId, selected.TemplateId, StringComparison.Ordinal) &&
                    p.DebutYear <= startYear)
                {
                    matched.Add(p);
                }
            }
            matched.Sort((a, b) => b.DebutYear.CompareTo(a.DebutYear));

            int shown = 0;
            for (int i = 0; i < matched.Count && shown < 6; i++)
            {
                HistoricalPlayerTemplate p = matched[i];
                shown++;

                var pCard = new VisualElement();
                pCard.AddToClassList("csm-card");
                pCard.style.flexDirection = FlexDirection.Row;
                pCard.style.justifyContent = Justify.SpaceBetween;
                pCard.style.alignItems = Align.Center;
                pCard.style.paddingTop = 7;
                pCard.style.paddingBottom = 7;

                var left = new VisualElement();
                var nickLbl = new Label($"{p.Nickname} ({p.FirstName} {p.LastName})");
                nickLbl.AddToClassList("csm-label-bold");
                var meta = new Label($"{p.Nationality} · {p.PrimaryRole} · {Loc.Get("common.prototype")}: {p.InspiredBy}");
                meta.AddToClassList("csm-label-dim");
                left.Add(nickLbl);
                left.Add(meta);

                var ovrBadge = new Label($"{p.PeakRating:F0}");
                ovrBadge.AddToClassList("csm-badge");
                ovrBadge.AddToClassList("csm-badge--accent");
                ovrBadge.style.marginRight = 0;
                UiFonts.ApplyMono(ovrBadge, bold: true);

                pCard.Add(left);
                pCard.Add(ovrBadge);
                _menuRosterPreviewScroll.Add(pCard);
            }

            if (shown < 5)
            {
                var fillHint = new Label($"+ {5 - shown} regional talents generated on start");
                fillHint.AddToClassList("csm-label-muted");
                fillHint.style.marginTop = 4;
                _menuRosterPreviewScroll.Add(fillHint);
            }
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
                _btnModeExisting.AddToClassList("csm-seg-btn--active");
                _btnModeCreate.RemoveFromClassList("csm-seg-btn--active");
            }
            else
            {
                _panelModeCreate.RemoveFromClassList("csm-hidden");
                _panelModeExisting.AddToClassList("csm-hidden");
                _btnModeCreate.AddToClassList("csm-seg-btn--active");
                _btnModeExisting.RemoveFromClassList("csm-seg-btn--active");
            }
            UpdateClubAndRosterPreview();
        }

        private void OnStartCampaignClicked()
        {
            EraPreset preset = _eraPresets[_selectedEraIndex];
            if (!ulong.TryParse(_inputSeed.value, out ulong seed) || seed == 0)
            {
                seed = 20120821UL;
            }

            string logoId = ClubBadgeElement.LogoPresetIds[Mathf.Clamp(_dropCustomLogo.index, 0, ClubBadgeElement.LogoPresetIds.Length - 1)];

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
                CustomLogoPresetId = logoId,
                CustomColors = ColorPalettes[Mathf.Clamp(_dropCustomPalette.index, 0, ColorPalettes.Length - 1)].Colors.Clone()
            };

            _host.StartNewCampaign(config);
        }
    }
}
