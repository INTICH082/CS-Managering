using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for Tournaments, Visual Playoff Brackets, HLTV/VRS Rankings, and History/MVPs.
    /// </summary>
    public sealed class CompetitionsViewPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onStateMutated;
        private readonly Action<string> _inspectTeam;
        private readonly Action<TournamentFixture> _requestPlayFixture;

        private Button _btnTabTournaments;
        private Button _btnTabRankings;
        private Button _btnTabHistory;
        private VisualElement _panelTournaments;
        private VisualElement _panelRankings;
        private VisualElement _panelHistory;

        private Label _rankingsHeader;
        private VisualElement _heroMatchCard;
        private Label _nextMatchBanner;
        private Button _btnPlayNext;
        private Label _activeListTitle;
        private ScrollView _tournamentsScroll;
        private Label _detailsHeader;
        private ScrollView _detailsScroll;
        private DropdownField _dropRankRegion;
        private ScrollView _rankingsScroll;
        private ScrollView _historyScroll;

        private TournamentBracketElement _bracketElement;
        private string _selectedTournamentId;
        private int _activeTab;

        public CompetitionsViewPresenter(
            CampaignServiceHost host,
            UiOverlayService overlay,
            Action onStateMutated,
            Action<string> inspectTeam,
            Action<TournamentFixture> requestPlayFixture)
        {
            _host = host;
            _overlay = overlay;
            _onStateMutated = onStateMutated;
            _inspectTeam = inspectTeam;
            _requestPlayFixture = requestPlayFixture;
        }

        public void Bind(VisualElement root)
        {
            _rankingsHeader = root.Q<Label>("RankingsHeader");
            _btnTabTournaments = root.Q<Button>("BtnCompTabTournaments");
            _btnTabRankings = root.Q<Button>("BtnCompTabRankings");
            _btnTabHistory = root.Q<Button>("BtnCompTabHistory");
            UiFonts.ApplyDisplay(_rankingsHeader, bold: true);

            _panelTournaments = root.Q<VisualElement>("PanelCompTournaments");
            _panelRankings = root.Q<VisualElement>("PanelCompRankings");
            _panelHistory = root.Q<VisualElement>("PanelCompHistory");

            _heroMatchCard = root.Q<VisualElement>("CompHeroMatchCard");
            _nextMatchBanner = root.Q<Label>("CompNextPlayerMatchBanner");
            _btnPlayNext = root.Q<Button>("BtnCompPlayNextMatch");
            _btnPlayNext.clicked += OnPlayNextTournamentMatch;

            _activeListTitle = root.Q<Label>("CompActiveListTitle");
            _tournamentsScroll = root.Q<ScrollView>("CompTournamentsScroll");
            _detailsHeader = root.Q<Label>("CompDetailsHeader");
            _detailsScroll = root.Q<ScrollView>("CompDetailsScroll");
            _bracketElement = new TournamentBracketElement();

            _dropRankRegion = root.Q<DropdownField>("DropRankRegion");
            var regionChoices = new List<string> { "All Regions" };
            regionChoices.AddRange(Enum.GetNames(typeof(EsportsRegion)));
            _dropRankRegion.choices = regionChoices;
            _dropRankRegion.index = 0;
            _dropRankRegion.RegisterValueChangedCallback(_ => RefreshRankings());

            _rankingsScroll = root.Q<ScrollView>("RankingsScroll");
            _historyScroll = root.Q<ScrollView>("CompHistoryScroll");

            _btnTabTournaments.clicked += () => SwitchTab(0);
            _btnTabRankings.clicked += () => SwitchTab(1);
            _btnTabHistory.clicked += () => SwitchTab(2);

            _overlay.BindTooltip(_btnTabRankings, "tt.hltv", titleKeyOrText: "comp.tab_rankings");

            SwitchTab(0);
            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_rankingsHeader == null) return;
            _btnTabTournaments.text = Loc.Get("comp.tab_tournaments");
            _btnTabRankings.text = Loc.Get("comp.tab_rankings");
            _btnTabHistory.text = Loc.Get("comp.tab_history");
            _btnPlayNext.text = Loc.Get("comp.play_next");
            _activeListTitle.text = Loc.Get("comp.active_list");
            _dropRankRegion.label = Loc.Get("menu.org_region");
            RefreshAll();
        }

        public void RefreshAll()
        {
            RefreshTournaments();
            RefreshRankings();
            RefreshHistory();
        }

        private void SwitchTab(int tab)
        {
            _activeTab = tab;
            SetTabState(_panelTournaments, _btnTabTournaments, tab == 0);
            SetTabState(_panelRankings, _btnTabRankings, tab == 1);
            SetTabState(_panelHistory, _btnTabHistory, tab == 2);
        }

        private static void SetTabState(VisualElement panel, Button btn, bool active)
        {
            if (active)
            {
                panel.RemoveFromClassList("csm-hidden");
                btn.AddToClassList("csm-seg-btn--active");
            }
            else
            {
                panel.AddToClassList("csm-hidden");
                btn.RemoveFromClassList("csm-seg-btn--active");
            }
        }

        private void RefreshTournaments()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _tournamentsScroll == null) return;

            Team playerTeam = session.GetPlayerMainTeam();
            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(session.State);

            if (nextFix != null && playerTeam != null)
            {
                Team opp = session.State.Teams.Find(t => t.Id == (nextFix.TeamAId == playerTeam.Id ? nextFix.TeamBId : nextFix.TeamAId));
                _nextMatchBanner.text = $"{nextFix.Label}:  [{playerTeam.Tag}] vs [{opp?.Tag ?? "?"}]  ·  {nextFix.ScheduledDateIso} ({nextFix.Format})";
                _heroMatchCard.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _heroMatchCard.AddToClassList("csm-hidden");
            }

            _tournamentsScroll.Clear();
            List<Tournament> active = session.State.ActiveTournaments;
            for (int i = 0; i < active.Count; i++)
            {
                Tournament trn = active[i];
                string capturedId = trn.Id;
                bool isRegistered = playerTeam != null && trn.ParticipatingTeamIds.Contains(playerTeam.Id);
                bool hasInvite = session.State.PendingInvites.Exists(inv => inv.TournamentId == trn.Id && !inv.IsDeclined);

                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--interactive");
                if (string.Equals(_selectedTournamentId, capturedId, StringComparison.Ordinal))
                {
                    card.AddToClassList("csm-card--selected");
                }
                else if (trn.Tier == TournamentTier.Major)
                {
                    card.AddToClassList("csm-card--accent-left");
                }

                var hit = new Button(() =>
                {
                    _selectedTournamentId = capturedId;
                    RefreshTournaments();
                });
                hit.AddToClassList("csm-card-hitarea");

                var topRow = new VisualElement();
                topRow.AddToClassList("csm-row");
                topRow.AddToClassList("csm-space-between");

                var nameLbl = new Label(trn.Name);
                nameLbl.AddToClassList("csm-label-bold");

                var tierBadge = new Label(trn.Tier.ToString());
                tierBadge.AddToClassList("csm-badge");
                tierBadge.AddToClassList(trn.Tier == TournamentTier.Major || trn.Tier == TournamentTier.InternationalChampionship
                    ? "csm-badge--accent"
                    : "csm-badge--ct");
                tierBadge.style.marginRight = 0;

                topRow.Add(nameLbl);
                topRow.Add(tierBadge);
                hit.Add(topRow);

                var info = new Label(
                    $"{trn.Format}  ·  ${trn.PrizePool:N0}  ·  {trn.StartDateIso}  ·  {trn.Status} ({trn.ParticipatingTeamIds.Count}/{trn.MaxTeams})");
                info.AddToClassList("csm-label-muted");
                info.AddToClassList("csm-text-wrap");
                info.style.fontSize = 11;
                info.style.marginTop = 3;
                UiFonts.ApplyMono(info);
                hit.Add(info);
                card.Add(hit);

                if (trn.Status == TournamentStatus.RegistrationOpen && !isRegistered)
                {
                    var actionRow = new VisualElement();
                    actionRow.AddToClassList("csm-row");
                    actionRow.style.marginTop = 6;

                    var regBtn = new Button(() =>
                    {
                        TournamentCoordinator.AcceptInviteOrRegister(session.State, capturedId, out string msg, session.Calendar);
                        _overlay.ShowToast(msg);
                        _onStateMutated?.Invoke();
                    })
                    {
                        text = hasInvite ? Loc.Get("comp.accept_invite") : Loc.Get("comp.register")
                    };
                    regBtn.AddToClassList("csm-button");
                    regBtn.AddToClassList("csm-button--sm");
                    regBtn.AddToClassList("csm-button--primary");
                    actionRow.Add(regBtn);

                    if (hasInvite)
                    {
                        var decBtn = new Button(() =>
                        {
                            TournamentCoordinator.DeclineInvite(session.State, capturedId);
                            _overlay.ShowToast($"Declined: {trn.Name}");
                            _onStateMutated?.Invoke();
                        }) { text = Loc.Get("comp.decline") };
                        decBtn.AddToClassList("csm-button");
                        decBtn.AddToClassList("csm-button--sm");
                        actionRow.Add(decBtn);
                    }
                    card.Add(actionRow);
                }
                else if (isRegistered)
                {
                    var badge = new Label(Loc.Get("comp.registered_badge"));
                    badge.AddToClassList("csm-badge");
                    badge.AddToClassList("csm-badge--success");
                    badge.style.marginTop = 6;
                    badge.style.alignSelf = Align.FlexStart;
                    card.Add(badge);
                }

                _tournamentsScroll.Add(card);
            }

            if (string.IsNullOrEmpty(_selectedTournamentId) && active.Count > 0)
            {
                _selectedTournamentId = active[0].Id;
            }
            RefreshTournamentDetails(session);
        }

        private void RefreshTournamentDetails(CampaignSession session)
        {
            _detailsScroll.Clear();
            Tournament trn = session.State.ActiveTournaments.Find(t => t.Id == _selectedTournamentId);
            if (trn == null)
            {
                _detailsHeader.text = Loc.Get("comp.bracket_details");
                return;
            }

            _detailsHeader.text = $"{trn.Name.ToUpperInvariant()}  ·  {trn.Format}";
            Team playerTeam = session.GetPlayerMainTeam();
            string playerTeamId = playerTeam?.Id;

            // 1. Visual Playoff Bracket Tree
            _bracketElement.SetTournament(trn, session.State.Teams, playerTeamId);
            if (!_bracketElement.ClassListContains("csm-hidden"))
            {
                _detailsScroll.Add(UiWidgets.CreateSectionHeader(Loc.Get("comp.bracket")));
                _detailsScroll.Add(_bracketElement);
            }

            // 2. Structured Standings Table
            if (trn.Standings != null && trn.Standings.Count > 0)
            {
                _detailsScroll.Add(UiWidgets.CreateSectionHeader(Loc.Get("comp.standings")));
                var hdr = new VisualElement();
                hdr.AddToClassList("csm-table-header");
                hdr.Add(new Label("#") { style = { width = 32 } });
                hdr.Add(new Label("Team") { style = { flexGrow = 1 } });
                hdr.Add(new Label("W-L") { style = { width = 56 } });
                hdr.Add(new Label("RD") { style = { width = 52 } });
                hdr.Add(new Label("State") { style = { width = 54 } });
                _detailsScroll.Add(hdr);

                var sorted = new List<TournamentStandingRow>(trn.Standings);
                BracketGenerator.SortStandings(sorted);
                for (int i = 0; i < sorted.Count; i++)
                {
                    TournamentStandingRow r = sorted[i];
                    var row = new VisualElement();
                    row.AddToClassList("csm-table-row");
                    if (i % 2 == 1) row.AddToClassList("csm-table-row--alt");
                    if (r.TeamId == playerTeamId) row.AddToClassList("csm-table-row--mine");

                    string groupTag = trn.Format == TournamentFormat.GroupsAndPlayoffs ? $"G{(char)('A' + r.GroupIndex)} " : "";
                    row.Add(new Label($"{i + 1}") { style = { width = 32, fontSize = 11 } });
                    row.Add(new Label($"{groupTag}[{r.TeamTag}] {r.TeamName}") { style = { flexGrow = 1, fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold } });

                    var wlLbl = new Label($"{r.Wins}-{r.Losses}") { style = { width = 56, fontSize = 11 } };
                    var rdLbl = new Label($"{r.RoundDiff:+#;-#;0}") { style = { width = 52, fontSize = 11 } };
                    UiFonts.ApplyMono(wlLbl);
                    UiFonts.ApplyMono(rdLbl);
                    row.Add(wlLbl);
                    row.Add(rdLbl);

                    var stLbl = new Label(r.IsQualified ? "Q" : (r.IsEliminated ? "ELIM" : "—"))
                    {
                        style =
                        {
                            width = 54,
                            fontSize = 10,
                            color = new StyleColor(r.IsQualified
                                ? new Color(0.13f, 0.77f, 0.37f)
                                : (r.IsEliminated ? new Color(0.94f, 0.27f, 0.27f) : new Color(0.55f, 0.62f, 0.72f)))
                        }
                    };
                    UiFonts.ApplyMono(stLbl, bold: true);
                    row.Add(stLbl);
                    _detailsScroll.Add(row);
                }
            }

            // 3. Match Cards
            if (trn.Fixtures != null && trn.Fixtures.Count > 0)
            {
                _detailsScroll.Add(UiWidgets.CreateSectionHeader(Loc.Get("comp.matches")));
                for (int i = trn.Fixtures.Count - 1; i >= 0; i--)
                {
                    TournamentFixture f = trn.Fixtures[i];
                    Team tA = session.State.Teams.Find(t => t.Id == f.TeamAId);
                    Team tB = session.State.Teams.Find(t => t.Id == f.TeamBId);
                    bool mine = f.TeamAId == playerTeamId || f.TeamBId == playerTeamId;

                    var fxCard = new VisualElement();
                    fxCard.AddToClassList("csm-card");
                    if (mine) fxCard.AddToClassList("csm-card--accent-left");
                    fxCard.style.flexDirection = FlexDirection.Row;
                    fxCard.style.justifyContent = Justify.SpaceBetween;
                    fxCard.style.paddingTop = 6;
                    fxCard.style.paddingBottom = 6;
                    fxCard.style.marginBottom = 4;

                    var left = new Label($"[{f.Label}]  {tA?.Tag ?? "TBD"}  vs  {tB?.Tag ?? "TBD"}");
                    left.AddToClassList("csm-label-bold");

                    var right = new Label(f.IsCompleted ? $"{f.TeamAScore} : {f.TeamBScore}" : f.ScheduledDateIso);
                    right.AddToClassList(f.IsCompleted ? "csm-label-bold" : "csm-label-dim");
                    UiFonts.ApplyMono(right, bold: f.IsCompleted);

                    fxCard.Add(left);
                    fxCard.Add(right);
                    _detailsScroll.Add(fxCard);
                }
            }
        }

        private void OnPlayNextTournamentMatch()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;

            TournamentFixture next = TournamentCoordinator.FindNextPlayerFixture(session.State);
            if (next == null)
            {
                _overlay.ShowToast("No active tournament fixture.");
                return;
            }

            _requestPlayFixture?.Invoke(next);
        }

        private void RefreshRankings()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _rankingsScroll == null) return;

            EraRuleset rules = session.CurrentRuleset;
            Team myTeam = session.GetPlayerMainTeam();
            _rankingsHeader.text = $"{Loc.Get("comp.title")} ({session.State.Teams.Count})";
            _rankingsScroll.Clear();

            var filtered = new List<Team>();
            bool filterRegion = _dropRankRegion != null && _dropRankRegion.index > 0;
            EsportsRegion targetRegion = filterRegion ? (EsportsRegion)(_dropRankRegion.index - 1) : EsportsRegion.Europe;

            for (int i = 0; i < session.State.Teams.Count; i++)
            {
                Team t = session.State.Teams[i];
                if (filterRegion && t.Region != targetRegion) continue;
                filtered.Add(t);
            }

            filtered.Sort((a, b) =>
            {
                double scoreA = rules.HasVrsRanking ? a.VrsPoints : a.HltvPoints;
                double scoreB = rules.HasVrsRanking ? b.VrsPoints : b.HltvPoints;
                return scoreB.CompareTo(scoreA);
            });

            int limit = Mathf.Min(100, filtered.Count);
            for (int i = 0; i < limit; i++)
            {
                Team t = filtered[i];
                string capturedTeamId = t.Id;
                Organization org = session.State.Organizations.Find(o => o.Id == t.OrganizationId);

                var row = new Button(() => _inspectTeam(capturedTeamId));
                row.AddToClassList("csm-table-row");
                if (i % 2 == 1) row.AddToClassList("csm-table-row--alt");
                if (myTeam != null && t.Id == myTeam.Id) row.AddToClassList("csm-table-row--mine");

                var rankLbl = new Label($"#{i + 1}") { style = { width = 48 } };
                UiFonts.ApplyMono(rankLbl, bold: i < 10);

                var teamCell = new VisualElement { style = { width = 240, flexDirection = FlexDirection.Row, alignItems = Align.Center } };
                var badge = new ClubBadgeElement(22f);
                badge.SetClub(org?.Id, org?.LogoPresetId, t.Tag, org?.Colors);
                badge.style.marginRight = 8;
                var teamLbl = new Label($"{t.Name} [{t.Tag}]") { style = { unityFontStyleAndWeight = FontStyle.Bold } };
                teamCell.Add(badge);
                teamCell.Add(teamLbl);

                var protoLbl = new Label(t.InspiredBy) { style = { width = 220, color = new StyleColor(new Color(0.58f, 0.65f, 0.73f)) } };
                var regLbl = new Label(t.Region.ToString()) { style = { width = 115 } };
                var hltvLbl = new Label($"{t.HltvPoints:F0}") { style = { width = 90 } };
                var vrsLbl = new Label(rules.HasVrsRanking ? $"{t.VrsPoints:F0}" : "—") { style = { width = 90 } };
                UiFonts.ApplyMono(hltvLbl, bold: true);
                UiFonts.ApplyMono(vrsLbl);

                string breakdownTip =
                    $"HLTV ({t.HltvPoints:F1} / 1000): Ach {t.HltvAchievementsPts:F0} + Form {t.HltvFormPts:F0} + LAN {t.HltvLanPts:F0}  (Core {(t.HltvRosterRetention * 100f):F0}%)" +
                    (rules.HasVrsRanking
                        ? $"\nVRS ({t.VrsPoints:F1}): Bounty {t.VrsBountyOfferedPts:F0} + Collected {t.VrsBountyCollectedPts:F0} + Net {t.VrsOpponentNetworkPts:F0} + LAN {t.VrsLanWinsPts:F0} + H2H {t.VrsH2HAdjustmentPts:+0.#;-0.#;0}"
                        : "\nVRS activates in 2025.");
                _overlay.BindTooltip(row, breakdownTip, isLocKey: false, titleKeyOrText: $"[{t.Tag}] {t.Name}");

                row.Add(rankLbl);
                row.Add(teamCell);
                row.Add(protoLbl);
                row.Add(regLbl);
                row.Add(hltvLbl);
                row.Add(vrsLbl);
                _rankingsScroll.Add(row);
            }
        }

        private void RefreshHistory()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _historyScroll == null) return;

            _historyScroll.Clear();
            List<TournamentHistoryRecord> history = session.State.CompletedTournaments;
            if (history == null || history.Count == 0)
            {
                var empty = new Label(Loc.Get("comp.no_history"));
                empty.AddToClassList("csm-label-muted");
                _historyScroll.Add(empty);
                return;
            }

            for (int i = 0; i < history.Count; i++)
            {
                TournamentHistoryRecord rec = history[i];
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--accent-left");

                var top = new VisualElement();
                top.AddToClassList("csm-row");
                top.AddToClassList("csm-space-between");

                var title = new Label($"{rec.Name} ({rec.Tier}, {rec.Format})");
                title.AddToClassList("csm-label-bold");

                var prize = new Label($"${rec.PrizePool:N0} · {rec.EndDateIso}");
                prize.AddToClassList("csm-badge");
                prize.AddToClassList("csm-badge--accent");
                prize.style.marginRight = 0;
                UiFonts.ApplyMono(prize, bold: true);

                top.Add(title);
                top.Add(prize);

                var sub = new Label($"Champion: {rec.ChampionName}  ·  Runner-up: {rec.RunnerUpName}  ·  MVP: {rec.MvpNickname}");
                sub.AddToClassList("csm-label-muted");
                sub.style.marginTop = 4;

                card.Add(top);
                card.Add(sub);
                _historyScroll.Add(card);
            }
        }
    }
}
