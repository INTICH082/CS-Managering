using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Time;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Tactics;
using CSManager.Domain.Training;
using CSManager.Domain.Transfers;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Staff;
using CSManager.Simulation.Tactics;
using CSManager.Simulation.Training;
using CSManager.Simulation.Transfers;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for Transfers & Scouting, Training Planner, Tactics HQ, and Staff Management.
    /// </summary>
    public sealed class ManagementViewsPresenter
    {
        private const int TransfersPageSize = 30;

        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onStateMutated;
        private readonly Action<string> _inspectPlayer;

        private enum TransferFilterMode { All = 0, FreeAgents = 1, TransferListed = 2, MyRoster = 3 }
        private TransferFilterMode _transferFilter = TransferFilterMode.All;
        private string _selectedTransferPlayerId;
        private int _transferPage;

        // Transfers
        private Label _transfersHeaderTitle;
        private TextField _inputTransferSearch;
        private DropdownField _dropTrRoleFilter;
        private DropdownField _dropTrSort;
        private ScrollView _transfersMarketScroll;
        private Label _trPageLabel;
        private Button _btnTrPrev;
        private Button _btnTrNext;
        private Label _trNegTitle;
        private VisualElement _transferDossierHost;
        private Label _transferExpectationsLabel;
        private Button _btnScoutTarget;
        private TextField _inputOfferFee;
        private TextField _inputOfferSalary;
        private DropdownField _dropOfferYears;
        private DropdownField _dropOfferRole;
        private Button _btnSign;
        private Button _btnLoan;
        private Button _btnRenew;
        private Button _btnList;
        private Button _btnRelease;
        private Label _trRumorsTitle;
        private ScrollView _transferRumorsScroll;
        private Button _btnTrFilterAll;
        private Button _btnTrFilterFA;
        private Button _btnTrFilterListed;
        private Button _btnTrFilterMyRoster;

        // Training
        private Label _trainingHeaderTitle;
        private VisualElement _trainingKpiRow;
        private ScrollView _trainingScheduleScroll;
        private Button _btnBoot7;
        private Button _btnBoot14;
        private Button _btnTrnBalanced;
        private Button _btnTrnIntense;
        private Button _btnTrnRecovery;

        // Tactics
        private Label _tacticsHeaderTitle;
        private Label _tacticsConfigTitle;
        private Label _tacticsBoardTitle;
        private Label _tacticsPresetsTitle;
        private DropdownField _dropTacticMap;
        private DropdownField _dropTacticCallT;
        private DropdownField _dropTacticCallCT;
        private DropdownField _dropTacticPistolT;
        private DropdownField _dropTacticPistolCT;
        private DropdownField _dropTacticEco;
        private SliderInt _sliderTacticAggression;
        private SliderInt _sliderTacticUtility;
        private TextField _inputTacticPresetName;
        private Button _btnSaveTacticPreset;
        private Button _btnTacLayerBoth;
        private Button _btnTacLayerT;
        private Button _btnTacLayerCT;
        private ScrollView _tacticPresetsScroll;
        private TacticalBoardElement _tacticalBoard;
        private bool _suppressTacticCallbacks;

        // Staff
        private Label _staffHeaderTitle;
        private VisualElement _staffKpiRow;
        private Label _staffCurrentTitle;
        private Label _staffMarketTitle;
        private DropdownField _dropStaffRoleFilter;
        private ScrollView _orgStaffScroll;
        private ScrollView _marketStaffScroll;

        public ManagementViewsPresenter(CampaignServiceHost host, UiOverlayService overlay, Action onStateMutated, Action<string> inspectPlayer = null)
        {
            _host = host;
            _overlay = overlay;
            _onStateMutated = onStateMutated;
            _inspectPlayer = inspectPlayer;
        }

        public void Bind(VisualElement root)
        {
            // Transfers
            _transfersHeaderTitle = root.Q<Label>("TransfersHeaderTitle");
            _inputTransferSearch = root.Q<TextField>("InputTransferSearch");
            _dropTrRoleFilter = root.Q<DropdownField>("DropTrRoleFilter");
            _dropTrSort = root.Q<DropdownField>("DropTrSort");
            _transfersMarketScroll = root.Q<ScrollView>("TransfersMarketScroll");
            _trPageLabel = root.Q<Label>("TrPageLabel");
            _btnTrPrev = root.Q<Button>("BtnTrPrevPage");
            _btnTrNext = root.Q<Button>("BtnTrNextPage");
            _trNegTitle = root.Q<Label>("TrNegTitle");
            _transferDossierHost = root.Q<VisualElement>("TransferDossierHost");
            _transferExpectationsLabel = root.Q<Label>("TransferExpectationsLabel");
            _btnScoutTarget = root.Q<Button>("BtnScoutTarget");
            _inputOfferFee = root.Q<TextField>("InputOfferFee");
            _inputOfferSalary = root.Q<TextField>("InputOfferSalary");
            _dropOfferYears = root.Q<DropdownField>("DropOfferYears");
            _dropOfferRole = root.Q<DropdownField>("DropOfferRole");
            _btnSign = root.Q<Button>("BtnExecuteBuyOrSign");
            _btnLoan = root.Q<Button>("BtnExecuteLoan");
            _btnRenew = root.Q<Button>("BtnRenewContract");
            _btnList = root.Q<Button>("BtnToggleTransferList");
            _btnRelease = root.Q<Button>("BtnReleasePlayer");
            _trRumorsTitle = root.Q<Label>("TrRumorsTitle");
            _transferRumorsScroll = root.Q<ScrollView>("TransferRumorsScroll");
            UiFonts.ApplyDisplay(_transfersHeaderTitle, bold: true);
            UiFonts.ApplyMono(_trPageLabel);

            var trRoleChoices = new List<string> { "All Roles" };
            trRoleChoices.AddRange(Enum.GetNames(typeof(PlayerRole)));
            _dropTrRoleFilter.choices = trRoleChoices;
            _dropTrRoleFilter.index = 0;

            _dropTrSort.choices = new List<string> { "OVR", "Value", "Potential", "Age" };
            _dropTrSort.index = 0;

            _inputTransferSearch?.RegisterValueChangedCallback(_ => { _transferPage = 0; RefreshTransfers(); });
            _dropTrRoleFilter?.RegisterValueChangedCallback(_ => { _transferPage = 0; RefreshTransfers(); });
            _dropTrSort?.RegisterValueChangedCallback(_ => { _transferPage = 0; RefreshTransfers(); });

            _btnTrPrev.clicked += () => { if (_transferPage > 0) { _transferPage--; RefreshTransfers(); } };
            _btnTrNext.clicked += () => { _transferPage++; RefreshTransfers(); };

            _dropOfferYears.choices = new List<string> { "1", "2", "3", "4" };
            _dropOfferYears.index = 1;
            _dropOfferRole.choices = new List<string>(Enum.GetNames(typeof(PlayerRole)));
            _dropOfferRole.index = 5;

            _btnTrFilterAll = root.Q<Button>("BtnTrFilterAll");
            _btnTrFilterFA = root.Q<Button>("BtnTrFilterFA");
            _btnTrFilterListed = root.Q<Button>("BtnTrFilterListed");
            _btnTrFilterMyRoster = root.Q<Button>("BtnTrFilterMyRoster");

            _btnTrFilterAll.clicked += () => SetTransferFilter(TransferFilterMode.All);
            _btnTrFilterFA.clicked += () => SetTransferFilter(TransferFilterMode.FreeAgents);
            _btnTrFilterListed.clicked += () => SetTransferFilter(TransferFilterMode.TransferListed);
            _btnTrFilterMyRoster.clicked += () => SetTransferFilter(TransferFilterMode.MyRoster);

            _btnScoutTarget.clicked += OnScoutTarget;
            _btnSign.clicked += OnBuyOrSign;
            _btnLoan.clicked += OnLoanPlayer;
            _btnRenew.clicked += OnRenewContract;
            _btnList.clicked += OnToggleTransferList;
            _btnRelease.clicked += OnReleasePlayer;

            _overlay.BindTooltip(_btnScoutTarget, "tt.scouting", titleKeyOrText: "tr.scout_btn");

            // Training
            _trainingHeaderTitle = root.Q<Label>("TrainingHeaderTitle");
            _trainingKpiRow = root.Q<VisualElement>("TrainingKpiRow");
            _trainingScheduleScroll = root.Q<ScrollView>("TrainingScheduleScroll");
            _btnBoot7 = root.Q<Button>("BtnBootcamp7");
            _btnBoot14 = root.Q<Button>("BtnBootcamp14");
            _btnTrnBalanced = root.Q<Button>("BtnTrnPresetBalanced");
            _btnTrnIntense = root.Q<Button>("BtnTrnPresetIntense");
            _btnTrnRecovery = root.Q<Button>("BtnTrnPresetRecovery");
            UiFonts.ApplyDisplay(_trainingHeaderTitle, bold: true);

            _btnBoot7.clicked += () => OnStartBootcamp(7);
            _btnBoot14.clicked += () => OnStartBootcamp(14);
            _btnTrnBalanced.clicked += () => ApplyTrainingPreset(0);
            _btnTrnIntense.clicked += () => ApplyTrainingPreset(1);
            _btnTrnRecovery.clicked += () => ApplyTrainingPreset(2);

            _overlay.BindTooltip(_btnBoot7, "tt.bootcamp", titleKeyOrText: "trn.bootcamp7");
            _overlay.BindTooltip(_btnBoot14, "tt.bootcamp", titleKeyOrText: "trn.bootcamp14");

            // Tactics
            _tacticsHeaderTitle = root.Q<Label>("TacticsHeaderTitle");
            _tacticsConfigTitle = root.Q<Label>("TacticsConfigTitle");
            _tacticsBoardTitle = root.Q<Label>("TacticsBoardTitle");
            _tacticsPresetsTitle = root.Q<Label>("TacticsPresetsTitle");
            _dropTacticMap = root.Q<DropdownField>("DropTacticMap");
            _dropTacticCallT = root.Q<DropdownField>("DropTacticCallT");
            _dropTacticCallCT = root.Q<DropdownField>("DropTacticCallCT");
            _dropTacticPistolT = root.Q<DropdownField>("DropTacticPistolT");
            _dropTacticPistolCT = root.Q<DropdownField>("DropTacticPistolCT");
            _dropTacticEco = root.Q<DropdownField>("DropTacticEco");
            _sliderTacticAggression = root.Q<SliderInt>("SliderTacticAggression");
            _sliderTacticUtility = root.Q<SliderInt>("SliderTacticUtility");
            _inputTacticPresetName = root.Q<TextField>("InputTacticPresetName");
            _btnSaveTacticPreset = root.Q<Button>("BtnSaveTacticPreset");
            _btnTacLayerBoth = root.Q<Button>("BtnTacLayerBoth");
            _btnTacLayerT = root.Q<Button>("BtnTacLayerT");
            _btnTacLayerCT = root.Q<Button>("BtnTacLayerCT");
            _tacticPresetsScroll = root.Q<ScrollView>("TacticPresetsScroll");
            UiFonts.ApplyDisplay(_tacticsHeaderTitle, bold: true);

            VisualElement boardHost = root.Q<VisualElement>("TacticalBoardHost");
            if (boardHost != null)
            {
                _tacticalBoard = new TacticalBoardElement();
                _tacticalBoard.ZoneClicked += OnTacticalZoneClicked;
                boardHost.Add(_tacticalBoard);
            }

            _btnTacLayerBoth.clicked += () => SetTacticLayer(TacticalBoardLayer.Both);
            _btnTacLayerT.clicked += () => SetTacticLayer(TacticalBoardLayer.TOnly);
            _btnTacLayerCT.clicked += () => SetTacticLayer(TacticalBoardLayer.CTOnly);

            _dropTacticCallT.choices = new List<string>(Enum.GetNames(typeof(TacticalCallT)));
            _dropTacticPistolT.choices = new List<string>(Enum.GetNames(typeof(TacticalCallT)));
            _dropTacticCallCT.choices = new List<string>(Enum.GetNames(typeof(TacticalCallCT)));
            _dropTacticPistolCT.choices = new List<string>(Enum.GetNames(typeof(TacticalCallCT)));
            _dropTacticEco.choices = new List<string>(Enum.GetNames(typeof(EconomyDirective)));

            _dropTacticMap.RegisterValueChangedCallback(_ => LoadSelectedMapTactic());
            _dropTacticCallT.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _dropTacticCallCT.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _dropTacticPistolT.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _dropTacticPistolCT.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _dropTacticEco.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _sliderTacticAggression.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _sliderTacticUtility.RegisterValueChangedCallback(_ => SaveCurrentMapTactic());
            _btnSaveTacticPreset.clicked += OnSaveTacticPreset;

            _overlay.BindTooltip(_sliderTacticAggression, "tt.tactic_aggro", titleKeyOrText: "tac.aggression");
            _overlay.BindTooltip(_sliderTacticUtility, "tt.tactic_utility", titleKeyOrText: "tac.utility");

            // Staff
            _staffHeaderTitle = root.Q<Label>("StaffHeaderTitle");
            _staffKpiRow = root.Q<VisualElement>("StaffKpiRow");
            _staffCurrentTitle = root.Q<Label>("StaffCurrentTitle");
            _staffMarketTitle = root.Q<Label>("StaffMarketTitle");
            _dropStaffRoleFilter = root.Q<DropdownField>("DropStaffRoleFilter");
            _orgStaffScroll = root.Q<ScrollView>("OrgStaffScroll");
            _marketStaffScroll = root.Q<ScrollView>("MarketStaffScroll");
            UiFonts.ApplyDisplay(_staffHeaderTitle, bold: true);

            var staffRoles = new List<string> { "All Roles" };
            staffRoles.AddRange(Enum.GetNames(typeof(StaffRole)));
            _dropStaffRoleFilter.choices = staffRoles;
            _dropStaffRoleFilter.index = 0;
            _dropStaffRoleFilter.RegisterValueChangedCallback(_ => RefreshStaff());

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_transfersHeaderTitle == null) return;

            _transfersHeaderTitle.text = Loc.Get("tr.title");
            _btnTrFilterAll.text = Loc.Get("tr.filter_all");
            _btnTrFilterFA.text = Loc.Get("tr.filter_fa");
            _btnTrFilterListed.text = Loc.Get("tr.filter_listed");
            _btnTrFilterMyRoster.text = Loc.Get("tr.filter_my");
            _btnTrPrev.text = Loc.Get("common.prev");
            _btnTrNext.text = Loc.Get("common.next");
            _trNegTitle.text = Loc.Get("tr.negotiation");
            _btnScoutTarget.text = Loc.Get("tr.scout_btn");
            _inputOfferFee.label = Loc.Get("tr.fee");
            _inputOfferSalary.label = Loc.Get("tr.salary");
            _dropOfferYears.label = Loc.Get("tr.years");
            _dropOfferRole.label = Loc.Get("tr.assign_role");
            _btnSign.text = Loc.Get("tr.btn_sign");
            _btnLoan.text = Loc.Get("tr.btn_loan");
            _btnRenew.text = Loc.Get("tr.btn_renew");
            _btnList.text = Loc.Get("tr.btn_list");
            _btnRelease.text = Loc.Get("tr.btn_release");
            _trRumorsTitle.text = Loc.Get("tr.rumors");

            _trainingHeaderTitle.text = Loc.Get("trn.title");
            _btnBoot7.text = Loc.Get("trn.bootcamp7");
            _btnBoot14.text = Loc.Get("trn.bootcamp14");
            _btnTrnBalanced.text = Loc.Get("trn.preset_balanced");
            _btnTrnIntense.text = Loc.Get("trn.preset_intense");
            _btnTrnRecovery.text = Loc.Get("trn.preset_recovery");

            _tacticsHeaderTitle.text = Loc.Get("tac.title");
            _tacticsConfigTitle.text = Loc.Get("tac.config_header");
            _tacticsBoardTitle.text = Loc.Get("tac.board_header");
            _tacticsPresetsTitle.text = Loc.Get("tac.presets_header");
            _dropTacticMap.label = Loc.Get("tac.map");
            _dropTacticCallT.label = Loc.Get("tac.call_t");
            _dropTacticCallCT.label = Loc.Get("tac.call_ct");
            _dropTacticPistolT.label = Loc.Get("tac.pistol_t");
            _dropTacticPistolCT.label = Loc.Get("tac.pistol_ct");
            _dropTacticEco.label = Loc.Get("tac.eco");
            _sliderTacticAggression.label = Loc.Get("tac.aggression");
            _sliderTacticUtility.label = Loc.Get("tac.utility");
            _inputTacticPresetName.label = Loc.Get("tac.preset_name");
            _btnSaveTacticPreset.text = Loc.Get("tac.save_preset");
            _btnTacLayerBoth.text = Loc.Get("tac.layer_both");
            _btnTacLayerT.text = Loc.Get("tac.layer_t");
            _btnTacLayerCT.text = Loc.Get("tac.layer_ct");

            _staffHeaderTitle.text = Loc.Get("staff.title");
            _staffCurrentTitle.text = Loc.Get("staff.current");
            _staffMarketTitle.text = Loc.Get("staff.market");

            RefreshAll();
        }

        public void FocusPlayerInTransfers(string playerId)
        {
            _selectedTransferPlayerId = playerId;
            _transferFilter = TransferFilterMode.All;
            SetTransferFilter(TransferFilterMode.All);
        }

        public void RefreshView(string viewKey)
        {
            switch (viewKey)
            {
                case "Transfers": RefreshTransfers(); break;
                case "Training": RefreshTraining(); break;
                case "Tactics": RefreshTactics(); break;
                case "Staff": RefreshStaff(); break;
            }
        }

        public void RefreshAll()
        {
            RefreshTransfers();
            RefreshTraining();
            RefreshTactics();
            RefreshStaff();
        }

        private void SetTransferFilter(TransferFilterMode mode)
        {
            _transferFilter = mode;
            _transferPage = 0;
            SetSegActive(_btnTrFilterAll, mode == TransferFilterMode.All);
            SetSegActive(_btnTrFilterFA, mode == TransferFilterMode.FreeAgents);
            SetSegActive(_btnTrFilterListed, mode == TransferFilterMode.TransferListed);
            SetSegActive(_btnTrFilterMyRoster, mode == TransferFilterMode.MyRoster);
            RefreshTransfers();
        }

        private void RefreshTransfers()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _transfersMarketScroll == null) return;

            _transfersMarketScroll.Clear();
            string playerOrgId = session.State.PlayerOrgId;
            string searchQuery = _inputTransferSearch != null ? _inputTransferSearch.value?.Trim() : string.Empty;
            bool hasQuery = !string.IsNullOrEmpty(searchQuery);
            bool filterRole = _dropTrRoleFilter != null && _dropTrRoleFilter.index > 0;
            PlayerRole targetRole = filterRole ? (PlayerRole)(_dropTrRoleFilter.index - 1) : PlayerRole.Rifler;

            var candidates = new List<Player>();
            for (int i = 0; i < session.State.Players.Count; i++)
            {
                Player p = session.State.Players[i];
                if (p.Status == RosterStatus.Retired) continue;

                if (_transferFilter == TransferFilterMode.FreeAgents && p.Status != RosterStatus.FreeAgent) continue;
                if (_transferFilter == TransferFilterMode.TransferListed && !p.IsTransferListed) continue;
                if (_transferFilter == TransferFilterMode.MyRoster && !string.Equals(p.OrganizationId, playerOrgId, StringComparison.Ordinal)) continue;
                if (filterRole && p.PrimaryRole != targetRole && p.SecondaryRole != targetRole) continue;

                if (hasQuery)
                {
                    bool match =
                        (!string.IsNullOrEmpty(p.Nickname) && p.Nickname.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (!string.IsNullOrEmpty(p.FullName) && p.FullName.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0) ||
                        (!string.IsNullOrEmpty(p.InspiredBy) && p.InspiredBy.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!match) continue;
                }

                candidates.Add(p);
            }

            int sortIdx = _dropTrSort != null ? _dropTrSort.index : 0;
            candidates.Sort((a, b) =>
            {
                switch (sortIdx)
                {
                    case 1: return b.MarketValue.CompareTo(a.MarketValue);
                    case 2: return b.Potential.CompareTo(a.Potential);
                    case 3: return session.CurrentDate.CalculateAge(GameDate.Parse(a.BirthDateIso)).CompareTo(session.CurrentDate.CalculateAge(GameDate.Parse(b.BirthDateIso)));
                    default: return b.OverallRating.CompareTo(a.OverallRating);
                }
            });

            int totalPages = Mathf.Max(1, Mathf.CeilToInt(candidates.Count / (float)TransfersPageSize));
            _transferPage = Mathf.Clamp(_transferPage, 0, totalPages - 1);
            int startIdx = _transferPage * TransfersPageSize;
            int endIdx = Mathf.Min(candidates.Count, startIdx + TransfersPageSize);

            _trPageLabel.text = $"{Loc.Format("common.page", _transferPage + 1, totalPages)} ({candidates.Count})";

            for (int i = startIdx; i < endIdx; i++)
            {
                Player p = candidates[i];
                string capturedId = p.Id;
                float knowledge = TransferService.GetScoutingKnowledge(session.State, playerOrgId, p);
                int age = session.CurrentDate.CalculateAge(GameDate.Parse(p.BirthDateIso));
                string ratingDisplay = knowledge >= 80f ? $"{p.OverallRating:F0}" : $"{Mathf.Max(20, p.OverallRating - 8):F0}–{Mathf.Min(99, p.OverallRating + 8):F0}";
                string potDisplay = knowledge >= 100f ? $"{p.Potential:F0}" : "?";
                Organization club = session.State.Organizations.Find(o => o.Id == p.OrganizationId);

                var card = new Button(() =>
                {
                    _selectedTransferPlayerId = capturedId;
                    PopulateTransferTargetPanel(p);
                    RefreshTransfers();
                });
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--interactive");
                if (string.Equals(_selectedTransferPlayerId, capturedId, StringComparison.Ordinal))
                {
                    card.AddToClassList("csm-card--selected");
                }
                card.style.flexDirection = FlexDirection.Row;
                card.style.alignItems = Align.Center;
                card.style.justifyContent = Justify.SpaceBetween;

                var left = new VisualElement();
                left.AddToClassList("csm-row");

                var av = new PlayerAvatarElement(36f);
                av.SetPlayer(p.Id, p.PortraitId, p.Nickname, p.Nationality, club?.Colors);
                av.style.marginRight = 8;

                var info = new VisualElement();
                var topLine = new VisualElement();
                topLine.AddToClassList("csm-row");
                var nick = new Label(p.Nickname);
                nick.AddToClassList("csm-label-bold");
                nick.style.marginRight = 6;
                topLine.Add(nick);
                topLine.Add(UiWidgets.CreateRoleBadge(p.PrimaryRole));
                if (p.Status == RosterStatus.FreeAgent)
                {
                    var fa = new Label("Free Agent");
                    fa.AddToClassList("csm-badge");
                    fa.AddToClassList("csm-badge--success");
                    topLine.Add(fa);
                }
                else if (p.IsTransferListed)
                {
                    var lst = new Label("Listed");
                    lst.AddToClassList("csm-badge");
                    lst.AddToClassList("csm-badge--accent");
                    topLine.Add(lst);
                }

                var sub = new Label($"{age} y/o · {(club != null ? club.Tag : "FA")} · Scout {knowledge:F0}%");
                sub.AddToClassList("csm-label-dim");
                info.Add(topLine);
                info.Add(sub);

                left.Add(av);
                left.Add(info);

                var right = new VisualElement();
                right.style.alignItems = Align.FlexEnd;
                var ovrLbl = new Label($"OVR {ratingDisplay} / POT {potDisplay}");
                ovrLbl.AddToClassList("csm-label-bold");
                ovrLbl.style.fontSize = 11;
                UiFonts.ApplyMono(ovrLbl, bold: true);

                var valLbl = new Label($"${p.MarketValue:N0}");
                valLbl.AddToClassList("csm-label-muted");
                valLbl.style.fontSize = 11;
                UiFonts.ApplyMono(valLbl);

                right.Add(ovrLbl);
                right.Add(valLbl);

                card.Add(left);
                card.Add(right);
                _transfersMarketScroll.Add(card);
            }

            Player selected = session.State.Players.Find(x => string.Equals(x.Id, _selectedTransferPlayerId, StringComparison.Ordinal));
            if (selected != null) PopulateTransferTargetPanel(selected);
            else
            {
                _transferDossierHost.Clear();
                _transferDossierHost.Add(new Label(Loc.Get("tr.select_player")) { style = { color = new StyleColor(new Color(0.6f, 0.67f, 0.75f)) } });
            }

            _transferRumorsScroll.Clear();
            for (int i = 0; i < session.State.TransferRumors.Count; i++)
            {
                TransferRumor r = session.State.TransferRumors[i];
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--accent-left");
                card.style.paddingTop = 6;
                card.style.paddingBottom = 6;

                var top = new VisualElement();
                top.AddToClassList("csm-row");
                top.AddToClassList("csm-space-between");
                var dateLbl = new Label(r.DateIso);
                dateLbl.AddToClassList("csm-label-dim");
                UiFonts.ApplyMono(dateLbl);
                var credBadge = new Label($"{r.Credibility}%");
                credBadge.AddToClassList("csm-badge");
                credBadge.AddToClassList(r.Credibility >= 75 ? "csm-badge--success" : "csm-badge--accent");
                credBadge.style.marginRight = 0;
                top.Add(dateLbl);
                top.Add(credBadge);

                var head = new Label(r.Headline);
                head.AddToClassList("csm-label-primary");
                head.AddToClassList("csm-text-wrap");
                head.style.fontSize = 12;
                head.style.marginTop = 3;

                card.Add(top);
                card.Add(head);
                _transferRumorsScroll.Add(card);
            }
        }

        private void PopulateTransferTargetPanel(Player p)
        {
            CampaignSession session = _host.ActiveSession;
            float knowledge = TransferService.GetScoutingKnowledge(session.State, session.State.PlayerOrgId, p);
            Organization owner = session.State.Organizations.Find(o => string.Equals(o.Id, p.OrganizationId, StringComparison.Ordinal));
            double expectedSal = TransferService.EstimateExpectedSalary(p, session.GetPlayerOrganization(), session.State);

            _transferDossierHost.Clear();
            var topRow = new VisualElement();
            topRow.AddToClassList("csm-row");

            var av = new PlayerAvatarElement(50f);
            av.SetPlayer(p.Id, p.PortraitId, p.Nickname, p.Nationality, owner?.Colors);
            av.style.marginRight = 10;

            var col = new VisualElement();
            col.AddToClassList("csm-grow");
            var nameLbl = new Label(p.FullName);
            nameLbl.AddToClassList("csm-label-bold");
            var meta1 = new Label($"{(owner != null ? owner.Name : "Free Agent")} · {p.PrimaryRole}/{p.SecondaryRole}");
            meta1.AddToClassList("csm-label-muted");
            var meta2 = new Label($"Value: ${p.MarketValue:N0} · Buyout: ${(p.Contract?.BuyoutClause ?? 0):N0} · Salary: ${(p.Contract?.MonthlySalary ?? 0):N0}{Loc.Get("common.per_month")}");
            meta2.AddToClassList("csm-label-dim");
            meta2.AddToClassList("csm-text-wrap");
            UiFonts.ApplyMono(meta2);

            col.Add(nameLbl);
            col.Add(meta1);
            col.Add(meta2);
            topRow.Add(av);
            topRow.Add(col);
            if (_inspectPlayer != null)
            {
                string capturedPid = p.Id;
                var hltvBtn = new Button(() => _inspectPlayer.Invoke(capturedPid)) { text = Loc.Get("squad.open_hltv") };
                hltvBtn.AddToClassList("csm-button");
                hltvBtn.AddToClassList("csm-button--sm");
                hltvBtn.AddToClassList("csm-button--ct");
                hltvBtn.style.marginRight = 0;
                hltvBtn.style.alignSelf = Align.FlexStart;
                topRow.Add(hltvBtn);
            }
            _transferDossierHost.Add(topRow);

            var scoutBar = UiWidgets.CreateStatBar(Loc.Format("tr.scout_known", knowledge).Replace(":", ""), knowledge);
            scoutBar.style.marginTop = 8;
            _transferDossierHost.Add(scoutBar);

            _transferExpectationsLabel.text = Loc.Format("tr.agent_expects", expectedSal);
            UiFonts.ApplyMono(_transferExpectationsLabel);

            _inputOfferFee.value = p.Status == RosterStatus.FreeAgent ? "0" : $"{Math.Round(p.MarketValue * 1.15):F0}";
            _inputOfferSalary.value = $"{expectedSal:F0}";
            _dropOfferRole.index = (int)p.PrimaryRole;
        }

        private void OnScoutTarget()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            TransferService.StartScouting(session.State, session.State.PlayerOrgId, _selectedTransferPlayerId, session.CurrentDate, out string msg);
            _overlay.ShowToast(msg);
            _onStateMutated?.Invoke();
        }

        private void OnBuyOrSign()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (session == null || myTeam == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            double.TryParse(_inputOfferFee.value, out double fee);
            double.TryParse(_inputOfferSalary.value, out double salary);
            int years = _dropOfferYears.index + 1;
            PlayerRole role = (PlayerRole)Mathf.Clamp(_dropOfferRole.index, 0, 5);

            TransferActionResult res = TransferService.MakeTransferOffer(
                session.State, session.State.PlayerOrgId, myTeam.Id, _selectedTransferPlayerId, fee, salary, years, role, session.CurrentDate, session.Rng);
            _overlay.ShowToast(res.Message, res.Success ? ToastKind.Success : ToastKind.Danger);
            _onStateMutated?.Invoke();
        }

        private void OnLoanPlayer()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (session == null || myTeam == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            double.TryParse(_inputOfferFee.value, out double fee);
            PlayerRole role = (PlayerRole)Mathf.Clamp(_dropOfferRole.index, 0, 5);

            TransferActionResult res = TransferService.LoanPlayer(
                session.State, session.State.PlayerOrgId, myTeam.Id, _selectedTransferPlayerId, 3, fee, role, session.CurrentDate);
            _overlay.ShowToast(res.Message, res.Success ? ToastKind.Success : ToastKind.Danger);
            _onStateMutated?.Invoke();
        }

        private void OnRenewContract()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            double.TryParse(_inputOfferSalary.value, out double salary);
            int years = _dropOfferYears.index + 1;

            TransferActionResult res = TransferService.RenewContract(
                session.State, session.State.PlayerOrgId, _selectedTransferPlayerId, salary, years, session.CurrentDate, session.Rng);
            _overlay.ShowToast(res.Message, res.Success ? ToastKind.Success : ToastKind.Danger);
            _onStateMutated?.Invoke();
        }

        private void OnToggleTransferList()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            Player p = session.State.Players.Find(x => x.Id == _selectedTransferPlayerId);
            if (p == null) return;

            TransferService.SetTransferListed(session.State, session.State.PlayerOrgId, p.Id, !p.IsTransferListed, session.CurrentDate);
            _overlay.ShowToast(p.IsTransferListed ? $"{p.Nickname} -> Transfer Listed" : $"{p.Nickname} unlisted");
            _onStateMutated?.Invoke();
        }

        private void OnReleasePlayer()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            Player p = session.State.Players.Find(x => x.Id == _selectedTransferPlayerId);
            if (p == null) return;

            _overlay.ShowConfirm(
                Loc.Get("modal.release_player_title"),
                Loc.Format("modal.release_player_msg", p.Nickname),
                () =>
                {
                    TransferActionResult res = TransferService.ReleasePlayer(session.State, session.State.PlayerOrgId, p.Id, session.CurrentDate);
                    _overlay.ShowToast(res.Message, res.Success ? ToastKind.Success : ToastKind.Danger);
                    _onStateMutated?.Invoke();
                },
                isDanger: true,
                confirmLabel: Loc.Get("tr.btn_release"));
        }

        private void RefreshTraining()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            Organization org = session?.GetPlayerOrganization();
            if (session == null || myTeam == null || org == null || _trainingScheduleScroll == null) return;

            StaffModifierSummary mods = StaffService.GetModifiers(session.State, org.Id);
            bool bootActive = org.Bootcamp != null && org.Bootcamp.IsActive;

            _trainingKpiRow.Clear();
            _trainingKpiRow.Add(UiWidgets.CreateKpiTile(
                "BOOTCAMP",
                bootActive ? "ACTIVE" : "OFF",
                bootActive ? $"{org.Bootcamp.EndDateIso} (${org.Bootcamp.DailyCost:N0}/d)" : Loc.Get("trn.bootcamp_idle"),
                accentOverride: bootActive ? new Color(0.13f, 0.77f, 0.37f) : new Color(0.38f, 0.45f, 0.56f)));
            _trainingKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("trn.efficiency"), $"{mods.TrainingEfficiencyMultiplier:P0}", null, accentOverride: new Color(0.96f, 0.62f, 0.04f)));
            _trainingKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("trn.fatigue_prot"), $"{(1f - mods.FatigueReductionMultiplier):P0}", null, isLast: true, accentOverride: new Color(0.22f, 0.74f, 0.97f)));

            _trainingScheduleScroll.Clear();
            WeeklyTrainingSchedule schedule = myTeam.TrainingSchedule ?? WeeklyTrainingSchedule.CreateDefault();
            myTeam.TrainingSchedule = schedule;

            var typeNames = new List<string>(Enum.GetNames(typeof(TrainingType)));
            var intensityNames = new List<string>(Enum.GetNames(typeof(TrainingIntensity)));
            var mapPool = new List<string>(session.CurrentRuleset.ActiveMapPool);

            for (int i = 0; i < schedule.Days.Count; i++)
            {
                TrainingDaySlot slot = schedule.Days[i];
                var row = new VisualElement();
                row.AddToClassList("csm-card");
                row.AddToClassList("csm-row");
                row.AddToClassList("csm-space-between");

                string leftCls = slot.Type == TrainingType.Recovery
                    ? "csm-card--success-left"
                    : (slot.Type == TrainingType.AimTraining || slot.Type == TrainingType.ReflexTraining || slot.Type == TrainingType.Movement
                        ? "csm-card--t-left"
                        : "csm-card--ct-left");
                row.AddToClassList(leftCls);

                var dayLbl = new Label(slot.Day.ToString().ToUpperInvariant()) { style = { width = 120 } };
                UiFonts.ApplyDisplay(dayLbl, bold: true);

                var controlsRow = new VisualElement();
                controlsRow.AddToClassList("csm-row");

                var dropType = new DropdownField(typeNames, (int)slot.Type) { style = { width = 220, marginRight = 10, marginBottom = 0 } };
                dropType.RegisterValueChangedCallback(evt =>
                {
                    if (Enum.TryParse(evt.newValue, out TrainingType t))
                    {
                        slot.Type = t;
                        _host.AutoSave();
                        RefreshTraining();
                    }
                });

                var dropIntensity = new DropdownField(intensityNames, (int)slot.Intensity) { style = { width = 145, marginRight = 10, marginBottom = 0 } };
                dropIntensity.RegisterValueChangedCallback(evt =>
                {
                    if (Enum.TryParse(evt.newValue, out TrainingIntensity inten))
                    {
                        slot.Intensity = inten;
                        _host.AutoSave();
                    }
                });

                int mapIdx = Mathf.Max(0, mapPool.IndexOf(slot.TargetMapId));
                var dropMap = new DropdownField(Loc.Get("tac.map"), mapPool, mapIdx);
                dropMap.AddToClassList("csm-input");
                dropMap.style.width = 220;
                dropMap.style.marginBottom = 0;
                dropMap.RegisterValueChangedCallback(evt =>
                {
                    slot.TargetMapId = evt.newValue;
                    _host.AutoSave();
                });

                controlsRow.Add(dropType);
                controlsRow.Add(dropIntensity);
                controlsRow.Add(dropMap);

                row.Add(dayLbl);
                row.Add(controlsRow);
                _trainingScheduleScroll.Add(row);
            }
        }

        private void ApplyTrainingPreset(int presetMode)
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (myTeam?.TrainingSchedule == null) return;

            List<TrainingDaySlot> days = myTeam.TrainingSchedule.Days;
            for (int i = 0; i < days.Count; i++)
            {
                if (presetMode == 0) // Balanced
                {
                    days[i].Type = i == 6 ? TrainingType.Recovery : (i % 2 == 0 ? TrainingType.TeamTactics : TrainingType.AimTraining);
                    days[i].Intensity = i == 6 ? TrainingIntensity.Light : TrainingIntensity.Normal;
                }
                else if (presetMode == 1) // Tournament Prep
                {
                    days[i].Type = i == 6 ? TrainingType.DemoReview : (i % 2 == 0 ? TrainingType.MapPractice : TrainingType.UtilityPractice);
                    days[i].Intensity = i == 6 ? TrainingIntensity.Normal : TrainingIntensity.Intense;
                }
                else // Recovery
                {
                    days[i].Type = i % 2 == 0 ? TrainingType.Recovery : TrainingType.MentalTraining;
                    days[i].Intensity = TrainingIntensity.Light;
                }
            }

            _host.AutoSave();
            _overlay.ShowToast("Training schedule updated.", ToastKind.Success);
            RefreshTraining();
        }

        private void OnStartBootcamp(int days)
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;

            TrainingService.StartBootcamp(session.State, session.State.PlayerOrgId, session.CurrentDate, days, out string msg);
            _overlay.ShowToast(msg);
            _onStateMutated?.Invoke();
        }

        private void SetTacticLayer(TacticalBoardLayer layer)
        {
            _tacticalBoard?.SetLayer(layer);
            SetSegActive(_btnTacLayerBoth, layer == TacticalBoardLayer.Both);
            SetSegActive(_btnTacLayerT, layer == TacticalBoardLayer.TOnly);
            SetSegActive(_btnTacLayerCT, layer == TacticalBoardLayer.CTOnly);
        }

        private void RefreshTactics()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (session == null || myTeam == null || _dropTacticMap == null) return;

            _suppressTacticCallbacks = true;
            List<string> maps = session.CurrentRuleset.ActiveMapPool;
            int prev = _dropTacticMap.index;
            _dropTacticMap.choices = new List<string>(maps);
            if (maps.Count > 0)
            {
                _dropTacticMap.index = (prev >= 0 && prev < maps.Count) ? prev : 0;
            }
            _suppressTacticCallbacks = false;

            LoadSelectedMapTactic();
            RefreshTacticPresets(myTeam);
        }

        private void LoadSelectedMapTactic()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (myTeam == null || string.IsNullOrEmpty(_dropTacticMap.value)) return;

            _suppressTacticCallbacks = true;
            MapTacticConfig cfg = TacticsService.GetMapTactic(myTeam, _dropTacticMap.value);
            _dropTacticCallT.index = (int)cfg.DefaultCallT;
            _dropTacticCallCT.index = (int)cfg.DefaultCallCT;
            _dropTacticPistolT.index = (int)cfg.PistolCallT;
            _dropTacticPistolCT.index = (int)cfg.PistolCallCT;
            _dropTacticEco.index = (int)cfg.EconomyStyle;
            _sliderTacticAggression.value = cfg.Aggression;
            _sliderTacticUtility.value = cfg.UtilityPriority;
            _suppressTacticCallbacks = false;
            _tacticalBoard?.SetData(MapGraphCatalog.GetMap(_dropTacticMap.value), cfg);
        }

        private void OnTacticalZoneClicked(MapZoneKind kind)
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (myTeam == null || string.IsNullOrEmpty(_dropTacticMap.value)) return;

            MapTacticConfig cfg = TacticsService.GetMapTactic(myTeam, _dropTacticMap.value);
            if (kind == MapZoneKind.SiteA || kind == MapZoneKind.ApproachA)
            {
                cfg.DefaultCallT = TacticalCallT.FastExecuteA;
                cfg.DefaultCallCT = TacticalCallCT.StackASite;
            }
            else if (kind == MapZoneKind.SiteB || kind == MapZoneKind.ApproachB)
            {
                cfg.DefaultCallT = TacticalCallT.FastExecuteB;
                cfg.DefaultCallCT = TacticalCallCT.StackBSite;
            }
            else if (kind == MapZoneKind.Mid || kind == MapZoneKind.Connector)
            {
                cfg.DefaultCallT = TacticalCallT.MidSplitA;
                cfg.DefaultCallCT = TacticalCallCT.AggressiveMid;
            }

            LoadSelectedMapTactic();
            _host.AutoSave();
            _overlay.ShowToast($"{kind}: T={cfg.DefaultCallT}, CT={cfg.DefaultCallCT}");
        }

        private void SaveCurrentMapTactic()
        {
            if (_suppressTacticCallbacks) return;
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (myTeam == null || string.IsNullOrEmpty(_dropTacticMap.value)) return;

            MapTacticConfig cfg = TacticsService.GetMapTactic(myTeam, _dropTacticMap.value);
            cfg.DefaultCallT = (TacticalCallT)_dropTacticCallT.index;
            cfg.DefaultCallCT = (TacticalCallCT)_dropTacticCallCT.index;
            cfg.PistolCallT = (TacticalCallT)_dropTacticPistolT.index;
            cfg.PistolCallCT = (TacticalCallCT)_dropTacticPistolCT.index;
            cfg.EconomyStyle = (EconomyDirective)_dropTacticEco.index;
            cfg.Aggression = _sliderTacticAggression.value;
            cfg.UtilityPriority = _sliderTacticUtility.value;
            _tacticalBoard?.SetData(MapGraphCatalog.GetMap(_dropTacticMap.value), cfg);
            _host.AutoSave();
        }

        private void OnSaveTacticPreset()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            if (myTeam == null || string.IsNullOrEmpty(_dropTacticMap.value)) return;

            MapTacticConfig cfg = TacticsService.GetMapTactic(myTeam, _dropTacticMap.value);
            TacticPreset preset = TacticsService.SavePreset(myTeam, _inputTacticPresetName.value, cfg);
            _overlay.ShowToast($"Preset '{preset.Name}' saved.", ToastKind.Success);
            _host.AutoSave();
            RefreshTacticPresets(myTeam);
        }

        private void RefreshTacticPresets(Team myTeam)
        {
            _tacticPresetsScroll.Clear();
            if (myTeam.Tactics?.SavedPresets == null) return;

            for (int i = 0; i < myTeam.Tactics.SavedPresets.Count; i++)
            {
                TacticPreset preset = myTeam.Tactics.SavedPresets[i];
                string capturedId = preset.Id;
                var btn = new Button(() =>
                {
                    TacticsService.ApplyPresetToMap(myTeam, capturedId, _dropTacticMap.value);
                    LoadSelectedMapTactic();
                    _overlay.ShowToast($"Applied '{preset.Name}' -> {_dropTacticMap.value}", ToastKind.Success);
                });
                btn.AddToClassList("csm-card");
                btn.AddToClassList("csm-card--interactive");
                btn.AddToClassList("csm-card--accent-left");

                var title = new Label(preset.Name);
                title.AddToClassList("csm-label-bold");
                var meta = new Label($"T: {preset.Config.DefaultCallT} · CT: {preset.Config.DefaultCallCT} · {preset.Config.EconomyStyle}");
                meta.AddToClassList("csm-label-muted");

                btn.Add(title);
                btn.Add(meta);
                _tacticPresetsScroll.Add(btn);
            }
        }

        private void RefreshStaff()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _orgStaffScroll == null) return;

            string orgId = session.State.PlayerOrgId;
            StaffModifierSummary mods = StaffService.GetModifiers(session.State, orgId);

            _staffKpiRow.Clear();
            _staffKpiRow.Add(UiWidgets.CreateKpiTile("TRAINING", $"{mods.TrainingEfficiencyMultiplier:P0}"));
            _staffKpiRow.Add(UiWidgets.CreateKpiTile("TACTICS", $"+{mods.TacticsBonus:F1}"));
            _staffKpiRow.Add(UiWidgets.CreateKpiTile("SCOUTING", $"x{mods.ScoutingSpeedMultiplier:F1}"));
            _staffKpiRow.Add(UiWidgets.CreateKpiTile("NEGOTIATION", $"-{mods.NegotiationDiscount:P0}"));
            _staffKpiRow.Add(UiWidgets.CreateKpiTile("FATIGUE", $"x{mods.FatigueReductionMultiplier:F2}", isLast: true));

            _orgStaffScroll.Clear();
            List<StaffMember> myStaff = StaffService.GetOrganizationStaff(session.State, orgId);
            StaffRole[] allRoles = (StaffRole[])Enum.GetValues(typeof(StaffRole));

            for (int r = 0; r < allRoles.Length; r++)
            {
                StaffRole role = allRoles[r];
                StaffMember member = myStaff.Find(x => x.Role == role);

                if (member != null)
                {
                    string capturedId = member.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.AddToClassList("csm-card--success-left");
                    card.style.flexDirection = FlexDirection.Row;
                    card.style.alignItems = Align.Center;
                    card.style.justifyContent = Justify.SpaceBetween;

                    var info = new VisualElement();
                    info.AddToClassList("csm-grow");
                    var top = new VisualElement();
                    top.AddToClassList("csm-row");
                    var roleBadge = new Label(role.ToString());
                    roleBadge.AddToClassList("csm-badge");
                    roleBadge.AddToClassList("csm-badge--ct");
                    var nameLbl = new Label(member.FullName);
                    nameLbl.AddToClassList("csm-label-bold");
                    top.Add(roleBadge);
                    top.Add(nameLbl);

                    var sub = new Label($"{member.Specialization} · Skill {member.Skill:F0} · ${member.MonthlySalary:N0}{Loc.Get("common.per_month")}");
                    sub.AddToClassList("csm-label-muted");
                    sub.style.marginTop = 3;

                    info.Add(top);
                    info.Add(sub);

                    var fireBtn = new Button(() =>
                    {
                        _overlay.ShowConfirm(
                            Loc.Get("modal.fire_staff_title"),
                            Loc.Format("modal.fire_staff_msg", member.FullName, role),
                            () =>
                            {
                                StaffService.FireStaff(session.State, orgId, capturedId);
                                _overlay.ShowToast($"{member.FullName} dismissed.");
                                _onStateMutated?.Invoke();
                            },
                            isDanger: true,
                            confirmLabel: Loc.Get("staff.fire"));
                    }) { text = Loc.Get("staff.fire") };
                    fireBtn.AddToClassList("csm-button");
                    fireBtn.AddToClassList("csm-button--sm");
                    fireBtn.AddToClassList("csm-button--danger");
                    fireBtn.style.marginRight = 0;

                    card.Add(info);
                    card.Add(fireBtn);
                    _orgStaffScroll.Add(card);
                }
                else
                {
                    int roleIdx = (int)role + 1;
                    var vacantCard = new Button(() =>
                    {
                        _dropStaffRoleFilter.index = roleIdx;
                    });
                    vacantCard.AddToClassList("csm-card");
                    vacantCard.AddToClassList("csm-card--interactive");
                    vacantCard.style.flexDirection = FlexDirection.Row;
                    vacantCard.style.alignItems = Align.Center;
                    vacantCard.style.opacity = 0.72f;

                    var roleBadge = new Label(role.ToString());
                    roleBadge.AddToClassList("csm-badge");
                    var lbl = new Label(Loc.Get("staff.vacant"));
                    lbl.AddToClassList("csm-label-muted");

                    vacantCard.Add(roleBadge);
                    vacantCard.Add(lbl);
                    _orgStaffScroll.Add(vacantCard);
                }
            }

            _marketStaffScroll.Clear();
            List<StaffMember> freeStaff = StaffService.GetFreeAgentStaff(session.State);
            bool filterRole = _dropStaffRoleFilter != null && _dropStaffRoleFilter.index > 0;
            StaffRole filterVal = filterRole ? (StaffRole)(_dropStaffRoleFilter.index - 1) : StaffRole.HeadCoach;

            int shown = 0;
            for (int i = 0; i < freeStaff.Count && shown < 40; i++)
            {
                StaffMember s = freeStaff[i];
                if (filterRole && s.Role != filterVal) continue;
                shown++;

                string capturedId = s.Id;
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.style.flexDirection = FlexDirection.Row;
                card.style.alignItems = Align.Center;
                card.style.justifyContent = Justify.SpaceBetween;

                var info = new VisualElement();
                info.AddToClassList("csm-grow");
                var top = new VisualElement();
                top.AddToClassList("csm-row");
                var roleBadge = new Label(s.Role.ToString());
                roleBadge.AddToClassList("csm-badge");
                roleBadge.AddToClassList("csm-badge--accent");
                var nameLbl = new Label(s.FullName);
                nameLbl.AddToClassList("csm-label-bold");
                top.Add(roleBadge);
                top.Add(nameLbl);

                var sub = new Label($"{s.Specialization} · Skill {s.Skill:F0} · {Loc.Format("staff.exp", s.ExperienceYears)} · ${s.MonthlySalary:N0}{Loc.Get("common.per_month")}");
                sub.AddToClassList("csm-label-muted");
                sub.style.marginTop = 3;
                info.Add(top);
                info.Add(sub);

                var hireBtn = new Button(() =>
                {
                    StaffService.HireStaff(session.State, orgId, capturedId, out string msg);
                    _overlay.ShowToast(msg);
                    _onStateMutated?.Invoke();
                }) { text = Loc.Get("staff.hire") };
                hireBtn.AddToClassList("csm-button");
                hireBtn.AddToClassList("csm-button--sm");
                hireBtn.AddToClassList("csm-button--primary");
                hireBtn.style.marginRight = 0;

                card.Add(info);
                card.Add(hireBtn);
                _marketStaffScroll.Add(card);
            }
        }

        private static void SetSegActive(Button btn, bool active)
        {
            if (btn == null) return;
            if (active) btn.AddToClassList("csm-seg-btn--active");
            else btn.RemoveFromClassList("csm-seg-btn--active");
        }
    }
}
