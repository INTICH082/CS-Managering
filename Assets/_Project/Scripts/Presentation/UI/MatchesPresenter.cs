using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.MatchEngine;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    public enum MatchPresentationMode
    {
        Scoreboard = 0,
        LiveText = 1,
        Viewer2D = 2
    }

    /// <summary>
    /// Presenter for Match Center: Instant Sim, Live Text Commentary, Broadcast Scoreboard,
    /// Horizontal Round Timeline, and smooth 2D Match Viewer.
    /// </summary>
    public sealed class MatchesPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onStateMutated;
        private readonly Action<string> _inspectPlayer;

        private Label _matchViewTitle;
        private DropdownField _dropOpponent;
        private DropdownField _dropFormat;
        private Button _btnInstant;
        private Button _btnLive;
        private Button _btnViewer2D;

        private VisualElement _badgeAHost;
        private VisualElement _badgeBHost;
        private ClubBadgeElement _badgeA;
        private ClubBadgeElement _badgeB;
        private Label _matchHeaderScore;
        private VisualElement _liveControls;
        private Button _btnLiveNext;
        private Button _btnLiveAuto;
        private Button _btnLiveFinish;
        private Button _btnSubScoreboard;
        private Button _btnSubViewer;
        private VisualElement _mapTabsRow;

        private VisualElement _panelScoreboard;
        private VisualElement _panelViewer2D;
        private Label _roundsTitle;
        private ScrollView _roundsScroll;
        private ScrollView _scoreboardScroll;
        private Label _commentaryTitle;
        private ScrollView _commentaryScroll;

        private Label _viewerTimerLabel;
        private Label _viewerEconLabel;
        private DropdownField _dropViewerPov;
        private Button _btnViewerPlayPause;
        private Button _btnViewerSpeed;
        private Label _viewerKillfeedTitle;
        private ScrollView _viewerEventsScroll;
        private MatchViewer2DElement _matchViewer2D;

        private readonly List<Team> _opponentCandidates = new List<Team>();
        private MatchSimulationResult _activeResult;
        private int _activeMapIndex;
        private int _liveRevealedRounds;
        private bool _liveModeActive;
        private bool _liveAutoPlaying;
        private IVisualElementScheduledItem _liveTimerItem;

        private bool _viewerModeActive;
        private bool _viewerPlaying;
        private int _viewerRoundIndex;
        private float _viewerClockSeconds;
        private float _viewerSpeed = 1f;
        private int _lastRenderedKillfeedSec = -1;
        private IVisualElementScheduledItem _viewerTimerItem;

        public MatchesPresenter(CampaignServiceHost host, UiOverlayService overlay, Action onStateMutated, Action<string> inspectPlayer = null)
        {
            _host = host;
            _overlay = overlay;
            _onStateMutated = onStateMutated;
            _inspectPlayer = inspectPlayer;
        }

        public void Bind(VisualElement root)
        {
            _matchViewTitle = root.Q<Label>("MatchViewTitle");
            _dropOpponent = root.Q<DropdownField>("DropMatchOpponent");
            _dropFormat = root.Q<DropdownField>("DropMatchFormat");
            _btnInstant = root.Q<Button>("BtnMatchInstant");
            _btnLive = root.Q<Button>("BtnMatchLive");
            _btnViewer2D = root.Q<Button>("BtnMatchViewer2D");
            UiFonts.ApplyDisplay(_matchViewTitle, bold: true);

            _dropFormat.choices = new List<string> { "Bo1", "Bo3", "Bo5" };
            _dropFormat.index = 1;

            _badgeAHost = root.Q<VisualElement>("MatchBadgeAHost");
            _badgeBHost = root.Q<VisualElement>("MatchBadgeBHost");
            _badgeA = new ClubBadgeElement(30f);
            _badgeB = new ClubBadgeElement(30f);
            _badgeAHost?.Add(_badgeA);
            _badgeBHost?.Add(_badgeB);
            _badgeAHost?.AddToClassList("csm-hidden");
            _badgeBHost?.AddToClassList("csm-hidden");

            _matchHeaderScore = root.Q<Label>("MatchHeaderScore");
            UiFonts.ApplyDisplay(_matchHeaderScore, bold: true);
            _liveControls = root.Q<VisualElement>("MatchLiveControls");
            _btnLiveNext = root.Q<Button>("BtnLiveNextRound");
            _btnLiveAuto = root.Q<Button>("BtnLiveToggleAuto");
            _btnLiveFinish = root.Q<Button>("BtnLiveFinish");
            _btnSubScoreboard = root.Q<Button>("BtnMatchViewScoreboard");
            _btnSubViewer = root.Q<Button>("BtnMatchView2D");
            _mapTabsRow = root.Q<VisualElement>("MatchMapTabsRow");

            _panelScoreboard = root.Q<VisualElement>("PanelMatchScoreboard");
            _panelViewer2D = root.Q<VisualElement>("PanelMatchViewer2D");
            _roundsTitle = root.Q<Label>("MatchRoundsTitle");
            _roundsScroll = root.Q<ScrollView>("MatchRoundsScroll");
            _scoreboardScroll = root.Q<ScrollView>("MatchScoreboardScroll");
            _commentaryTitle = root.Q<Label>("MatchCommentaryTitle");
            _commentaryScroll = root.Q<ScrollView>("MatchCommentaryScroll");

            _viewerTimerLabel = root.Q<Label>("ViewerRoundTimerLabel");
            _viewerEconLabel = root.Q<Label>("ViewerEconomyLabel");
            _dropViewerPov = root.Q<DropdownField>("DropViewerPov");
            _btnViewerPlayPause = root.Q<Button>("BtnViewerPlayPause");
            _btnViewerSpeed = root.Q<Button>("BtnViewerSpeed");
            _viewerKillfeedTitle = root.Q<Label>("ViewerKillfeedTitle");
            _viewerEventsScroll = root.Q<ScrollView>("ViewerEventsScroll");
            UiFonts.ApplyMono(_viewerTimerLabel, bold: true);

            VisualElement viewerHost = root.Q<VisualElement>("MatchViewerCanvasHost");
            if (viewerHost != null)
            {
                _matchViewer2D = new MatchViewer2DElement();
                viewerHost.Add(_matchViewer2D);
            }

            _btnInstant.clicked += () => StartExhibitionMatch(liveMode: false, viewer2d: false);
            _btnLive.clicked += () => StartExhibitionMatch(liveMode: true, viewer2d: false);
            _btnViewer2D.clicked += () => StartExhibitionMatch(liveMode: false, viewer2d: true);

            _btnLiveNext.clicked += AdvanceLiveRound;
            _btnLiveAuto.clicked += ToggleLiveAuto;
            _btnLiveFinish.clicked += FinishLiveMap;

            _btnSubScoreboard.clicked += () => SetSubMode(show2d: false);
            _btnSubViewer.clicked += () => SetSubMode(show2d: true);

            _btnViewerPlayPause.clicked += ToggleViewerPlayPause;
            root.Q<Button>("BtnViewerPrevRound").clicked += () => StepViewerRound(-1);
            root.Q<Button>("BtnViewerNextRound").clicked += () => StepViewerRound(1);
            _btnViewerSpeed.clicked += CycleViewerSpeed;
            _dropViewerPov.RegisterValueChangedCallback(_ => RefreshViewer2DFrame());

            _viewerSpeed = Mathf.Clamp(GameSettingsService.Current.DefaultViewerSpeed, 1, 4);
            _btnViewerSpeed.text = $"{_viewerSpeed:0}x";

            _overlay.BindTooltip(_btnInstant, "Instant Simulation: simulates the entire series immediately and opens the final scoreboard.", isLocKey: false);
            _overlay.BindTooltip(_btnLive, "Live Text Commentary: watch the match unfold round-by-round in live text broadcast.", isLocKey: false);
            _overlay.BindTooltip(_btnViewer2D, "2D Match Viewer: watch animated player movements, utility grenades, kills, and bomb plants on the radar.", isLocKey: false);

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_matchViewTitle == null) return;
            _matchViewTitle.text = Loc.Get("match.title");
            _dropOpponent.label = Loc.Get("match.opponent");
            _dropFormat.label = Loc.Get("match.format");
            _btnInstant.text = Loc.Get("match.instant");
            _btnLive.text = Loc.Get("match.live_text");
            _btnViewer2D.text = Loc.Get("match.viewer2d");
            _btnLiveNext.text = Loc.Get("match.next_round");
            _btnLiveAuto.text = Loc.Get("match.pause_auto");
            _btnLiveFinish.text = Loc.Get("match.finish_map");
            _btnSubScoreboard.text = Loc.Get("match.tab_scoreboard");
            _btnSubViewer.text = Loc.Get("match.tab_viewer");
            _roundsTitle.text = Loc.Get("match.rounds_timeline");
            _btnViewerPlayPause.text = Loc.Get("match.play_pause");

            if (_activeResult == null)
            {
                _matchHeaderScore.text = Loc.Get("match.select_prompt");
                _commentaryTitle.text = Loc.Get("match.recent");
            }
            else
            {
                _commentaryTitle.text = Loc.Get("match.commentary");
            }
        }

        public void OpenMatchResult(MatchSimulationResult result, MatchPresentationMode mode = MatchPresentationMode.Scoreboard)
        {
            StopLiveTimer();
            StopViewerTimer();
            _activeResult = result;
            _activeMapIndex = 0;

            _viewerSpeed = Mathf.Clamp(GameSettingsService.Current.DefaultViewerSpeed, 1, 4);
            if (_btnViewerSpeed != null) _btnViewerSpeed.text = $"{_viewerSpeed:0}x";

            if (mode == MatchPresentationMode.LiveText)
            {
                _liveModeActive = true;
                _liveAutoPlaying = true;
                _viewerModeActive = false;
                _liveRevealedRounds = 1;
                SetSubMode(show2d: false);
                StartLiveTimer();
            }
            else if (mode == MatchPresentationMode.Viewer2D)
            {
                _liveModeActive = true;
                _viewerModeActive = true;
                _liveRevealedRounds = 1;
                SetSubMode(show2d: true);
                StartViewer2D(autoPlay: true);
            }
            else
            {
                _liveModeActive = false;
                _viewerModeActive = false;
                _liveRevealedRounds = result != null && result.Maps.Count > 0 ? result.Maps[0].Rounds.Count : 0;
                SetSubMode(show2d: false);
            }

            RenderActiveMatch();
        }

        public void Refresh()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _dropOpponent == null) return;

            Team myTeam = session.GetPlayerMainTeam();
            _opponentCandidates.Clear();
            var choices = new List<string>();

            var sorted = new List<Team>(session.State.Teams);
            sorted.Sort((a, b) => b.HltvPoints.CompareTo(a.HltvPoints));

            for (int i = 0; i < sorted.Count && _opponentCandidates.Count < 40; i++)
            {
                Team t = sorted[i];
                if (myTeam != null && string.Equals(t.Id, myTeam.Id, StringComparison.Ordinal)) continue;
                _opponentCandidates.Add(t);
                choices.Add($"[{t.Tag}] {t.Name} ({t.Tier})");
            }

            int prevIndex = _dropOpponent.index;
            _dropOpponent.choices = choices;
            if (choices.Count > 0)
            {
                _dropOpponent.index = (prevIndex >= 0 && prevIndex < choices.Count) ? prevIndex : 0;
            }

            if (_activeResult == null)
            {
                RenderRecentMatches(session);
            }
            else
            {
                RenderActiveMatch();
            }
        }

        private void SetSubMode(bool show2d)
        {
            if (show2d)
            {
                _panelScoreboard.AddToClassList("csm-hidden");
                _panelViewer2D.RemoveFromClassList("csm-hidden");
                _btnSubViewer.AddToClassList("csm-seg-btn--active");
                _btnSubScoreboard.RemoveFromClassList("csm-seg-btn--active");
                if (_activeResult != null && !_viewerModeActive)
                {
                    _viewerModeActive = true;
                    StartViewer2D(autoPlay: false);
                }
            }
            else
            {
                _panelViewer2D.AddToClassList("csm-hidden");
                _panelScoreboard.RemoveFromClassList("csm-hidden");
                _btnSubScoreboard.AddToClassList("csm-seg-btn--active");
                _btnSubViewer.RemoveFromClassList("csm-seg-btn--active");
            }
        }

        private void StartExhibitionMatch(bool liveMode, bool viewer2d)
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _opponentCandidates.Count == 0) return;

            Team myTeam = session.GetPlayerMainTeam();
            if (myTeam == null) return;

            int idx = Mathf.Clamp(_dropOpponent.index, 0, _opponentCandidates.Count - 1);
            Team opponent = _opponentCandidates[idx];

            SeriesFormat fmt = _dropFormat.index == 0
                ? SeriesFormat.Bo1
                : (_dropFormat.index == 2 ? SeriesFormat.Bo5 : SeriesFormat.Bo3);

            StopLiveTimer();
            StopViewerTimer();

            _activeResult = session.PlayMatchSeries(myTeam, opponent, fmt);
            _activeMapIndex = 0;
            _liveModeActive = liveMode;
            _liveAutoPlaying = liveMode;
            _viewerModeActive = viewer2d;

            if (_activeResult.Maps.Count > 0)
            {
                _liveRevealedRounds = liveMode ? 1 : _activeResult.Maps[0].Rounds.Count;
            }

            _host.AutoSave();
            _onStateMutated?.Invoke();

            if (liveMode)
            {
                SetSubMode(show2d: false);
                StartLiveTimer();
            }
            else if (viewer2d)
            {
                SetSubMode(show2d: true);
                StartViewer2D(autoPlay: true);
            }
            else
            {
                SetSubMode(show2d: false);
            }
        }

        private void StartViewer2D(bool autoPlay)
        {
            if (_activeResult == null || _activeResult.Maps.Count == 0) return;
            MapMatchResult map = _activeResult.Maps[Mathf.Clamp(_activeMapIndex, 0, _activeResult.Maps.Count - 1)];

            var povChoices = new List<string> { "All (Broadcast)" };
            for (int i = 0; i < map.PlayerStats.Count; i++)
            {
                povChoices.Add(map.PlayerStats[i].PlayerNickname);
            }
            _dropViewerPov.choices = povChoices;
            _dropViewerPov.index = 0;

            _viewerRoundIndex = 0;
            _viewerClockSeconds = 0f;
            _lastRenderedKillfeedSec = -1;
            _liveModeActive = autoPlay;
            _liveRevealedRounds = autoPlay ? 1 : map.Rounds.Count;

            if (autoPlay) StartViewerTimer();
            RefreshViewer2DFrame();
        }

        private void StartViewerTimer()
        {
            StopViewerTimer();
            if (_matchViewer2D == null) return;
            _viewerPlaying = true;

            _viewerTimerItem = _matchViewer2D.schedule.Execute(() =>
            {
                if (!_viewerPlaying || _activeResult == null || _activeMapIndex >= _activeResult.Maps.Count) return;

                MapMatchResult map = _activeResult.Maps[_activeMapIndex];
                if (_viewerRoundIndex >= map.Rounds.Count)
                {
                    StopViewerTimer();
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

                _viewerClockSeconds += 0.48f * _viewerSpeed;
                if (_viewerClockSeconds > maxRoundSeconds + 2.5f)
                {
                    if (_viewerRoundIndex + 1 < map.Rounds.Count)
                    {
                        _viewerRoundIndex++;
                        _viewerClockSeconds = 0f;
                        _lastRenderedKillfeedSec = -1;
                        _liveRevealedRounds = Mathf.Max(_liveRevealedRounds, _viewerRoundIndex + 1);
                        RenderActiveMatch();
                    }
                    else
                    {
                        _viewerPlaying = false;
                        StopViewerTimer();
                    }
                }

                RefreshViewer2DFrame();
            }).Every(33);
        }

        private void StopViewerTimer()
        {
            _viewerPlaying = false;
            _viewerTimerItem?.Pause();
            _viewerTimerItem = null;
        }

        private void ToggleViewerPlayPause()
        {
            if (_activeResult == null) return;
            _viewerModeActive = true;
            if (_viewerPlaying) StopViewerTimer();
            else StartViewerTimer();
        }

        private void StepViewerRound(int delta)
        {
            if (_activeResult == null || _activeMapIndex >= _activeResult.Maps.Count) return;
            MapMatchResult map = _activeResult.Maps[_activeMapIndex];
            _viewerRoundIndex = Mathf.Clamp(_viewerRoundIndex + delta, 0, Mathf.Max(0, map.Rounds.Count - 1));
            _viewerClockSeconds = 0f;
            _lastRenderedKillfeedSec = -1;
            _liveRevealedRounds = Mathf.Max(_liveRevealedRounds, _viewerRoundIndex + 1);
            RenderActiveMatch();
            RefreshViewer2DFrame();
        }

        private void CycleViewerSpeed()
        {
            _viewerSpeed = _viewerSpeed < 1.5f ? 2f : (_viewerSpeed < 3f ? 4f : 1f);
            _btnViewerSpeed.text = $"{_viewerSpeed:0}x";
        }

        private void RefreshViewer2DFrame()
        {
            if (_matchViewer2D == null || _activeResult == null || _activeMapIndex >= _activeResult.Maps.Count) return;

            MapMatchResult mapRes = _activeResult.Maps[_activeMapIndex];
            if (_viewerRoundIndex < 0 || _viewerRoundIndex >= mapRes.Rounds.Count) return;

            RoundRecord round = mapRes.Rounds[_viewerRoundIndex];
            MapGraph graph = MapGraphCatalog.GetMap(mapRes.MapId);

            string povId = null;
            if (_dropViewerPov != null && _dropViewerPov.index > 0 && _dropViewerPov.index - 1 < mapRes.PlayerStats.Count)
            {
                povId = mapRes.PlayerStats[_dropViewerPov.index - 1].PlayerId;
            }

            int remaining = Mathf.Max(0, 115 - Mathf.RoundToInt(_viewerClockSeconds));
            _viewerTimerLabel.text = $"R{round.RoundNumber} ({round.TeamASide})  ·  {remaining / 60}:{remaining % 60:D2}";
            _viewerEconLabel.text = $"{_activeResult.TeamAName}: {round.TeamABuy} (${round.TeamAStartMoney:N0})  vs  {_activeResult.TeamBName}: {round.TeamBBuy} (${round.TeamBStartMoney:N0})";

            _matchViewer2D.SetFrame(graph, round, mapRes.PlayerStats, _activeResult.TeamAId, _viewerClockSeconds, povId);

            int secBucket = Mathf.FloorToInt(_viewerClockSeconds * 2f);
            if (secBucket != _lastRenderedKillfeedSec && _viewerEventsScroll != null)
            {
                _lastRenderedKillfeedSec = secBucket;
                _viewerEventsScroll.Clear();
                for (int i = round.Events.Count - 1; i >= 0; i--)
                {
                    MatchEvent ev = round.Events[i];
                    if (ev.RoundSecondsElapsed > _viewerClockSeconds) continue;
                    if (ev.EventType == MatchEventType.ZoneMove) continue;

                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.style.paddingTop = 5;
                    card.style.paddingBottom = 5;
                    card.style.marginBottom = 4;
                    if (ev.EventType == MatchEventType.Kill) card.AddToClassList("csm-card--danger-left");
                    else if (ev.EventType == MatchEventType.BombPlanted || ev.EventType == MatchEventType.BombExploded) card.AddToClassList("csm-card--t-left");
                    else card.AddToClassList("csm-card--ct-left");

                    string timeStr = $"{Mathf.FloorToInt(ev.RoundSecondsElapsed)}s";
                    var lbl = new Label($"[{timeStr}] {ev.Description}");
                    lbl.AddToClassList("csm-label-primary");
                    lbl.AddToClassList("csm-text-wrap");
                    lbl.style.fontSize = 11;
                    card.Add(lbl);
                    _viewerEventsScroll.Add(card);
                }
            }
        }

        private void SelectMap(int mapIndex)
        {
            if (_activeResult == null || mapIndex < 0 || mapIndex >= _activeResult.Maps.Count) return;
            _activeMapIndex = mapIndex;
            _liveRevealedRounds = _liveModeActive ? 1 : _activeResult.Maps[mapIndex].Rounds.Count;
            _viewerRoundIndex = 0;
            _viewerClockSeconds = 0f;
            _lastRenderedKillfeedSec = -1;
            RenderActiveMatch();
            if (_viewerModeActive) RefreshViewer2DFrame();
        }

        private void AdvanceLiveRound()
        {
            if (_activeResult == null || _activeMapIndex >= _activeResult.Maps.Count) return;
            MapMatchResult map = _activeResult.Maps[_activeMapIndex];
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

        private void ToggleLiveAuto()
        {
            if (!_liveModeActive) return;
            _liveAutoPlaying = !_liveAutoPlaying;
            if (_liveAutoPlaying) StartLiveTimer();
            else StopLiveTimer();
        }

        private void FinishLiveMap()
        {
            if (_activeResult == null || _activeMapIndex >= _activeResult.Maps.Count) return;
            StopLiveTimer();
            _liveModeActive = false;
            _liveRevealedRounds = _activeResult.Maps[_activeMapIndex].Rounds.Count;
            RenderActiveMatch();
        }

        private void StartLiveTimer()
        {
            StopLiveTimer();
            if (_commentaryScroll == null) return;
            _liveTimerItem = _commentaryScroll.schedule.Execute(() =>
            {
                if (_liveAutoPlaying) AdvanceLiveRound();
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
            CampaignSession session = _host.ActiveSession;
            if (_activeResult == null || _activeResult.Maps.Count == 0 || session == null) return;

            Team tA = session.State.Teams.Find(t => t.Id == _activeResult.TeamAId);
            Team tB = session.State.Teams.Find(t => t.Id == _activeResult.TeamBId);
            Organization orgA = tA != null ? session.State.Organizations.Find(o => o.Id == tA.OrganizationId) : null;
            Organization orgB = tB != null ? session.State.Organizations.Find(o => o.Id == tB.OrganizationId) : null;

            _badgeAHost?.RemoveFromClassList("csm-hidden");
            _badgeBHost?.RemoveFromClassList("csm-hidden");
            _badgeA?.SetClub(orgA?.Id, orgA?.LogoPresetId, tA?.Tag ?? "A", orgA?.Colors);
            _badgeB?.SetClub(orgB?.Id, orgB?.LogoPresetId, tB?.Tag ?? "B", orgB?.Colors);

            MapMatchResult map = _activeResult.Maps[Mathf.Clamp(_activeMapIndex, 0, _activeResult.Maps.Count - 1)];
            int visibleRounds = _liveModeActive ? Mathf.Clamp(_liveRevealedRounds, 1, map.Rounds.Count) : map.Rounds.Count;

            int shownA = 0;
            int shownB = 0;
            for (int i = 0; i < visibleRounds; i++)
            {
                if (string.Equals(map.Rounds[i].WinnerTeamId, _activeResult.TeamAId, StringComparison.Ordinal)) shownA++;
                else shownB++;
            }

            _matchHeaderScore.text = $"{_activeResult.TeamAName}  [{_activeResult.TeamAMapsWon}:{_activeResult.TeamBMapsWon}]  {_activeResult.TeamBName}   ·   {map.MapDisplayName} ({shownA}:{shownB})";

            if (_liveModeActive && visibleRounds < map.Rounds.Count) _liveControls.RemoveFromClassList("csm-hidden");
            else _liveControls.AddToClassList("csm-hidden");

            // Map Tabs
            _mapTabsRow.Clear();
            for (int i = 0; i < _activeResult.Maps.Count; i++)
            {
                int capturedIdx = i;
                MapMatchResult m = _activeResult.Maps[i];
                var tab = new Button(() => SelectMap(capturedIdx))
                {
                    text = $"{m.MapDisplayName} ({m.TeamAScore}:{m.TeamBScore})"
                };
                tab.AddToClassList("csm-button");
                tab.AddToClassList("csm-button--sm");
                if (i == _activeMapIndex) tab.AddToClassList("csm-button--primary");
                _mapTabsRow.Add(tab);
            }

            // Horizontal Round Timeline Pips
            _roundsScroll.Clear();
            for (int i = 0; i < visibleRounds; i++)
            {
                RoundRecord r = map.Rounds[i];
                bool aWon = string.Equals(r.WinnerTeamId, _activeResult.TeamAId, StringComparison.Ordinal);
                bool isTWin = r.WinnerSide == MatchSide.T;

                var pip = new VisualElement();
                pip.style.minWidth = 38;
                pip.style.paddingLeft = 5;
                pip.style.paddingRight = 5;
                pip.style.paddingTop = 3;
                pip.style.paddingBottom = 3;
                pip.style.marginRight = (i + 1 == _activeResult.RoundsPerHalf) ? 10 : 3;
                pip.style.borderTopLeftRadius = 4;
                pip.style.borderTopRightRadius = 4;
                pip.style.borderBottomLeftRadius = 4;
                pip.style.borderBottomRightRadius = 4;
                pip.style.borderBottomWidth = 2;
                pip.style.borderBottomColor = aWon ? new Color(0.13f, 0.77f, 0.37f) : new Color(0.94f, 0.27f, 0.27f);
                pip.style.backgroundColor = isTWin ? new Color(0.98f, 0.50f, 0.14f, 0.16f) : new Color(0.22f, 0.74f, 0.97f, 0.16f);
                pip.style.alignItems = Align.Center;

                var numLbl = new Label($"R{r.RoundNumber}");
                numLbl.style.fontSize = 9;
                numLbl.style.color = new StyleColor(new Color(0.88f, 0.92f, 0.96f));
                UiFonts.ApplyMono(numLbl, bold: true);

                string endTag = r.EndReason == RoundEndReason.BombExploded ? "BOMB"
                    : (r.EndReason == RoundEndReason.BombDefused ? "DEF"
                    : (r.EndReason == RoundEndReason.TimeExpired ? "TIME" : "ELIM"));
                var reasonLbl = new Label(endTag);
                reasonLbl.style.fontSize = 8;
                reasonLbl.style.color = new StyleColor(isTWin ? new Color(0.99f, 0.72f, 0.45f) : new Color(0.56f, 0.84f, 0.98f));
                UiFonts.ApplyMono(reasonLbl);

                pip.Add(numLbl);
                pip.Add(reasonLbl);

                string winnerName = aWon ? _activeResult.TeamAName : _activeResult.TeamBName;
                _overlay.BindTooltip(pip, $"R{r.RoundNumber}: {winnerName} ({r.WinnerSide}, {r.EndReason})\nBuys: {r.TeamABuy} (${r.TeamAStartMoney:N0}) vs {r.TeamBBuy} (${r.TeamBStartMoney:N0})", isLocKey: false);

                _roundsScroll.Add(pip);
            }

            // Scoreboard split by Team A & Team B
            _scoreboardScroll.Clear();
            AddTeamScoreboardSection(_activeResult.TeamAName, _activeResult.TeamAId, map.PlayerStats, new Color(0.22f, 0.74f, 0.97f));
            AddTeamScoreboardSection(_activeResult.TeamBName, _activeResult.TeamBId, map.PlayerStats, new Color(0.98f, 0.57f, 0.24f));

            // Commentary
            _commentaryTitle.text = Loc.Get("match.commentary");
            _commentaryScroll.Clear();
            List<CommentaryLine> lines = LiveCommentaryGenerator.BuildMapCommentary(map);
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                CommentaryLine line = lines[i];
                if (line.RoundNumber > visibleRounds) continue;

                var lbl = new Label($"{line.TimestampLabel}  {line.Text}");
                lbl.AddToClassList("csm-text-wrap");
                lbl.style.marginBottom = 5;
                lbl.style.fontSize = 12;
                if (line.IsHighlight)
                {
                    lbl.style.color = new StyleColor(new Color(0.98f, 0.78f, 0.20f));
                    UiFonts.ApplyBodyBold(lbl);
                }
                else
                {
                    lbl.AddToClassList("csm-label-muted");
                }
                _commentaryScroll.Add(lbl);
            }
        }

        private void AddTeamScoreboardSection(string teamName, string teamId, List<PlayerMatchStats> allStats, Color teamColor)
        {
            var banner = new Label(teamName.ToUpperInvariant());
            banner.style.paddingLeft = 10;
            banner.style.paddingTop = 6;
            banner.style.paddingBottom = 4;
            banner.style.fontSize = 11;
            banner.style.color = new StyleColor(teamColor);
            banner.style.backgroundColor = new StyleColor(new Color(0.06f, 0.09f, 0.13f));
            UiFonts.ApplyDisplay(banner, bold: true);
            _scoreboardScroll.Add(banner);

            int rowNum = 0;
            for (int i = 0; i < allStats.Count; i++)
            {
                PlayerMatchStats st = allStats[i];
                if (!string.Equals(st.TeamId, teamId, StringComparison.Ordinal)) continue;

                string capturedPid = st.PlayerId;
                VisualElement row = _inspectPlayer != null
                    ? (VisualElement)new Button(() => _inspectPlayer.Invoke(capturedPid))
                    : new VisualElement();
                row.AddToClassList("csm-table-row");
                if (rowNum % 2 == 1) row.AddToClassList("csm-table-row--alt");
                rowNum++;

                var nickLbl = new Label(st.PlayerNickname) { style = { width = 155, unityFontStyleAndWeight = FontStyle.Bold, unityTextAlign = TextAnchor.MiddleLeft } };
                var roleWrap = new VisualElement { style = { width = 78, flexDirection = FlexDirection.Row } };
                if (Enum.TryParse(st.AssignedRole, out PlayerRole pr)) roleWrap.Add(UiWidgets.CreateRoleBadge(pr));
                else roleWrap.Add(new Label(st.AssignedRole) { style = { fontSize = 10 } });

                var kdLbl = new Label($"{st.Kills}-{st.Deaths}") { style = { width = 58 } };
                var aLbl = new Label($"{st.Assists}") { style = { width = 34 } };
                var adrLbl = new Label($"{st.Adr:F0}") { style = { width = 52 } };
                var kastLbl = new Label($"{st.KastPercent:F0}%") { style = { width = 52 } };
                var hsLbl = new Label($"{st.HeadshotPercent:F0}%") { style = { width = 48 } };
                var ratLbl = new Label($"{st.Rating:F2}") { style = { width = 56 } };

                UiFonts.ApplyMono(kdLbl);
                UiFonts.ApplyMono(aLbl);
                UiFonts.ApplyMono(adrLbl);
                UiFonts.ApplyMono(kastLbl);
                UiFonts.ApplyMono(hsLbl);
                UiFonts.ApplyMono(ratLbl, bold: true);

                ratLbl.style.color = new StyleColor(st.Rating >= 1.15f
                    ? new Color(0.13f, 0.77f, 0.37f)
                    : (st.Rating < 0.85f ? new Color(0.94f, 0.32f, 0.32f) : new Color(0.92f, 0.95f, 0.99f)));

                _overlay.BindTooltip(adrLbl, "tt.adr", isLocKey: true);
                _overlay.BindTooltip(kastLbl, "tt.kast", isLocKey: true);
                _overlay.BindTooltip(ratLbl, "tt.rating", isLocKey: true);

                row.Add(nickLbl);
                row.Add(roleWrap);
                row.Add(kdLbl);
                row.Add(aLbl);
                row.Add(adrLbl);
                row.Add(kastLbl);
                row.Add(hsLbl);
                row.Add(ratLbl);
                _scoreboardScroll.Add(row);
            }
        }

        private void RenderRecentMatches(CampaignSession session)
        {
            _commentaryTitle.text = Loc.Get("match.recent");
            _commentaryScroll.Clear();
            List<MatchSummaryRecord> recent = session.State.RecentMatches;
            if (recent == null || recent.Count == 0)
            {
                var empty = new Label(Loc.Get("match.no_recent"));
                empty.AddToClassList("csm-label-muted");
                _commentaryScroll.Add(empty);
                return;
            }

            for (int i = 0; i < recent.Count; i++)
            {
                MatchSummaryRecord rec = recent[i];
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--ct-left");

                var hdr = new Label($"{rec.TeamAName}  {rec.TeamAMapsWon}:{rec.TeamBMapsWon}  {rec.TeamBName}");
                hdr.AddToClassList("csm-label-bold");
                var meta = new Label($"{rec.DateIso}  ·  {rec.MapScoresSummary}  ·  MVP: {rec.MvpPlayerNickname} ({rec.MvpRating:F2})");
                meta.AddToClassList("csm-label-muted");
                meta.AddToClassList("csm-text-wrap");
                UiFonts.ApplyMono(meta);

                card.Add(hdr);
                card.Add(meta);
                _commentaryScroll.Add(card);
            }
        }
    }
}
