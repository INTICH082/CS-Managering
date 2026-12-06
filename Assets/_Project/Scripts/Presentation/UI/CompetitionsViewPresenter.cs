using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Simulation;
using CSManager.Simulation.Competitions;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Modular UI presenter for Stage 6: Tournaments, Brackets, Invites, HLTV/VRS Rankings, and History/MVPs.
    /// </summary>
    public sealed class CompetitionsViewPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly Action _onStateMutated;
        private readonly Action<string> _notify;
        private readonly Action<string> _inspectTeam;
        private readonly Action<MatchSimulationResult> _openMatchResult;

        private Button _btnTabTournaments;
        private Button _btnTabRankings;
        private Button _btnTabHistory;
        private VisualElement _panelTournaments;
        private VisualElement _panelRankings;
        private VisualElement _panelHistory;

        private Label _rankingsHeader;
        private Label _nextMatchBanner;
        private VisualElement _playMatchRow;
        private ScrollView _tournamentsScroll;
        private Label _detailsHeader;
        private ScrollView _detailsScroll;
        private DropdownField _dropRankRegion;
        private ScrollView _rankingsScroll;
        private ScrollView _historyScroll;

        private string _selectedTournamentId;
        private int _activeTab; // 0 = Tournaments, 1 = Rankings, 2 = History

        public CompetitionsViewPresenter(
            CampaignServiceHost host,
            Action onStateMutated,
            Action<string> notify,
            Action<string> inspectTeam,
            Action<MatchSimulationResult> openMatchResult)
        {
            _host = host;
            _onStateMutated = onStateMutated;
            _notify = notify;
            _inspectTeam = inspectTeam;
            _openMatchResult = openMatchResult;
        }

        public void Bind(VisualElement root)
        {
            _rankingsHeader = root.Q<Label>("RankingsHeader");
            _btnTabTournaments = root.Q<Button>("BtnCompTabTournaments");
            _btnTabRankings = root.Q<Button>("BtnCompTabRankings");
            _btnTabHistory = root.Q<Button>("BtnCompTabHistory");

            _panelTournaments = root.Q<VisualElement>("PanelCompTournaments");
            _panelRankings = root.Q<VisualElement>("PanelCompRankings");
            _panelHistory = root.Q<VisualElement>("PanelCompHistory");

            _nextMatchBanner = root.Q<Label>("CompNextPlayerMatchBanner");
            _playMatchRow = root.Q<VisualElement>("CompPlayMatchRow");
            root.Q<Button>("BtnCompPlayNextMatch").clicked += OnPlayNextTournamentMatch;

            _tournamentsScroll = root.Q<ScrollView>("CompTournamentsScroll");
            _detailsHeader = root.Q<Label>("CompDetailsHeader");
            _detailsScroll = root.Q<ScrollView>("CompDetailsScroll");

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

            SwitchTab(0);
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
                btn.AddToClassList("csm-button--primary");
            }
            else
            {
                panel.AddToClassList("csm-hidden");
                btn.RemoveFromClassList("csm-button--primary");
            }
        }

        private void RefreshTournaments()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _tournamentsScroll == null) return;

            Team playerTeam = session.GetPlayerMainTeam();
            TournamentFixture nextFix = TournamentCoordinator.FindNextPlayerFixture(session.State);

            if (nextFix != null)
            {
                Team opp = session.State.Teams.Find(t => t.Id == (nextFix.TeamAId == playerTeam.Id ? nextFix.TeamBId : nextFix.TeamAId));
                _nextMatchBanner.text = $"Следующий турнирный матч: {nextFix.Label} vs [{opp?.Tag}] ({nextFix.ScheduledDateIso}, {nextFix.Format})";
                _nextMatchBanner.RemoveFromClassList("csm-hidden");
                _playMatchRow.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _nextMatchBanner.AddToClassList("csm-hidden");
                _playMatchRow.AddToClassList("csm-hidden");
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
                if (string.Equals(_selectedTournamentId, capturedId, StringComparison.Ordinal))
                {
                    card.AddToClassList("csm-card--selected");
                }

                var titleBtn = new Button(() =>
                {
                    _selectedTournamentId = capturedId;
                    RefreshTournaments();
                })
                {
                    text = $"{trn.Name} [{trn.Tier}]"
                };
                titleBtn.style.backgroundColor = Color.clear;
                titleBtn.style.borderLeftWidth = 0;
                titleBtn.style.borderRightWidth = 0;
                titleBtn.style.borderTopWidth = 0;
                titleBtn.style.borderBottomWidth = 0;
                titleBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
                titleBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
                titleBtn.style.color = new StyleColor(new Color(0.95f, 0.96f, 0.99f));
                card.Add(titleBtn);

                var info = new Label(
                    $"{trn.Format}  |  ${trn.PrizePool:N0}  |  {trn.StartDateIso}  |  {trn.Status} ({trn.ParticipatingTeamIds.Count}/{trn.MaxTeams})\n" +
                    $"Прототип: {trn.InspiredBy}  |  Инвайты: {(trn.UsesVrsInvites ? "VRS" : "HLTV")}");
                info.AddToClassList("csm-label-muted");
                info.style.whiteSpace = WhiteSpace.Normal;
                card.Add(info);

                if (trn.Status == TournamentStatus.RegistrationOpen && !isRegistered)
                {
                    var actionRow = new VisualElement();
                    actionRow.AddToClassList("csm-row");
                    actionRow.style.marginTop = 6;

                    var regBtn = new Button(() =>
                    {
                        TournamentCoordinator.AcceptInviteOrRegister(session.State, capturedId, out string msg);
                        _notify(msg);
                        _onStateMutated();
                    })
                    {
                        text = hasInvite ? "Принять инвайт" : "Зарегистрироваться"
                    };
                    regBtn.AddToClassList("csm-button");
                    regBtn.AddToClassList("csm-button--primary");
                    actionRow.Add(regBtn);

                    if (hasInvite)
                    {
                        var decBtn = new Button(() =>
                        {
                            TournamentCoordinator.DeclineInvite(session.State, capturedId);
                            _notify($"Инвайт на {trn.Name} отклонён.");
                            _onStateMutated();
                        }) { text = "Отклонить" };
                        decBtn.AddToClassList("csm-button");
                        actionRow.Add(decBtn);
                    }

                    card.Add(actionRow);
                }
                else if (isRegistered)
                {
                    var badge = new Label("ВЫ УЧАСТВУЕТЕ");
                    badge.AddToClassList("csm-badge");
                    badge.AddToClassList("csm-badge--accent");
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
                _detailsHeader.text = "СЕТКА И ТАБЛИЦА ТУРНИРА";
                _detailsScroll.Add(new Label("Выберите турнир слева."));
                return;
            }

            _detailsHeader.text = $"{trn.Name.ToUpperInvariant()} — {trn.Format}";

            if (trn.Standings != null && trn.Standings.Count > 0)
            {
                var stHdr = new Label("ТАБЛИЦА УЧАСТНИКОВ");
                stHdr.style.unityFontStyleAndWeight = FontStyle.Bold;
                stHdr.style.marginBottom = 4;
                _detailsScroll.Add(stHdr);

                var sorted = new List<TournamentStandingRow>(trn.Standings);
                BracketGenerator.SortStandings(sorted);
                for (int i = 0; i < sorted.Count; i++)
                {
                    TournamentStandingRow r = sorted[i];
                    string stateTag = r.IsQualified ? " [Q]" : (r.IsEliminated ? " [E]" : "");
                    string groupTag = trn.Format == TournamentFormat.GroupsAndPlayoffs ? $"G{(char)('A' + r.GroupIndex)} " : "";
                    var lbl = new Label($"{i + 1}. {groupTag}[{r.TeamTag}] {r.TeamName}  —  {r.Wins}W-{r.Losses}L (RD {r.RoundDiff:+#;-#;0}){stateTag}");
                    lbl.AddToClassList("csm-label-muted");
                    lbl.style.marginBottom = 2;
                    _detailsScroll.Add(lbl);
                }
            }

            if (trn.Fixtures != null && trn.Fixtures.Count > 0)
            {
                var fxHdr = new Label("МАТЧИ И СЕТКА");
                fxHdr.style.unityFontStyleAndWeight = FontStyle.Bold;
                fxHdr.style.marginTop = 10;
                fxHdr.style.marginBottom = 4;
                _detailsScroll.Add(fxHdr);

                for (int i = trn.Fixtures.Count - 1; i >= 0; i--)
                {
                    TournamentFixture f = trn.Fixtures[i];
                    Team tA = session.State.Teams.Find(t => t.Id == f.TeamAId);
                    Team tB = session.State.Teams.Find(t => t.Id == f.TeamBId);
                    string scoreText = f.IsCompleted ? $"{f.TeamAScore}:{f.TeamBScore}" : $"({f.ScheduledDateIso})";
                    var fxCard = new Label($"[{f.Label}] {tA?.Tag ?? "?"} {scoreText} {tB?.Tag ?? "?"}");
                    fxCard.AddToClassList("csm-card");
                    fxCard.style.paddingTop = 6;
                    fxCard.style.paddingBottom = 6;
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
                _notify("Нет активных турнирных матчей для вашей команды.");
                return;
            }

            MatchSimulationResult res = session.PlayTournamentFixture(next);
            if (res != null)
            {
                _notify($"Матч сыгран: {res.TeamAName} {res.TeamAMapsWon}:{res.TeamBMapsWon} {res.TeamBName}");
                _onStateMutated();
                _openMatchResult?.Invoke(res);
            }
        }

        private void RefreshRankings()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _rankingsScroll == null) return;

            EraRuleset rules = session.CurrentRuleset;
            _rankingsHeader.text = $"ТУРНИРЫ И МИРОВОЙ РЕЙТИНГ ({session.State.Teams.Count} команд)";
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
                var row = new Button(() => _inspectTeam(capturedTeamId));
                row.AddToClassList("csm-table-row");
                row.style.backgroundColor = Color.clear;
                row.style.borderBottomWidth = 1;
                row.style.borderTopWidth = 0;
                row.style.borderLeftWidth = 0;
                row.style.borderRightWidth = 0;
                row.Add(new Label($"#{i + 1}") { style = { width = 45 } });
                row.Add(new Label($"{t.Name} [{t.Tag}]") { style = { width = 220 } });
                row.Add(new Label(t.InspiredBy) { style = { width = 220, color = new StyleColor(new Color(0.61f, 0.65f, 0.71f)) } });
                row.Add(new Label(t.Region.ToString()) { style = { width = 110 } });
                row.Add(new Label($"{t.HltvPoints:F0}") { style = { width = 90 } });
                row.Add(new Label(rules.HasVrsRanking ? $"{t.VrsPoints:F0}" : "—") { style = { width = 90 } });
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
                _historyScroll.Add(new Label("Завершённых турниров пока нет."));
                return;
            }

            for (int i = 0; i < history.Count; i++)
            {
                TournamentHistoryRecord rec = history[i];
                var card = new Label(
                    $"[{rec.EndDateIso}] {rec.Name} ({rec.Tier}, {rec.Format}) — ${rec.PrizePool:N0}\n" +
                    $"Champion: {rec.ChampionName}  |  Runner-up: {rec.RunnerUpName}  |  MVP: {rec.MvpNickname}");
                card.AddToClassList("csm-card");
                card.style.whiteSpace = WhiteSpace.Normal;
                _historyScroll.Add(card);
            }
        }
    }
}
