using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Domain.Finance;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Analytics;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for Analytics Center: KPI tiles, Map Pool Comfort, P&L Trend Chart,
    /// Dual Radar + Mirror Comparison Bars, and Opponent Dossier with Pick/Ban badges.
    /// </summary>
    public sealed class AnalyticsViewPresenter
    {
        private readonly CampaignServiceHost _host;

        private Label _headerTitle;
        private VisualElement _kpiRow;
        private Label _mapsTitle;
        private TrendChartElement _pnlChart;
        private ScrollView _mapsScroll;
        private Label _compareTitle;
        private DropdownField _dropCompareA;
        private DropdownField _dropCompareB;
        private RadarChartElement _compareRadar;
        private ScrollView _compareScroll;
        private Label _dossierTitle;
        private DropdownField _dropOpponent;
        private ScrollView _opponentScroll;

        private readonly List<Player> _playerPool = new List<Player>();
        private readonly List<Team> _opponentPool = new List<Team>();

        public AnalyticsViewPresenter(CampaignServiceHost host)
        {
            _host = host;
        }

        public void Bind(VisualElement root)
        {
            _headerTitle = root.Q<Label>("AnalyticsHeaderTitle");
            _kpiRow = root.Q<VisualElement>("AnalyticsKpiRow");
            _mapsTitle = root.Q<Label>("AnaMapsTitle");
            _mapsScroll = root.Q<ScrollView>("AnalyticsMapsScroll");
            _compareTitle = root.Q<Label>("AnaCompareTitle");
            _dropCompareA = root.Q<DropdownField>("DropComparePlayerA");
            _dropCompareB = root.Q<DropdownField>("DropComparePlayerB");
            _compareScroll = root.Q<ScrollView>("AnalyticsCompareScroll");
            _dossierTitle = root.Q<Label>("AnaDossierTitle");
            _dropOpponent = root.Q<DropdownField>("DropAnalyticsOpponent");
            _opponentScroll = root.Q<ScrollView>("AnalyticsOpponentScroll");
            UiFonts.ApplyDisplay(_headerTitle, bold: true);

            VisualElement pnlHost = root.Q<VisualElement>("AnalyticsPnlChartHost");
            if (pnlHost != null)
            {
                _pnlChart = new TrendChartElement(120f);
                pnlHost.Add(_pnlChart);
            }

            VisualElement radarHost = root.Q<VisualElement>("AnalyticsRadarHost");
            if (radarHost != null)
            {
                _compareRadar = new RadarChartElement(165f);
                radarHost.Add(_compareRadar);
            }

            _dropCompareA.RegisterValueChangedCallback(_ => RefreshPlayerComparison());
            _dropCompareB.RegisterValueChangedCallback(_ => RefreshPlayerComparison());
            _dropOpponent.RegisterValueChangedCallback(_ => RefreshOpponentDossier());

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_headerTitle == null) return;
            _headerTitle.text = Loc.Get("ana.title");
            _mapsTitle.text = Loc.Get("ana.map_comfort");
            _compareTitle.text = Loc.Get("ana.compare");
            _dropCompareA.label = Loc.Get("ana.player_a");
            _dropCompareB.label = Loc.Get("ana.player_b");
            _dossierTitle.text = Loc.Get("ana.dossier");
            _dropOpponent.label = Loc.Get("ana.opponent_team");
            RefreshAll();
        }

        public void RefreshAll()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _mapsScroll == null) return;

            OrgAnalyticsSnapshot snap = AnalyticsService.BuildOrgSnapshot(session.State, session.State.PlayerOrgId, session.CurrentDate);
            float winRate = snap.RecentMatchesCount > 0 ? (snap.RecentWins * 100f / snap.RecentMatchesCount) : 0f;

            _kpiRow.Clear();
            _kpiRow.Add(UiWidgets.CreateKpiTile("TEAM OVR", $"{snap.TeamEffectiveRating:F1}", $"Avg Age {snap.AverageAge:F1}", accentOverride: new Color(0.96f, 0.62f, 0.04f)));
            _kpiRow.Add(UiWidgets.CreateKpiTile("FATIGUE / MORALE", $"{snap.AverageFatigue:F0}% / {snap.AverageMorale:F0}", null, accentOverride: new Color(0.22f, 0.74f, 0.97f)));
            _kpiRow.Add(UiWidgets.CreateKpiTile("ROSTER VALUE", $"${snap.TotalRosterMarketValue:N0}", null, accentOverride: new Color(0.13f, 0.77f, 0.37f)));
            _kpiRow.Add(UiWidgets.CreateKpiTile("WIN RATE", $"{winRate:F0}%", $"{snap.RecentWins}/{snap.RecentMatchesCount} matches", isLast: true));

            // P&L Chart + Map Comfort
            var pts = new List<TrendBarPoint>();
            int start = Mathf.Max(0, snap.FinancialTrend.Count - 6);
            for (int i = start; i < snap.FinancialTrend.Count; i++)
            {
                MonthlyFinancialReport rep = snap.FinancialTrend[i];
                pts.Add(new TrendBarPoint
                {
                    Label = rep.MonthKey,
                    PositiveValue = (float)rep.TotalIncome,
                    NegativeValue = (float)rep.TotalExpenses,
                    NetValue = (float)rep.NetCashflow
                });
            }
            _pnlChart?.SetPoints(pts);

            _mapsScroll.Clear();
            for (int i = 0; i < snap.MapStats.Count; i++)
            {
                MapAnalyticsRow m = snap.MapStats[i];
                _mapsScroll.Add(UiWidgets.CreateStatBar($"{m.DisplayName} (CT {m.CtBias * 100f:F0}%)", m.Comfort));
            }

            // Player Comparison Pool
            _playerPool.Clear();
            var playerChoices = new List<string>();
            var sortedPlayers = new List<Player>(session.State.Players);
            sortedPlayers.Sort((a, b) => b.OverallRating.CompareTo(a.OverallRating));
            for (int i = 0; i < Mathf.Min(60, sortedPlayers.Count); i++)
            {
                _playerPool.Add(sortedPlayers[i]);
                playerChoices.Add($"{sortedPlayers[i].Nickname} ({sortedPlayers[i].PrimaryRole}, {sortedPlayers[i].OverallRating:F0})");
            }

            int prevA = _dropCompareA.index;
            int prevB = _dropCompareB.index;
            _dropCompareA.choices = playerChoices;
            _dropCompareB.choices = playerChoices;
            if (playerChoices.Count >= 2)
            {
                _dropCompareA.index = prevA >= 0 && prevA < playerChoices.Count ? prevA : 0;
                _dropCompareB.index = prevB >= 0 && prevB < playerChoices.Count ? prevB : 1;
            }
            RefreshPlayerComparison();

            // Opponent Dossier Pool
            Team myTeam = session.GetPlayerMainTeam();
            _opponentPool.Clear();
            var oppChoices = new List<string>();
            var sortedTeams = new List<Team>(session.State.Teams);
            sortedTeams.Sort((a, b) => b.HltvPoints.CompareTo(a.HltvPoints));
            for (int i = 0; i < Mathf.Min(40, sortedTeams.Count); i++)
            {
                if (myTeam != null && sortedTeams[i].Id == myTeam.Id) continue;
                _opponentPool.Add(sortedTeams[i]);
                oppChoices.Add($"[{sortedTeams[i].Tag}] {sortedTeams[i].Name}");
            }

            int prevOpp = _dropOpponent.index;
            _dropOpponent.choices = oppChoices;
            if (oppChoices.Count > 0)
            {
                _dropOpponent.index = prevOpp >= 0 && prevOpp < oppChoices.Count ? prevOpp : 0;
            }
            RefreshOpponentDossier();
        }

        private void RefreshPlayerComparison()
        {
            if (_compareScroll == null || _playerPool.Count < 2) return;
            _compareScroll.Clear();

            Player a = _playerPool[Mathf.Clamp(_dropCompareA.index, 0, _playerPool.Count - 1)];
            Player b = _playerPool[Mathf.Clamp(_dropCompareB.index, 0, _playerPool.Count - 1)];
            _compareRadar?.SetComparison(a, b);

            PlayerComparisonPair pair = AnalyticsService.ComparePlayers(a, b);

            var hdr = new VisualElement();
            hdr.AddToClassList("csm-row");
            hdr.AddToClassList("csm-space-between");
            hdr.style.marginBottom = 8;

            var lblA = new Label($"{a.Nickname} (${a.MarketValue:N0})");
            lblA.AddToClassList("csm-badge");
            lblA.AddToClassList("csm-badge--ct");

            var lblB = new Label($"{b.Nickname} (${b.MarketValue:N0})");
            lblB.AddToClassList("csm-badge");
            lblB.AddToClassList("csm-badge--t");
            lblB.style.marginRight = 0;

            hdr.Add(lblA);
            hdr.Add(lblB);
            _compareScroll.Add(hdr);

            for (int i = 0; i < pair.StatDiffs.Count; i++)
            {
                (string name, float va, float vb) = pair.StatDiffs[i];
                _compareScroll.Add(UiWidgets.CreateDualComparisonBar(name, va, vb));
            }
        }

        private void RefreshOpponentDossier()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _opponentPool.Count == 0 || _opponentScroll == null) return;

            _opponentScroll.Clear();
            Team myTeam = session.GetPlayerMainTeam();
            Team opp = _opponentPool[Mathf.Clamp(_dropOpponent.index, 0, _opponentPool.Count - 1)];
            Organization oppOrg = session.State.Organizations.Find(o => o.Id == opp.OrganizationId);
            OpponentDossier d = AnalyticsService.AnalyzeOpponent(session.State, myTeam, opp);

            // Header Card
            var hdr = new VisualElement();
            hdr.AddToClassList("csm-card");
            hdr.style.flexDirection = FlexDirection.Row;
            hdr.style.alignItems = Align.Center;

            var badge = new ClubBadgeElement(42f);
            badge.SetClub(oppOrg?.Id, oppOrg?.LogoPresetId, opp.Tag, oppOrg?.Colors);
            badge.style.marginRight = 10;

            var info = new VisualElement();
            var nameLbl = new Label(d.TeamName);
            nameLbl.AddToClassList("csm-label-bold");
            var statsLbl = new Label($"OVR {d.EffectiveRating:F1}  ·  Synergy {d.TeamSynergy:F0}%");
            statsLbl.AddToClassList("csm-label-muted");
            UiFonts.ApplyMono(statsLbl);
            info.Add(nameLbl);
            info.Add(statsLbl);

            hdr.Add(badge);
            hdr.Add(info);
            _opponentScroll.Add(hdr);

            // Star Player Card
            var starCard = new VisualElement();
            starCard.AddToClassList("csm-card");
            starCard.AddToClassList("csm-card--accent-left");
            starCard.Add(new Label("STAR PLAYER") { style = { fontSize = 10, color = new StyleColor(new Color(0.96f, 0.62f, 0.04f)) } });
            starCard.Add(new Label($"{d.StarPlayerName}  (OVR {d.StarPlayerRating:F0})") { style = { unityFontStyleAndWeight = FontStyle.Bold } });
            _opponentScroll.Add(starCard);

            // Veto Recommendations
            var vetoCard = new VisualElement();
            vetoCard.AddToClassList("csm-card");
            vetoCard.Add(new Label("MAP VETO ADVICE") { style = { fontSize = 10, color = new StyleColor(new Color(0.58f, 0.65f, 0.73f)), marginBottom = 6 } });

            var vetoRow = new VisualElement();
            vetoRow.AddToClassList("csm-row");
            vetoRow.AddToClassList("csm-wrap");

            var pickBadge = new Label($"PICK: {d.RecommendedPickMapId.Replace("de_", "").ToUpperInvariant()}");
            pickBadge.AddToClassList("csm-badge");
            pickBadge.AddToClassList("csm-badge--success");

            var banBadge = new Label($"BAN: {d.RecommendedBanMapId.Replace("de_", "").ToUpperInvariant()}");
            banBadge.AddToClassList("csm-badge");
            banBadge.AddToClassList("csm-badge--danger");

            vetoRow.Add(pickBadge);
            vetoRow.Add(banBadge);
            vetoCard.Add(vetoRow);

            var mapNote = new Label($"Strong: {d.BestMapId}  ·  Weak: {d.WeakestMapId}");
            mapNote.AddToClassList("csm-label-muted");
            mapNote.style.marginTop = 6;
            vetoCard.Add(mapNote);
            _opponentScroll.Add(vetoCard);

            // AI Note
            var aiCard = new VisualElement();
            aiCard.AddToClassList("csm-card");
            aiCard.AddToClassList("csm-card--ct-left");
            aiCard.Add(new Label("AI PROFILE") { style = { fontSize = 10, color = new StyleColor(new Color(0.22f, 0.74f, 0.97f)), marginBottom = 2 } });
            var aiLbl = new Label(d.AiStrategyNote);
            aiLbl.AddToClassList("csm-label-primary");
            aiLbl.AddToClassList("csm-text-wrap");
            aiCard.Add(aiLbl);
            _opponentScroll.Add(aiCard);
        }
    }
}
