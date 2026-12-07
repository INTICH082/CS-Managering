using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Players;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for Squad management, Free Agents browser, explicit starter-bench swaps, and HLTV-style Player Profile.
    /// </summary>
    public sealed class SquadPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onStateMutated;
        private readonly Action<string> _openPlayerInTransfers;

        private Label _squadHeaderTitle;
        private Button _btnMyTeam;
        private Button _btnFreeAgents;
        private VisualElement _evalKpiRow;
        private DropdownField _dropRoleFilter;
        private DropdownField _dropSort;
        private ScrollView _squadListScroll;

        private VisualElement _profileHeaderHost;
        private VisualElement _hltvStrip;
        private VisualElement _awardsHost;
        private RadarChartElement _radarChart;
        private VisualElement _swHost;
        private Button _btnTabHltv;
        private Button _btnTabGameplay;
        private Button _btnTabMental;
        private Button _btnTabCareer;
        private ScrollView _profileScroll;

        private string _inspectedTeamId;
        private bool _showingFreeAgents;
        private string _selectedPlayerId;
        private int _profileTab; // 0 = HLTV & Matches, 1 = Gameplay, 2 = Mental & Roles, 3 = Career & Awards

        public SquadPresenter(
            CampaignServiceHost host,
            UiOverlayService overlay,
            Action onStateMutated,
            Action<string> openPlayerInTransfers)
        {
            _host = host;
            _overlay = overlay;
            _onStateMutated = onStateMutated;
            _openPlayerInTransfers = openPlayerInTransfers;
        }

        public void Bind(VisualElement root)
        {
            _squadHeaderTitle = root.Q<Label>("SquadHeaderTitle");
            _btnMyTeam = root.Q<Button>("BtnSquadShowMyTeam");
            _btnFreeAgents = root.Q<Button>("BtnSquadShowFreeAgents");
            _evalKpiRow = root.Q<VisualElement>("SquadEvalKpiRow");
            _dropRoleFilter = root.Q<DropdownField>("DropSquadRoleFilter");
            _dropSort = root.Q<DropdownField>("DropSquadSort");
            _squadListScroll = root.Q<ScrollView>("SquadListScroll");

            _profileHeaderHost = root.Q<VisualElement>("PlayerProfileHeaderHost");
            _hltvStrip = root.Q<VisualElement>("PlayerProfileHltvStrip");
            _awardsHost = root.Q<VisualElement>("PlayerProfileAwardsHost");
            VisualElement radarHost = root.Q<VisualElement>("PlayerProfileRadarHost");
            if (radarHost != null)
            {
                _radarChart = new RadarChartElement(148f);
                radarHost.Add(_radarChart);
            }
            _swHost = root.Q<VisualElement>("PlayerProfileSwHost");
            _btnTabHltv = root.Q<Button>("BtnProfileTabHltv");
            _btnTabGameplay = root.Q<Button>("BtnProfileTabGameplay");
            _btnTabMental = root.Q<Button>("BtnProfileTabMental");
            _btnTabCareer = root.Q<Button>("BtnProfileTabCareer");
            _profileScroll = root.Q<ScrollView>("PlayerProfileScroll");

            UiFonts.ApplyDisplay(_squadHeaderTitle, bold: true);

            var roleChoices = new List<string> { "All Roles" };
            roleChoices.AddRange(Enum.GetNames(typeof(PlayerRole)));
            _dropRoleFilter.choices = roleChoices;
            _dropRoleFilter.index = 0;

            _dropSort.choices = new List<string> { "OVR", "Potential", "Age", "Form", "Value" };
            _dropSort.index = 0;

            _dropRoleFilter.RegisterValueChangedCallback(_ => Refresh());
            _dropSort.RegisterValueChangedCallback(_ => Refresh());

            _btnMyTeam.clicked += () =>
            {
                _showingFreeAgents = false;
                _inspectedTeamId = null;
                Refresh();
            };
            _btnFreeAgents.clicked += () =>
            {
                _showingFreeAgents = true;
                Refresh();
            };

            if (_btnTabHltv != null) _btnTabHltv.clicked += () => SwitchProfileTab(0);
            _btnTabGameplay.clicked += () => SwitchProfileTab(1);
            _btnTabMental.clicked += () => SwitchProfileTab(2);
            _btnTabCareer.clicked += () => SwitchProfileTab(3);

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_squadHeaderTitle == null) return;
            _btnMyTeam.text = Loc.Get("squad.my_team");
            _btnFreeAgents.text = Loc.Get("squad.free_agents");
            _dropRoleFilter.label = Loc.Get("common.role");
            _dropSort.label = Loc.Get("common.sort");
            if (_btnTabHltv != null) _btnTabHltv.text = Loc.Get("squad.tab_hltv");
            _btnTabGameplay.text = Loc.Get("squad.tab_gameplay");
            _btnTabMental.text = Loc.Get("squad.tab_mental");
            _btnTabCareer.text = Loc.Get("squad.tab_career");
            Refresh();
        }

        public void InspectTeam(string teamId)
        {
            _showingFreeAgents = false;
            _inspectedTeamId = teamId;
            _selectedPlayerId = null;
            Refresh();
        }

        public void InspectOwnPlayer(string playerId)
        {
            InspectPlayer(playerId);
        }

        public void InspectPlayer(string playerId)
        {
            CampaignSession session = _host.ActiveSession;
            Player p = session?.State.Players.Find(x => string.Equals(x.Id, playerId, StringComparison.Ordinal));
            if (p != null)
            {
                if (string.IsNullOrEmpty(p.TeamId))
                {
                    _showingFreeAgents = true;
                    _inspectedTeamId = null;
                }
                else
                {
                    Organization ownOrg = session.GetPlayerOrganization();
                    string myTeamId = ownOrg != null && ownOrg.TeamIds.Count > 0 ? ownOrg.TeamIds[0] : null;
                    _showingFreeAgents = false;
                    _inspectedTeamId = string.Equals(p.TeamId, myTeamId, StringComparison.Ordinal) ? null : p.TeamId;
                }
            }
            else
            {
                _showingFreeAgents = false;
                _inspectedTeamId = null;
            }

            _selectedPlayerId = playerId;
            Refresh();
        }

        public void Refresh()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _squadListScroll == null) return;

            _squadListScroll.Clear();
            _evalKpiRow.Clear();

            Organization playerOrg = session.GetPlayerOrganization();
            string myTeamId = playerOrg != null && playerOrg.TeamIds.Count > 0 ? playerOrg.TeamIds[0] : null;

            SetSegActive(_btnMyTeam, !_showingFreeAgents);
            SetSegActive(_btnFreeAgents, _showingFreeAgents);

            if (_showingFreeAgents)
            {
                _squadHeaderTitle.text = Loc.Get("squad.title_fa");
                List<Player> freeAgents = FilterAndSort(TeamRosterService.GetFreeAgents(session.State, 120), session.CurrentDate);
                _evalKpiRow.Add(UiWidgets.CreateKpiTile("FREE AGENTS", freeAgents.Count.ToString(), "Available pool", isLast: true));

                for (int i = 0; i < Mathf.Min(60, freeAgents.Count); i++)
                {
                    AddPlayerCard(session, freeAgents[i], null, isOwnTeam: false);
                }

                if (freeAgents.Count > 0 && (string.IsNullOrEmpty(_selectedPlayerId) || !freeAgents.Exists(p => p.Id == _selectedPlayerId)))
                {
                    _selectedPlayerId = freeAgents[0].Id;
                }
                RefreshProfile(session);
                return;
            }

            string targetTeamId = string.IsNullOrEmpty(_inspectedTeamId) ? myTeamId : _inspectedTeamId;
            Team targetTeam = session.State.Teams.Find(t => string.Equals(t.Id, targetTeamId, StringComparison.Ordinal));
            if (targetTeam == null) return;

            bool isOwnTeam = string.Equals(targetTeam.Id, myTeamId, StringComparison.Ordinal);
            _squadHeaderTitle.text = isOwnTeam
                ? Loc.Get("squad.title")
                : Loc.Format("squad.title_rival", targetTeam.Name.ToUpperInvariant(), targetTeam.Tag);

            TeamEvaluationSummary eval = TeamRosterService.EvaluateTeam(session.State, targetTeam);
            _evalKpiRow.Add(UiWidgets.CreateKpiTile("EFFECTIVE OVR", $"{eval.EffectiveRating:F1}", $"Avg {eval.AverageStarterRating:F1}", accentOverride: new Color(0.96f, 0.62f, 0.04f)));
            _evalKpiRow.Add(UiWidgets.CreateKpiTile("SYNERGY", $"{targetTeam.TeamSynergy:F0}%", null, accentOverride: new Color(0.22f, 0.74f, 0.97f)));
            _evalKpiRow.Add(UiWidgets.CreateKpiTile("CORE ROLES", $"IGL: {(eval.HasIgl ? "OK" : "NO")} · AWP: {(eval.HasAwper ? "OK" : "NO")}", null, isLast: true));

            if (!isOwnTeam)
            {
                Organization rivalOrg = session.State.Organizations.Find(o => string.Equals(o.Id, targetTeam.OrganizationId, StringComparison.Ordinal));
                if (rivalOrg?.AiProfile != null)
                {
                    var aiCard = new VisualElement();
                    aiCard.AddToClassList("csm-card");
                    aiCard.AddToClassList("csm-card--ct-left");
                    aiCard.Add(new Label(Loc.Get("squad.ai_strategy")) { style = { unityFontStyleAndWeight = FontStyle.Bold, fontSize = 11 } });
                    var aiMeta = new Label($"{rivalOrg.AiProfile.Goal} · {rivalOrg.AiProfile.TransferPolicy} · {rivalOrg.AiProfile.FinancialStrategy} · Budget ${rivalOrg.Balance:N0}");
                    aiMeta.AddToClassList("csm-label-muted");
                    aiMeta.AddToClassList("csm-text-wrap");
                    aiCard.Add(aiMeta);
                    _squadListScroll.Add(aiCard);
                }
            }

            List<Player> allPlayers = FilterAndSort(TeamRosterService.GetTeamPlayers(session.State, targetTeam.Id), session.CurrentDate);
            var starters = new List<(Player P, TeamRoleSlot Slot)>();
            var bench = new List<Player>();

            for (int i = 0; i < allPlayers.Count; i++)
            {
                Player p = allPlayers[i];
                TeamRoleSlot slot = targetTeam.StarterSlots.Find(s => string.Equals(s.PlayerId, p.Id, StringComparison.Ordinal));
                if (slot != null) starters.Add((p, slot));
                else bench.Add(p);
            }

            _squadListScroll.Add(UiWidgets.CreateSectionHeader(Loc.Format("squad.starters", starters.Count)));
            for (int i = 0; i < starters.Count; i++)
            {
                AddPlayerCard(session, starters[i].P, starters[i].Slot, isOwnTeam);
            }

            if (bench.Count > 0)
            {
                _squadListScroll.Add(UiWidgets.CreateSectionHeader(Loc.Format("squad.bench", bench.Count)));
                for (int i = 0; i < bench.Count; i++)
                {
                    AddPlayerCard(session, bench[i], null, isOwnTeam);
                }
            }

            if (allPlayers.Count > 0 && (string.IsNullOrEmpty(_selectedPlayerId) || !allPlayers.Exists(p => p.Id == _selectedPlayerId)))
            {
                _selectedPlayerId = allPlayers[0].Id;
            }

            RefreshProfile(session);
        }

        private List<Player> FilterAndSort(List<Player> source, GameDate now)
        {
            var list = new List<Player>();
            bool filterRole = _dropRoleFilter != null && _dropRoleFilter.index > 0;
            PlayerRole targetRole = filterRole ? (PlayerRole)(_dropRoleFilter.index - 1) : PlayerRole.Rifler;

            for (int i = 0; i < source.Count; i++)
            {
                if (filterRole && source[i].PrimaryRole != targetRole && source[i].SecondaryRole != targetRole) continue;
                list.Add(source[i]);
            }

            int sortIdx = _dropSort != null ? _dropSort.index : 0;
            list.Sort((a, b) =>
            {
                switch (sortIdx)
                {
                    case 1: return b.Potential.CompareTo(a.Potential);
                    case 2: return now.CalculateAge(GameDate.Parse(a.BirthDateIso)).CompareTo(now.CalculateAge(GameDate.Parse(b.BirthDateIso)));
                    case 3: return b.CurrentForm.CompareTo(a.CurrentForm);
                    case 4: return b.MarketValue.CompareTo(a.MarketValue);
                    default: return b.OverallRating.CompareTo(a.OverallRating);
                }
            });

            return list;
        }

        private void AddPlayerCard(CampaignSession session, Player p, TeamRoleSlot slot, bool isOwnTeam)
        {
            int age = session.CurrentDate.CalculateAge(GameDate.Parse(p.BirthDateIso));
            PlayerRole displayRole = slot != null ? slot.AssignedRole : p.PrimaryRole;
            float roleRating = PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, displayRole);

            Organization club = session.State.Organizations.Find(o => o.Id == p.OrganizationId);

            var card = new VisualElement();
            card.AddToClassList("csm-card");
            card.AddToClassList("csm-card--interactive");
            if (string.Equals(_selectedPlayerId, p.Id, StringComparison.Ordinal))
            {
                card.AddToClassList("csm-card--selected");
            }

            var topRow = new VisualElement();
            topRow.AddToClassList("csm-row");
            topRow.AddToClassList("csm-space-between");

            var selectHit = new Button(() =>
            {
                _selectedPlayerId = p.Id;
                Refresh();
            });
            selectHit.AddToClassList("csm-card-hitarea");
            selectHit.AddToClassList("csm-grow");
            selectHit.style.flexDirection = FlexDirection.Row;
            selectHit.style.alignItems = Align.Center;

            var av = new PlayerAvatarElement(42f);
            av.SetPlayer(p.Id, p.PortraitId, p.Nickname, p.Nationality, club?.Colors);
            av.style.marginRight = 10;

            var textCol = new VisualElement();
            textCol.AddToClassList("csm-grow");

            var nameLine = new VisualElement();
            nameLine.AddToClassList("csm-row");
            var nickLbl = new Label(p.Nickname);
            nickLbl.AddToClassList("csm-label-bold");
            nickLbl.style.marginRight = 6;
            nameLine.Add(nickLbl);
            nameLine.Add(UiWidgets.CreateRoleBadge(displayRole));

            var subLbl = new Label($"{p.FirstName} {p.LastName} · {age} y/o · Form {p.CurrentForm:F0} · Fat {p.Fatigue:F0}%");
            subLbl.AddToClassList("csm-label-dim");
            subLbl.style.marginTop = 2;

            textCol.Add(nameLine);
            textCol.Add(subLbl);

            selectHit.Add(av);
            selectHit.Add(textCol);

            var ovrBadge = new Label($"OVR {roleRating:F0}");
            ovrBadge.AddToClassList("csm-badge");
            ovrBadge.AddToClassList("csm-badge--accent");
            ovrBadge.style.marginRight = 0;
            UiFonts.ApplyMono(ovrBadge, bold: true);

            topRow.Add(selectHit);
            topRow.Add(ovrBadge);
            card.Add(topRow);

            if (isOwnTeam && slot != null)
            {
                var actionRow = new VisualElement();
                actionRow.AddToClassList("csm-row");
                actionRow.AddToClassList("csm-space-between");
                actionRow.style.marginTop = 6;

                var roleNames = new List<string>(Enum.GetNames(typeof(PlayerRole)));
                var roleDrop = new DropdownField(Loc.Get("common.role"), roleNames, (int)slot.AssignedRole);
                roleDrop.AddToClassList("csm-input");
                roleDrop.style.width = 230;
                roleDrop.style.marginBottom = 0;
                string capturedPid = p.Id;
                string capturedTid = p.TeamId;
                roleDrop.RegisterValueChangedCallback(evt =>
                {
                    if (Enum.TryParse(evt.newValue, out PlayerRole newRole))
                    {
                        TeamRosterService.SetStarterRole(session.State, capturedTid, capturedPid, newRole);
                        _host.AutoSave();
                        Refresh();
                    }
                });

                var valLbl = new Label($"${p.MarketValue:N0}");
                valLbl.AddToClassList("csm-label-muted");
                UiFonts.ApplyMono(valLbl);

                actionRow.Add(roleDrop);
                actionRow.Add(valLbl);
                card.Add(actionRow);
            }
            else if (isOwnTeam && slot == null)
            {
                string capturedSubId = p.Id;
                string capturedTeamId = p.TeamId;
                var promoteBtn = new Button(() => PromptSwapStarter(session, capturedTeamId, p))
                {
                    text = Loc.Get("squad.promote_btn")
                };
                promoteBtn.AddToClassList("csm-button");
                promoteBtn.AddToClassList("csm-button--sm");
                promoteBtn.AddToClassList("csm-button--ct");
                promoteBtn.style.marginTop = 6;
                promoteBtn.style.alignSelf = Align.FlexStart;
                card.Add(promoteBtn);
            }

            _squadListScroll.Add(card);
        }

        private void PromptSwapStarter(CampaignSession session, string teamId, Player benchPlayer)
        {
            Team myTeam = session.GetPlayerMainTeam();
            if (myTeam == null) return;

            if (myTeam.StarterSlots.Count < 5)
            {
                if (TeamRosterService.PromoteSubToStarter(session.State, teamId, benchPlayer.Id, null))
                {
                    _overlay.ShowToast($"{benchPlayer.Nickname} -> Starters", ToastKind.Success);
                    _onStateMutated?.Invoke();
                }
                return;
            }

            var choices = new List<(string Label, string Sub, Action OnSelect)>();
            for (int i = 0; i < myTeam.StarterSlots.Count; i++)
            {
                TeamRoleSlot s = myTeam.StarterSlots[i];
                Player starter = session.State.Players.Find(x => x.Id == s.PlayerId);
                if (starter == null) continue;
                string capturedStarterId = starter.Id;
                choices.Add((
                    $"{starter.Nickname} ({s.AssignedRole})",
                    $"OVR {starter.OverallRating:F0}",
                    () =>
                    {
                        if (TeamRosterService.PromoteSubToStarter(session.State, teamId, benchPlayer.Id, capturedStarterId))
                        {
                            _overlay.ShowToast($"{benchPlayer.Nickname} <-> {starter.Nickname}", ToastKind.Success);
                            _onStateMutated?.Invoke();
                        }
                    }));
            }

            _overlay.ShowCustomChoiceModal(
                Loc.Get("squad.swap_title"),
                Loc.Format("squad.swap_desc", benchPlayer.Nickname),
                choices);
        }

        private void SwitchProfileTab(int tab)
        {
            _profileTab = tab;
            SetSegActive(_btnTabHltv, tab == 0);
            SetSegActive(_btnTabGameplay, tab == 1);
            SetSegActive(_btnTabMental, tab == 2);
            SetSegActive(_btnTabCareer, tab == 3);
            if (_host.ActiveSession != null) RefreshProfile(_host.ActiveSession);
        }

        private void RefreshProfile(CampaignSession session)
        {
            if (_profileHeaderHost == null || _profileScroll == null) return;

            _profileHeaderHost.Clear();
            _hltvStrip?.Clear();
            _awardsHost?.Clear();
            _swHost.Clear();
            _profileScroll.Clear();

            Player p = session.State.Players.Find(x => string.Equals(x.Id, _selectedPlayerId, StringComparison.Ordinal));
            if (p == null)
            {
                _radarChart?.SetPlayer(null);
                _profileHeaderHost.Add(new Label(Loc.Get("squad.select_hint")) { style = { color = new StyleColor(new Color(0.6f, 0.67f, 0.75f)) } });
                return;
            }

            Organization club = session.State.Organizations.Find(o => o.Id == p.OrganizationId);
            int age = session.CurrentDate.CalculateAge(GameDate.Parse(p.BirthDateIso));
            PlayerCareerStats cs = p.CareerStats ?? new PlayerCareerStats();
            float r20 = cs.MapsPlayed > 0 ? cs.Rating20 : 1.00f;

            // HLTV Header Card (Portrait + Bio + Club Badge + OVR)
            var hdrCard = new VisualElement();
            hdrCard.AddToClassList("csm-well");
            hdrCard.style.flexDirection = FlexDirection.Row;
            hdrCard.style.alignItems = Align.Center;
            hdrCard.style.justifyContent = Justify.SpaceBetween;
            if (club?.Colors != null && ColorUtility.TryParseHtmlString(club.Colors.PrimaryHex, out Color clubAccent))
            {
                hdrCard.style.borderLeftWidth = 3;
                hdrCard.style.borderLeftColor = clubAccent;
            }

            var left = new VisualElement();
            left.AddToClassList("csm-row");
            left.AddToClassList("csm-grow");

            var avatar = new PlayerAvatarElement(74f);
            avatar.SetPlayer(p.Id, p.PortraitId, p.Nickname, p.Nationality, club?.Colors);
            avatar.style.marginRight = 12;

            var bio = new VisualElement();
            bio.AddToClassList("csm-grow");

            var nameRow = new VisualElement();
            nameRow.AddToClassList("csm-row");
            nameRow.AddToClassList("csm-wrap");
            var nickLbl = new Label(p.Nickname);
            nickLbl.AddToClassList("csm-title-display");
            nickLbl.style.fontSize = 18;
            nickLbl.style.marginRight = 8;
            UiFonts.ApplyDisplay(nickLbl, bold: true);
            nameRow.Add(nickLbl);

            Label roleBadge1 = UiWidgets.CreateRoleBadge(p.PrimaryRole);
            _overlay.BindTooltip(roleBadge1, GetRoleTooltipKey(p.PrimaryRole), isLocKey: true);
            nameRow.Add(roleBadge1);
            if (p.SecondaryRole != p.PrimaryRole)
            {
                Label roleBadge2 = UiWidgets.CreateRoleBadge(p.SecondaryRole);
                _overlay.BindTooltip(roleBadge2, GetRoleTooltipKey(p.SecondaryRole), isLocKey: true);
                nameRow.Add(roleBadge2);
            }

            string clubLine = club != null ? $"{club.Name} [{club.Tag}]" : "Free Agent";
            var sub1 = new Label($"{p.FirstName} {p.LastName} · {p.Nationality} · {Loc.Format("squad.age_years", age)} · {clubLine}");
            sub1.AddToClassList("csm-label-muted");
            sub1.AddToClassList("csm-text-wrap");
            sub1.style.fontSize = 11;

            string contractStr = p.Status == RosterStatus.FreeAgent
                ? Loc.Get("squad.contract_fa")
                : $"${p.Contract.MonthlySalary:N0}{Loc.Get("common.per_month")} · Buyout ${p.Contract.BuyoutClause:N0} · {p.Contract.ExpiryDateIso}";
            var sub2 = new Label($"{contractStr}  |  POT {p.Potential:F0}  |  ${p.MarketValue:N0}");
            sub2.AddToClassList("csm-label-dim");
            sub2.AddToClassList("csm-text-wrap");
            UiFonts.ApplyMono(sub2);
            _overlay.BindTooltip(sub2, "tt.potential", isLocKey: true);

            bio.Add(nameRow);
            bio.Add(sub1);
            bio.Add(sub2);

            left.Add(avatar);
            left.Add(bio);

            var rightCol = new VisualElement();
            rightCol.style.alignItems = Align.FlexEnd;

            if (club != null)
            {
                var clubBadge = new ClubBadgeElement(28f);
                clubBadge.SetClub(club.Id, club.LogoPresetId, club.Tag, club.Colors);
                clubBadge.style.marginBottom = 4;
                rightCol.Add(clubBadge);
            }

            var ovrLbl = new Label($"OVR {p.OverallRating:F0}");
            ovrLbl.style.fontSize = 14;
            ovrLbl.style.color = new StyleColor(new Color(0.96f, 0.62f, 0.04f));
            UiFonts.ApplyMono(ovrLbl, bold: true);

            var negBtn = new Button(() => _openPlayerInTransfers?.Invoke(p.Id)) { text = Loc.Get("squad.negotiate") };
            negBtn.AddToClassList("csm-button");
            negBtn.AddToClassList("csm-button--sm");
            negBtn.style.marginRight = 0;
            negBtn.style.marginTop = 4;

            rightCol.Add(ovrLbl);
            rightCol.Add(negBtn);

            hdrCard.Add(left);
            hdrCard.Add(rightCol);
            _profileHeaderHost.Add(hdrCard);

            // HLTV Key Performance Strip
            if (_hltvStrip != null)
            {
                Color ratingCol = r20 >= 1.15f
                    ? new Color(0.13f, 0.77f, 0.37f)
                    : (r20 >= 1.00f ? new Color(0.96f, 0.62f, 0.04f) : new Color(0.94f, 0.32f, 0.32f));

                AddCompactHltvTile(_hltvStrip, "RATING 2.0", cs.MapsPlayed > 0 ? $"{r20:F2}" : "—", ratingCol, "tt.rating", isLast: false);
                AddCompactHltvTile(_hltvStrip, "DPR", cs.MapsPlayed > 0 ? $"{cs.Dpr:F2}" : "—", new Color(0.22f, 0.74f, 0.97f), null, isLast: false);
                AddCompactHltvTile(_hltvStrip, "KAST", cs.MapsPlayed > 0 ? $"{cs.KastPercent:F1}%" : "—", new Color(0.22f, 0.74f, 0.97f), "tt.kast", isLast: false);
                AddCompactHltvTile(_hltvStrip, "IMPACT", cs.MapsPlayed > 0 ? $"{cs.Impact:F2}" : "—", new Color(0.96f, 0.62f, 0.04f), null, isLast: false);
                AddCompactHltvTile(_hltvStrip, "ADR", cs.MapsPlayed > 0 ? $"{cs.Adr:F1}" : "—", new Color(0.13f, 0.77f, 0.37f), "tt.adr", isLast: false);
                AddCompactHltvTile(_hltvStrip, "KPR", cs.MapsPlayed > 0 ? $"{cs.Kpr:F2}" : "—", new Color(0.82f, 0.87f, 0.94f), null, isLast: true);
            }

            // Trophy & Medal Showcase Bar (always compactly visible at top of HLTV profile)
            if (_awardsHost != null && p.Awards != null && p.Awards.Count > 0)
            {
                int majorCount = 0;
                int trophyCount = 0;
                int mvpCount = 0;
                int evpCount = 0;
                int top20Count = 0;
                int bestTop20 = 99;
                for (int i = 0; i < p.Awards.Count; i++)
                {
                    PlayerAwardEntry aw = p.Awards[i];
                    if (aw.Kind == PlayerAwardKind.MajorTrophy) majorCount++;
                    else if (aw.Kind == PlayerAwardKind.TournamentTrophy) trophyCount++;
                    else if (aw.Kind == PlayerAwardKind.MvpMedal) mvpCount++;
                    else if (aw.Kind == PlayerAwardKind.EvpMedal) evpCount++;
                    else if (aw.Kind == PlayerAwardKind.HltvTop20)
                    {
                        top20Count++;
                        if (aw.Placement > 0 && aw.Placement < bestTop20) bestTop20 = aw.Placement;
                    }
                }

                void AddMedalPill(string text, string cls, string tipBody)
                {
                    var pill = new Label(text);
                    pill.AddToClassList("csm-badge");
                    pill.AddToClassList(cls);
                    pill.style.marginBottom = 3;
                    UiFonts.ApplyMono(pill, bold: true);
                    if (!string.IsNullOrEmpty(tipBody)) _overlay.BindTooltip(pill, tipBody, isLocKey: false);
                    _awardsHost.Add(pill);
                }

                if (majorCount > 0) AddMedalPill($"★ MAJOR x{majorCount}", "csm-badge--accent", "Valve Major Champion titles won.");
                if (trophyCount > 0) AddMedalPill($"TROPHY x{trophyCount}", "csm-badge--success", "Tournament titles won across career.");
                if (mvpCount > 0) AddMedalPill($"MVP x{mvpCount}", "csm-badge--accent", "HLTV Tournament Most Valuable Player medals.");
                if (evpCount > 0) AddMedalPill($"EVP x{evpCount}", "csm-badge--ct", "Exceptionally Valuable Player honors.");
                if (top20Count > 0) AddMedalPill($"TOP 20 x{top20Count} (Best #{bestTop20})", "csm-badge--t", "Annual HLTV Top 20 Players of the Year appearances.");
            }

            // Toggle Radar & S/W visibility cleanly by active tab so Gameplay has radar while HLTV/Career have full scroll height
            VisualElement radarHost = _radarChart?.parent;
            if (radarHost != null)
            {
                if (_profileTab == 1) radarHost.RemoveFromClassList("csm-hidden");
                else radarHost.AddToClassList("csm-hidden");
            }
            if (_profileTab == 1) _swHost.RemoveFromClassList("csm-hidden");
            else _swHost.AddToClassList("csm-hidden");

            _radarChart?.SetPlayer(p);

            // Strengths & Weaknesses Chips (for Gameplay tab)
            List<string> strengths = PlayerRatingCalculator.ExtractTopStrengths(p.Gameplay);
            List<string> weaknesses = PlayerRatingCalculator.ExtractWeaknesses(p.Gameplay);
            var swRow = new VisualElement();
            swRow.AddToClassList("csm-row");
            swRow.AddToClassList("csm-wrap");
            for (int i = 0; i < strengths.Count; i++)
            {
                var chip = new Label($"+ {strengths[i]}");
                chip.AddToClassList("csm-badge");
                chip.AddToClassList("csm-badge--success");
                chip.style.marginBottom = 3;
                swRow.Add(chip);
            }
            for (int i = 0; i < weaknesses.Count; i++)
            {
                var chip = new Label($"- {weaknesses[i]}");
                chip.AddToClassList("csm-badge");
                chip.AddToClassList("csm-badge--danger");
                chip.style.marginBottom = 3;
                swRow.Add(chip);
            }
            _swHost.Add(swRow);

            // Sub-tab Content
            if (_profileTab == 0)
            {
                BuildHltvOverviewTab(p, cs);
            }
            else if (_profileTab == 1)
            {
                BuildTwoColStatBlock(_profileScroll, new (string Label, float Val, string Tip)[]
                {
                    ("Aim", p.Gameplay.Aim, "tt.stat_aim"),
                    ("Reflexes", p.Gameplay.Reflexes, "tt.stat_reflexes"),
                    ("Movement", p.Gameplay.Movement, "tt.stat_movement"),
                    ("Crosshair", p.Gameplay.CrosshairPlacement, "tt.stat_crosshair"),
                    ("Game Sense", p.Gameplay.GameSense, "tt.stat_gamesense"),
                    ("Positioning", p.Gameplay.Positioning, "tt.stat_positioning"),
                    ("Utility", p.Gameplay.UtilityUsage, "tt.stat_utility"),
                    ("Clutch", p.Gameplay.Clutch, "tt.stat_clutch"),
                    ("Entry", p.Gameplay.EntryFragging, "tt.stat_entry"),
                    ("Trading", p.Gameplay.Trading, "tt.stat_trading"),
                    ("Comms", p.Gameplay.Communication, "tt.stat_comm"),
                    ("Consistency", p.Gameplay.Consistency, "tt.stat_consistency"),
                    ("Adaptability", p.Gameplay.Adaptability, "tt.stat_adaptability"),
                    ("Form", p.CurrentForm, "tt.rating")
                });
            }
            else if (_profileTab == 2)
            {
                _profileScroll.Add(UiWidgets.CreateSectionHeader("CONDITION & MENTAL"));
                BuildTwoColStatBlock(_profileScroll, new (string Label, float Val, string Tip)[]
                {
                    ("Morale", p.Morale, "tt.stat_motivation"),
                    ("Fatigue", p.Fatigue, "tt.fatigue"),
                    ("Confidence", p.Mental.Confidence, "tt.stat_confidence"),
                    ("Discipline", p.Mental.Discipline, "tt.stat_discipline"),
                    ("Leadership", p.Mental.Leadership, "tt.stat_leadership"),
                    ("Ambition", p.Mental.Ambition, "tt.stat_ambition"),
                    ("Teamwork", p.Mental.Teamwork, "tt.stat_teamwork"),
                    ("Stress Resist", p.Mental.StressResistance, "tt.stat_stress"),
                    ("Motivation", p.Mental.Motivation, "tt.stat_motivation"),
                    ("Temperament", p.Mental.Temperament, "tt.stat_temperament")
                });

                _profileScroll.Add(UiWidgets.CreateSectionHeader("ROLE PROFICIENCIES"));
                BuildTwoColStatBlock(_profileScroll, new (string Label, float Val, string Tip)[]
                {
                    ("IGL", p.Roles.IGL, "tt.role_igl"),
                    ("AWPer", p.Roles.AWPer, "tt.role_awper"),
                    ("Entry Fragger", p.Roles.EntryFragger, "tt.role_entry"),
                    ("Support", p.Roles.Support, "tt.role_support"),
                    ("Lurker", p.Roles.Lurker, "tt.role_lurker"),
                    ("Rifler", p.Roles.Rifler, "tt.role_rifler")
                });
            }
            else
            {
                // Awards & Medals Detailed Cabinet
                _profileScroll.Add(UiWidgets.CreateSectionHeader("TROPHIES & HLTV AWARDS"));
                if (p.Awards == null || p.Awards.Count == 0)
                {
                    var emptyAw = new Label(Loc.Get("squad.awards_none"));
                    emptyAw.AddToClassList("csm-label-muted");
                    emptyAw.style.marginBottom = 8;
                    _profileScroll.Add(emptyAw);
                }
                else
                {
                    for (int i = p.Awards.Count - 1; i >= 0; i--)
                    {
                        PlayerAwardEntry aw = p.Awards[i];
                        var row = new VisualElement();
                        row.AddToClassList("csm-card");
                        row.AddToClassList(aw.Kind == PlayerAwardKind.MajorTrophy || aw.Kind == PlayerAwardKind.MvpMedal
                            ? "csm-card--accent-left"
                            : "csm-card--ct-left");
                        row.style.flexDirection = FlexDirection.Row;
                        row.style.justifyContent = Justify.SpaceBetween;
                        row.style.paddingTop = 5;
                        row.style.paddingBottom = 5;
                        row.style.marginBottom = 4;

                        var tLbl = new Label(aw.Title);
                        tLbl.AddToClassList("csm-label-bold");
                        var yLbl = new Label(aw.Year.ToString());
                        yLbl.AddToClassList("csm-badge");
                        if (aw.IsMajorOrPrestige) yLbl.AddToClassList("csm-badge--accent");
                        yLbl.style.marginRight = 0;
                        UiFonts.ApplyMono(yLbl, bold: true);

                        row.Add(tLbl);
                        row.Add(yLbl);
                        _profileScroll.Add(row);
                    }
                }

                if (p.PreferredMapIds != null && p.PreferredMapIds.Count > 0)
                {
                    _profileScroll.Add(UiWidgets.CreateSectionHeader("PREFERRED MAPS"));
                    var mapRow = new VisualElement();
                    mapRow.AddToClassList("csm-row");
                    mapRow.AddToClassList("csm-wrap");
                    for (int i = 0; i < p.PreferredMapIds.Count; i++)
                    {
                        var chip = new Label(p.PreferredMapIds[i].Replace("de_", "").ToUpperInvariant());
                        chip.AddToClassList("csm-badge");
                        chip.AddToClassList("csm-badge--ct");
                        mapRow.Add(chip);
                    }
                    _profileScroll.Add(mapRow);
                }

                _profileScroll.Add(UiWidgets.CreateSectionHeader("CAREER HISTORY"));
                if (p.CareerHistory != null && p.CareerHistory.Count > 0)
                {
                    for (int i = p.CareerHistory.Count - 1; i >= 0; i--)
                    {
                        CareerHistoryEntry ch = p.CareerHistory[i];
                        string years = ch.ToYear == 0 ? $"{ch.FromYear}–Now" : $"{ch.FromYear}–{ch.ToYear}";
                        var row = new VisualElement();
                        row.AddToClassList("csm-table-row");
                        row.Add(new Label(years) { style = { width = 95, fontSize = 11 } });
                        row.Add(new Label(ch.TeamName) { style = { flexGrow = 1, unityFontStyleAndWeight = FontStyle.Bold, fontSize = 12 } });
                        row.Add(UiWidgets.CreateRoleBadge(ch.Role));
                        var rLbl = new Label($"{ch.MapsPlayed}m · {ch.AverageRating:F2}") { style = { width = 90, unityTextAlign = TextAnchor.MiddleRight, fontSize = 11 } };
                        UiFonts.ApplyMono(rLbl);
                        row.Add(rLbl);
                        _profileScroll.Add(row);
                    }
                }
            }
        }

        private void BuildHltvOverviewTab(Player p, PlayerCareerStats cs)
        {
            _profileScroll.Add(UiWidgets.CreateSectionHeader("CAREER HLTV BREAKDOWN"));

            void AddStatLine(string leftName, string leftVal, string rightName, string rightVal)
            {
                var row = new VisualElement();
                row.AddToClassList("csm-table-row");
                row.style.justifyContent = Justify.SpaceBetween;

                var l1 = new Label(leftName) { style = { width = 110, fontSize = 11 } };
                l1.AddToClassList("csm-label-muted");
                var v1 = new Label(leftVal) { style = { width = 76, fontSize = 11 } };
                UiFonts.ApplyMono(v1, bold: true);

                var l2 = new Label(rightName) { style = { width = 110, fontSize = 11 } };
                l2.AddToClassList("csm-label-muted");
                var v2 = new Label(rightVal) { style = { width = 76, fontSize = 11, unityTextAlign = TextAnchor.MiddleRight } };
                UiFonts.ApplyMono(v2, bold: true);

                row.Add(l1); row.Add(v1); row.Add(l2); row.Add(v2);
                _profileScroll.Add(row);
            }

            AddStatLine("Maps Played", cs.MapsPlayed.ToString(), "Rounds Played", cs.RoundsPlayed.ToString());
            AddStatLine("Total Kills", cs.Kills.ToString(), "Total Deaths", cs.Deaths.ToString());
            AddStatLine("K/D Ratio", cs.MapsPlayed > 0 ? $"{cs.KdRatio:F2}" : "—", "K-D Diff", cs.KdDiff.ToString("+#;-#;0"));
            AddStatLine("Headshot %", cs.MapsPlayed > 0 ? $"{cs.HeadshotPercent:F1}%" : "—", "Clutches Won", cs.ClutchesWon.ToString());
            AddStatLine("Opening K/D", $"{cs.OpeningKills}/{cs.OpeningDeaths}", "Multi-Kill Rds", cs.MultiKillRounds.ToString());

            _profileScroll.Add(UiWidgets.CreateSectionHeader("RECENT MATCHES & FORM"));
            if (p.RecentMatches == null || p.RecentMatches.Count == 0)
            {
                var empty = new Label(Loc.Get("squad.recent_none"));
                empty.AddToClassList("csm-label-muted");
                _profileScroll.Add(empty);
                return;
            }

            for (int i = 0; i < p.RecentMatches.Count; i++)
            {
                PlayerRecentMatchEntry m = p.RecentMatches[i];
                var row = new VisualElement();
                row.AddToClassList("csm-table-row");
                if (i % 2 == 1) row.AddToClassList("csm-table-row--alt");

                var dateLbl = new Label(string.IsNullOrEmpty(m.DateIso) ? "-" : m.DateIso) { style = { width = 78, fontSize = 10.5f } };
                dateLbl.AddToClassList("csm-label-dim");
                UiFonts.ApplyMono(dateLbl);

                var vsLbl = new Label($"vs {m.OpponentTag}") { style = { width = 72, fontSize = 11, unityFontStyleAndWeight = FontStyle.Bold } };
                var mapLbl = new Label($"{m.MapName} ({m.ScoreSummary})") { style = { flexGrow = 1, fontSize = 11 } };
                mapLbl.AddToClassList(m.Won ? "csm-label-bold" : "csm-label-muted");

                var kdLbl = new Label($"{m.Kills}-{m.Deaths}") { style = { width = 56, fontSize = 11 } };
                UiFonts.ApplyMono(kdLbl);

                var rLbl = new Label($"{m.Rating:F2}") { style = { width = 46, fontSize = 11, unityTextAlign = TextAnchor.MiddleRight } };
                rLbl.style.color = new StyleColor(m.Rating >= 1.15f
                    ? new Color(0.13f, 0.77f, 0.37f)
                    : (m.Rating < 0.90f ? new Color(0.94f, 0.30f, 0.30f) : new Color(0.95f, 0.76f, 0.25f)));
                UiFonts.ApplyMono(rLbl, bold: true);

                row.Add(dateLbl);
                row.Add(vsLbl);
                row.Add(mapLbl);
                row.Add(kdLbl);
                row.Add(rLbl);
                _profileScroll.Add(row);
            }
        }

        private void AddCompactHltvTile(VisualElement parent, string label, string value, Color accent, string tipKey, bool isLast)
        {
            var tile = new VisualElement();
            tile.AddToClassList("csm-kpi-tile");
            if (isLast) tile.AddToClassList("csm-kpi-tile--last");
            tile.style.paddingTop = 5;
            tile.style.paddingBottom = 5;
            tile.style.paddingLeft = 6;
            tile.style.paddingRight = 6;
            tile.style.marginRight = isLast ? 0 : 6;
            tile.style.borderTopWidth = 2;
            tile.style.borderTopColor = accent;

            var lbl = new Label(label);
            lbl.style.fontSize = 9;
            lbl.style.color = new StyleColor(new Color(0.58f, 0.65f, 0.75f));
            UiFonts.ApplyDisplay(lbl, bold: true);

            var val = new Label(value);
            val.style.fontSize = 14;
            val.style.color = new StyleColor(accent);
            UiFonts.ApplyMono(val, bold: true);

            tile.Add(lbl);
            tile.Add(val);
            if (!string.IsNullOrEmpty(tipKey)) _overlay.BindTooltip(tile, tipKey, isLocKey: true);
            parent.Add(tile);
        }

        private void BuildTwoColStatBlock(VisualElement parent, (string Label, float Val, string Tip)[] items)
        {
            for (int i = 0; i < items.Length; i += 2)
            {
                var row = new VisualElement();
                row.AddToClassList("csm-row");
                row.style.alignItems = Align.Stretch;

                VisualElement leftBar = UiWidgets.CreateStatBar(items[i].Label, items[i].Val, _overlay, items[i].Tip);
                leftBar.style.flexGrow = 1;
                leftBar.style.flexBasis = 0;
                leftBar.style.marginRight = 10;
                row.Add(leftBar);

                if (i + 1 < items.Length)
                {
                    VisualElement rightBar = UiWidgets.CreateStatBar(items[i + 1].Label, items[i + 1].Val, _overlay, items[i + 1].Tip);
                    rightBar.style.flexGrow = 1;
                    rightBar.style.flexBasis = 0;
                    row.Add(rightBar);
                }
                else
                {
                    row.Add(new VisualElement { style = { flexGrow = 1, flexBasis = 0 } });
                }

                parent.Add(row);
            }
        }

        private static string GetRoleTooltipKey(PlayerRole role)
        {
            switch (role)
            {
                case PlayerRole.IGL: return "tt.role_igl";
                case PlayerRole.AWPer: return "tt.role_awper";
                case PlayerRole.EntryFragger: return "tt.role_entry";
                case PlayerRole.Support: return "tt.role_support";
                case PlayerRole.Lurker: return "tt.role_lurker";
                default: return "tt.role_rifler";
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
