using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Time;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Tactics;
using CSManager.Domain.Training;
using CSManager.Domain.Transfers;
using CSManager.Simulation;
using CSManager.Simulation.Staff;
using CSManager.Simulation.Tactics;
using CSManager.Simulation.Training;
using CSManager.Simulation.Transfers;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Modular UI presenter for Stage 4 management screens: Transfers & Scouting, Training, Tactics, and Staff.
    /// Keeps MainShellController concise and single-responsibility.
    /// </summary>
    public sealed class ManagementViewsPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly Action _onStateMutated;
        private readonly Action<string> _notify;

        private enum TransferFilterMode { All = 0, FreeAgents = 1, TransferListed = 2, MyRoster = 3 }
        private TransferFilterMode _transferFilter = TransferFilterMode.All;
        private string _selectedTransferPlayerId;

        // Transfers
        private TextField _inputTransferSearch;
        private ScrollView _transfersMarketScroll;
        private Label _transferTargetSummary;
        private TextField _inputOfferFee;
        private TextField _inputOfferSalary;
        private DropdownField _dropOfferYears;
        private DropdownField _dropOfferRole;
        private ScrollView _transferRumorsScroll;
        private Button _btnTrFilterAll;
        private Button _btnTrFilterFA;
        private Button _btnTrFilterListed;
        private Button _btnTrFilterMyRoster;

        // Training
        private Label _trainingStatusBanner;
        private ScrollView _trainingScheduleScroll;

        // Tactics
        private DropdownField _dropTacticMap;
        private DropdownField _dropTacticCallT;
        private DropdownField _dropTacticCallCT;
        private DropdownField _dropTacticPistolT;
        private DropdownField _dropTacticPistolCT;
        private DropdownField _dropTacticEco;
        private SliderInt _sliderTacticAggression;
        private SliderInt _sliderTacticUtility;
        private TextField _inputTacticPresetName;
        private ScrollView _tacticPresetsScroll;
        private TacticalBoardElement _tacticalBoard;
        private bool _suppressTacticCallbacks;

        // Staff
        private Label _staffModifiersLabel;
        private ScrollView _orgStaffScroll;
        private ScrollView _marketStaffScroll;

        public ManagementViewsPresenter(CampaignServiceHost host, Action onStateMutated, Action<string> notify)
        {
            _host = host;
            _onStateMutated = onStateMutated;
            _notify = notify;
        }

        public void Bind(VisualElement root)
        {
            // Transfers
            _inputTransferSearch = root.Q<TextField>("InputTransferSearch");
            _inputTransferSearch?.RegisterValueChangedCallback(_ => RefreshTransfers());
            _transfersMarketScroll = root.Q<ScrollView>("TransfersMarketScroll");
            _transferTargetSummary = root.Q<Label>("TransferTargetSummary");
            _inputOfferFee = root.Q<TextField>("InputOfferFee");
            _inputOfferSalary = root.Q<TextField>("InputOfferSalary");
            _dropOfferYears = root.Q<DropdownField>("DropOfferYears");
            _dropOfferRole = root.Q<DropdownField>("DropOfferRole");
            _transferRumorsScroll = root.Q<ScrollView>("TransferRumorsScroll");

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

            root.Q<Button>("BtnScoutTarget").clicked += OnScoutTarget;
            root.Q<Button>("BtnExecuteBuyOrSign").clicked += OnBuyOrSign;
            root.Q<Button>("BtnExecuteLoan").clicked += OnLoanPlayer;
            root.Q<Button>("BtnRenewContract").clicked += OnRenewContract;
            root.Q<Button>("BtnToggleTransferList").clicked += OnToggleTransferList;
            root.Q<Button>("BtnReleasePlayer").clicked += OnReleasePlayer;

            // Training
            _trainingStatusBanner = root.Q<Label>("TrainingStatusBanner");
            _trainingScheduleScroll = root.Q<ScrollView>("TrainingScheduleScroll");
            root.Q<Button>("BtnBootcamp7").clicked += () => OnStartBootcamp(7);
            root.Q<Button>("BtnBootcamp14").clicked += () => OnStartBootcamp(14);

            // Tactics
            _dropTacticMap = root.Q<DropdownField>("DropTacticMap");
            _dropTacticCallT = root.Q<DropdownField>("DropTacticCallT");
            _dropTacticCallCT = root.Q<DropdownField>("DropTacticCallCT");
            _dropTacticPistolT = root.Q<DropdownField>("DropTacticPistolT");
            _dropTacticPistolCT = root.Q<DropdownField>("DropTacticPistolCT");
            _dropTacticEco = root.Q<DropdownField>("DropTacticEco");
            _sliderTacticAggression = root.Q<SliderInt>("SliderTacticAggression");
            _sliderTacticUtility = root.Q<SliderInt>("SliderTacticUtility");
            _inputTacticPresetName = root.Q<TextField>("InputTacticPresetName");
            _tacticPresetsScroll = root.Q<ScrollView>("TacticPresetsScroll");

            VisualElement boardHost = root.Q<VisualElement>("TacticalBoardHost");
            if (boardHost != null)
            {
                _tacticalBoard = new TacticalBoardElement();
                _tacticalBoard.ZoneClicked += OnTacticalZoneClicked;
                boardHost.Add(_tacticalBoard);
            }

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
            root.Q<Button>("BtnSaveTacticPreset").clicked += OnSaveTacticPreset;

            // Staff
            _staffModifiersLabel = root.Q<Label>("StaffModifiersLabel");
            _orgStaffScroll = root.Q<ScrollView>("OrgStaffScroll");
            _marketStaffScroll = root.Q<ScrollView>("MarketStaffScroll");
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
            UpdateFilterButton(_btnTrFilterAll, mode == TransferFilterMode.All);
            UpdateFilterButton(_btnTrFilterFA, mode == TransferFilterMode.FreeAgents);
            UpdateFilterButton(_btnTrFilterListed, mode == TransferFilterMode.TransferListed);
            UpdateFilterButton(_btnTrFilterMyRoster, mode == TransferFilterMode.MyRoster);
            RefreshTransfers();
        }

        private static void UpdateFilterButton(Button btn, bool active)
        {
            if (active) btn.AddToClassList("csm-button--primary");
            else btn.RemoveFromClassList("csm-button--primary");
        }

        private void RefreshTransfers()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _transfersMarketScroll == null) return;

            _transfersMarketScroll.Clear();
            string playerOrgId = session.State.PlayerOrgId;
            string searchQuery = _inputTransferSearch != null ? _inputTransferSearch.value?.Trim() : string.Empty;
            bool hasQuery = !string.IsNullOrEmpty(searchQuery);
            var candidates = new List<Player>();

            for (int i = 0; i < session.State.Players.Count; i++)
            {
                Player p = session.State.Players[i];
                if (p.Status == RosterStatus.Retired) continue;

                if (_transferFilter == TransferFilterMode.FreeAgents && p.Status != RosterStatus.FreeAgent) continue;
                if (_transferFilter == TransferFilterMode.TransferListed && !p.IsTransferListed) continue;
                if (_transferFilter == TransferFilterMode.MyRoster && !string.Equals(p.OrganizationId, playerOrgId, StringComparison.Ordinal)) continue;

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

            candidates.Sort((a, b) => b.OverallRating.CompareTo(a.OverallRating));
            int limit = Mathf.Min(65, candidates.Count);

            for (int i = 0; i < limit; i++)
            {
                Player p = candidates[i];
                string capturedId = p.Id;
                float knowledge = TransferService.GetScoutingKnowledge(session.State, playerOrgId, p);
                int age = session.CurrentDate.CalculateAge(GameDate.Parse(p.BirthDateIso));
                string ratingDisplay = knowledge >= 80f ? $"{p.OverallRating:F0}" : $"{Mathf.Max(20, p.OverallRating - 8):F0}-{Mathf.Min(99, p.OverallRating + 8):F0}";
                string potDisplay = knowledge >= 100f ? $"{p.Potential:F0}" : "?";

                var btn = new Button(() =>
                {
                    _selectedTransferPlayerId = capturedId;
                    PopulateTransferTargetPanel(p);
                    RefreshTransfers();
                })
                {
                    text = $"{p.Nickname} ({age} y/o, {p.PrimaryRole})  |  OVR: {ratingDisplay}  POT: {potDisplay}  |  ${p.MarketValue:N0}" +
                           (p.Status == RosterStatus.FreeAgent ? "  [FA]" : (p.IsTransferListed ? "  [LISTED]" : "")) +
                           $"  [Scout: {knowledge:F0}%]"
                };
                btn.AddToClassList("csm-card");
                btn.style.unityTextAlign = TextAnchor.MiddleLeft;
                if (string.Equals(_selectedTransferPlayerId, capturedId, StringComparison.Ordinal))
                {
                    btn.AddToClassList("csm-card--selected");
                }
                _transfersMarketScroll.Add(btn);
            }

            Player selected = session.State.Players.Find(x => string.Equals(x.Id, _selectedTransferPlayerId, StringComparison.Ordinal));
            if (selected != null) PopulateTransferTargetPanel(selected);

            _transferRumorsScroll.Clear();
            for (int i = 0; i < session.State.TransferRumors.Count; i++)
            {
                TransferRumor r = session.State.TransferRumors[i];
                var lbl = new Label($"[{r.DateIso}] ({r.Credibility}%) {r.Headline}");
                lbl.AddToClassList("csm-card");
                lbl.style.whiteSpace = WhiteSpace.Normal;
                _transferRumorsScroll.Add(lbl);
            }
        }

        private void PopulateTransferTargetPanel(Player p)
        {
            CampaignSession session = _host.ActiveSession;
            float knowledge = TransferService.GetScoutingKnowledge(session.State, session.State.PlayerOrgId, p);
            Organization owner = session.State.Organizations.Find(o => string.Equals(o.Id, p.OrganizationId, StringComparison.Ordinal));
            double expectedSal = TransferService.EstimateExpectedSalary(p, session.GetPlayerOrganization(), session.State);

            _transferTargetSummary.text =
                $"{p.FullName}  |  Роль: {p.PrimaryRole}/{p.SecondaryRole}  |  Изучен: {knowledge:F0}%\n" +
                $"Клуб: {(owner != null ? owner.Name : "Free Agent")}  |  Цена: ${p.MarketValue:N0}  |  Выкуп: ${(p.Contract?.BuyoutClause ?? 0):N0}\n" +
                $"Текущая ЗП: ${(p.Contract?.MonthlySalary ?? 0):N0}/мес  |  Ожидания агента: ~${expectedSal:N0}/мес";

            _inputOfferFee.value = p.Status == RosterStatus.FreeAgent ? "0" : $"{Math.Round(p.MarketValue * 1.15):F0}";
            _inputOfferSalary.value = $"{expectedSal:F0}";
            _dropOfferRole.index = (int)p.PrimaryRole;
        }

        private void OnScoutTarget()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            TransferService.StartScouting(session.State, session.State.PlayerOrgId, _selectedTransferPlayerId, session.CurrentDate, out string msg);
            _notify(msg);
            _onStateMutated();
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
            _notify(res.Message);
            _onStateMutated();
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
            _notify(res.Message);
            _onStateMutated();
        }

        private void OnRenewContract()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            double.TryParse(_inputOfferSalary.value, out double salary);
            int years = _dropOfferYears.index + 1;

            TransferActionResult res = TransferService.RenewContract(
                session.State, session.State.PlayerOrgId, _selectedTransferPlayerId, salary, years, session.CurrentDate, session.Rng);
            _notify(res.Message);
            _onStateMutated();
        }

        private void OnToggleTransferList()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            Player p = session.State.Players.Find(x => x.Id == _selectedTransferPlayerId);
            if (p == null) return;

            TransferService.SetTransferListed(session.State, session.State.PlayerOrgId, p.Id, !p.IsTransferListed, session.CurrentDate);
            _notify(p.IsTransferListed ? $"{p.Nickname} выставлен на трансфер." : $"{p.Nickname} снят с трансфера.");
            _onStateMutated();
        }

        private void OnReleasePlayer()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || string.IsNullOrEmpty(_selectedTransferPlayerId)) return;

            TransferActionResult res = TransferService.ReleasePlayer(session.State, session.State.PlayerOrgId, _selectedTransferPlayerId, session.CurrentDate);
            _notify(res.Message);
            _onStateMutated();
        }

        private void RefreshTraining()
        {
            CampaignSession session = _host.ActiveSession;
            Team myTeam = session?.GetPlayerMainTeam();
            Organization org = session?.GetPlayerOrganization();
            if (session == null || myTeam == null || org == null || _trainingScheduleScroll == null) return;

            StaffModifierSummary mods = StaffService.GetModifiers(session.State, org.Id);
            string bootcampText = org.Bootcamp != null && org.Bootcamp.IsActive
                ? $"БУТКЕМП АКТИВЕН до {org.Bootcamp.EndDateIso} (${org.Bootcamp.DailyCost:N0}/день)"
                : "Буткемп не активен";
            _trainingStatusBanner.text =
                $"{bootcampText}  |  Эффективность тренеров: {mods.TrainingEfficiencyMultiplier:P0}  |  Защита от усталости: {(1f - mods.FatigueReductionMultiplier):P0}";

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

                row.Add(new Label(slot.Day.ToString()) { style = { width = 110, unityFontStyleAndWeight = FontStyle.Bold } });

                var dropType = new DropdownField(typeNames, (int)slot.Type) { style = { width = 200, marginRight = 10 } };
                dropType.RegisterValueChangedCallback(evt =>
                {
                    if (Enum.TryParse(evt.newValue, out TrainingType t))
                    {
                        slot.Type = t;
                        _host.AutoSave();
                    }
                });

                var dropIntensity = new DropdownField(intensityNames, (int)slot.Intensity) { style = { width = 140, marginRight = 10 } };
                dropIntensity.RegisterValueChangedCallback(evt =>
                {
                    if (Enum.TryParse(evt.newValue, out TrainingIntensity inten))
                    {
                        slot.Intensity = inten;
                        _host.AutoSave();
                    }
                });

                int mapIdx = Mathf.Max(0, mapPool.IndexOf(slot.TargetMapId));
                var dropMap = new DropdownField("Карта", mapPool, mapIdx) { style = { width = 220 } };
                dropMap.RegisterValueChangedCallback(evt =>
                {
                    slot.TargetMapId = evt.newValue;
                    _host.AutoSave();
                });

                row.Add(dropType);
                row.Add(dropIntensity);
                row.Add(dropMap);
                _trainingScheduleScroll.Add(row);
            }
        }

        private void OnStartBootcamp(int days)
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;

            TrainingService.StartBootcamp(session.State, session.State.PlayerOrgId, session.CurrentDate, days, out string msg);
            _notify(msg);
            _onStateMutated();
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
            _notify($"Тактика обновлена по схеме карты ({kind}): T={cfg.DefaultCallT}, CT={cfg.DefaultCallCT}");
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
            _notify($"Пресет '{preset.Name}' сохранён.");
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
                    _notify($"Применён пресет '{preset.Name}' на карту {_dropTacticMap.value}.");
                })
                {
                    text = $"{preset.Name}\nT: {preset.Config.DefaultCallT} | CT: {preset.Config.DefaultCallCT} | Eco: {preset.Config.EconomyStyle}"
                };
                btn.AddToClassList("csm-card");
                btn.style.unityTextAlign = TextAnchor.MiddleLeft;
                _tacticPresetsScroll.Add(btn);
            }
        }

        private void RefreshStaff()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _orgStaffScroll == null) return;

            string orgId = session.State.PlayerOrgId;
            StaffModifierSummary mods = StaffService.GetModifiers(session.State, orgId);
            _staffModifiersLabel.text =
                $"Бонусы штата: Тренировка {mods.TrainingEfficiencyMultiplier:P0} | Тактика +{mods.TacticsBonus:F1} | " +
                $"Скаут x{mods.ScoutingSpeedMultiplier:F1} | Скидка переговоров {mods.NegotiationDiscount:P0} | Усталость x{mods.FatigueReductionMultiplier:F2}";

            _orgStaffScroll.Clear();
            List<StaffMember> myStaff = StaffService.GetOrganizationStaff(session.State, orgId);
            for (int i = 0; i < myStaff.Count; i++)
            {
                StaffMember s = myStaff[i];
                string capturedId = s.Id;
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.Add(new Label($"{s.FullName}  [{s.Role}]  Skill {s.Skill:F0}") { style = { unityFontStyleAndWeight = FontStyle.Bold } });
                card.Add(new Label($"{s.Specialization}  |  ЗП: ${s.MonthlySalary:N0}/мес") { style = { fontSize = 11 } });
                var fireBtn = new Button(() =>
                {
                    StaffService.FireStaff(session.State, orgId, capturedId);
                    _notify($"Специалист {s.FullName} уволен.");
                    _onStateMutated();
                }) { text = "Уволить" };
                fireBtn.AddToClassList("csm-button");
                fireBtn.style.marginTop = 6;
                card.Add(fireBtn);
                _orgStaffScroll.Add(card);
            }

            _marketStaffScroll.Clear();
            List<StaffMember> freeStaff = StaffService.GetFreeAgentStaff(session.State);
            int limit = Mathf.Min(35, freeStaff.Count);
            for (int i = 0; i < limit; i++)
            {
                StaffMember s = freeStaff[i];
                string capturedId = s.Id;
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.Add(new Label($"{s.FullName}  [{s.Role}]  Skill {s.Skill:F0}") { style = { unityFontStyleAndWeight = FontStyle.Bold } });
                card.Add(new Label($"{s.Specialization}  |  Опыт: {s.ExperienceYears} л.  |  ЗП: ${s.MonthlySalary:N0}/мес") { style = { fontSize = 11 } });
                var hireBtn = new Button(() =>
                {
                    StaffService.HireStaff(session.State, orgId, capturedId, out string msg);
                    _notify(msg);
                    _onStateMutated();
                }) { text = "Нанять" };
                hireBtn.AddToClassList("csm-button");
                hireBtn.AddToClassList("csm-button--primary");
                hireBtn.style.marginTop = 6;
                card.Add(hireBtn);
                _marketStaffScroll.Add(card);
            }
        }
    }
}
