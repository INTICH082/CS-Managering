using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Finance;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Simulation;
using CSManager.Simulation.Analytics;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Modular UI presenter for Stage 8: Analytics Center (Team/Map stats, Player Comparison, Opponent Dossier, Financial P&L).
    /// </summary>
    public sealed class AnalyticsViewPresenter
    {
        private readonly CampaignServiceHost _host;

        private Label _analyticsKpiBanner;
        private ScrollView _analyticsMapsScroll;
        private DropdownField _dropCompareA;
        private DropdownField _dropCompareB;
        private ScrollView _analyticsCompareScroll;
        private DropdownField _dropOpponentDossier;
        private Label _opponentDossierLabel;

        private readonly List<Player> _playerPool = new List<Player>();
        private readonly List<Team> _opponentPool = new List<Team>();

        public AnalyticsViewPresenter(CampaignServiceHost host)
        {
            _host = host;
        }

        public void Bind(VisualElement root)
        {
            _analyticsKpiBanner = root.Q<Label>("AnalyticsKpiBanner");
            _analyticsMapsScroll = root.Q<ScrollView>("AnalyticsMapsScroll");
            _dropCompareA = root.Q<DropdownField>("DropComparePlayerA");
            _dropCompareB = root.Q<DropdownField>("DropComparePlayerB");
            _analyticsCompareScroll = root.Q<ScrollView>("AnalyticsCompareScroll");
            _dropOpponentDossier = root.Q<DropdownField>("DropAnalyticsOpponent");
            _opponentDossierLabel = root.Q<Label>("AnalyticsOpponentDossier");

            _dropCompareA.RegisterValueChangedCallback(_ => RefreshPlayerComparison());
            _dropCompareB.RegisterValueChangedCallback(_ => RefreshPlayerComparison());
            _dropOpponentDossier.RegisterValueChangedCallback(_ => RefreshOpponentDossier());
        }

        public void RefreshAll()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _analyticsMapsScroll == null) return;

            OrgAnalyticsSnapshot snap = AnalyticsService.BuildOrgSnapshot(session.State, session.State.PlayerOrgId, session.CurrentDate);
            float winRate = snap.RecentMatchesCount > 0 ? (snap.RecentWins * 100f / snap.RecentMatchesCount) : 0f;

            _analyticsKpiBanner.text =
                $"Team OVR: {snap.TeamEffectiveRating:F1}  |  Avg Age: {snap.AverageAge:F1}  |  Fatigue: {snap.AverageFatigue:F0}%  |  " +
                $"Morale: {snap.AverageMorale:F0}  |  Roster Value: ${snap.TotalRosterMarketValue:N0}  |  " +
                $"Training Eff: {snap.TrainingEfficiencyPercent:F0}%  |  Matches: {snap.RecentWins}/{snap.RecentMatchesCount} ({winRate:F0}%)";

            // Map Stats & Financial Trend
            _analyticsMapsScroll.Clear();
            _analyticsMapsScroll.Add(new Label("МАППУЛ И КОМФОРТ КАРТ") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 6 } });
            for (int i = 0; i < snap.MapStats.Count; i++)
            {
                MapAnalyticsRow m = snap.MapStats[i];
                AddComparisonBar(_analyticsMapsScroll, $"{m.DisplayName} (CT {m.CtBias * 100f:F0}%)", m.Comfort, 0f, false);
            }

            _analyticsMapsScroll.Add(new Label("ФИНАНСОВЫЙ ПРОГНОЗ И ТРЕНД") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 10, marginBottom = 4 } });
            for (int i = 0; i < Mathf.Min(6, snap.FinancialTrend.Count); i++)
            {
                MonthlyFinancialReport rep = snap.FinancialTrend[i];
                var lbl = new Label($"[{rep.MonthKey}] In: ${rep.TotalIncome:N0} | Out: ${rep.TotalExpenses:N0} | Net: {(rep.NetCashflow >= 0 ? "+" : "")}${rep.NetCashflow:N0}");
                lbl.AddToClassList("csm-card");
                _analyticsMapsScroll.Add(lbl);
            }

            // Populate Player Comparison Dropdowns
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

            // Populate Opponent Dossier Dropdown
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

            int prevOpp = _dropOpponentDossier.index;
            _dropOpponentDossier.choices = oppChoices;
            if (oppChoices.Count > 0)
            {
                _dropOpponentDossier.index = prevOpp >= 0 && prevOpp < oppChoices.Count ? prevOpp : 0;
            }
            RefreshOpponentDossier();
        }

        private void RefreshPlayerComparison()
        {
            if (_analyticsCompareScroll == null || _playerPool.Count < 2) return;
            _analyticsCompareScroll.Clear();

            Player a = _playerPool[Mathf.Clamp(_dropCompareA.index, 0, _playerPool.Count - 1)];
            Player b = _playerPool[Mathf.Clamp(_dropCompareB.index, 0, _playerPool.Count - 1)];
            PlayerComparisonPair pair = AnalyticsService.ComparePlayers(a, b);

            _analyticsCompareScroll.Add(new Label($"{a.Nickname} (${a.MarketValue:N0})  VS  {b.Nickname} (${b.MarketValue:N0})")
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 6 }
            });

            for (int i = 0; i < pair.StatDiffs.Count; i++)
            {
                (string name, float va, float vb) = pair.StatDiffs[i];
                AddComparisonBar(_analyticsCompareScroll, name, va, vb, showBoth: true);
            }
        }

        private void RefreshOpponentDossier()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null || _opponentPool.Count == 0 || _opponentDossierLabel == null) return;

            Team myTeam = session.GetPlayerMainTeam();
            Team opp = _opponentPool[Mathf.Clamp(_dropOpponentDossier.index, 0, _opponentPool.Count - 1)];
            OpponentDossier d = AnalyticsService.AnalyzeOpponent(session.State, myTeam, opp);

            _opponentDossierLabel.text =
                $"АНАЛИЗ СОПЕРНИКА: {d.TeamName}\n" +
                $"Сила состава: {d.EffectiveRating:F1}  |  Синергия: {d.TeamSynergy:F0}%\n" +
                $"Звезда: {d.StarPlayerName} ({d.StarPlayerRating:F0})\n" +
                $"Сильная карта соперника: {d.BestMapId}  |  Слабая: {d.WeakestMapId}\n" +
                $"Рекомендуемый PICK: {d.RecommendedPickMapId}  |  Рекомендуемый BAN: {d.RecommendedBanMapId}\n" +
                $"Стратегия AI: {d.AiStrategyNote}";
        }

        private static void AddComparisonBar(VisualElement parent, string label, float valA, float valB, bool showBoth)
        {
            var row = new VisualElement();
            row.AddToClassList("csm-stat-row");

            var lbl = new Label(label);
            lbl.AddToClassList("csm-stat-label");

            var barBg = new VisualElement();
            barBg.AddToClassList("csm-stat-bar-bg");
            var fillA = new VisualElement();
            fillA.AddToClassList("csm-stat-bar-fill");
            fillA.style.width = Length.Percent(Mathf.Clamp(valA, 0f, 100f));
            fillA.style.backgroundColor = new StyleColor(valA >= valB ? new Color(0.13f, 0.77f, 0.37f) : new Color(0.96f, 0.62f, 0.04f));
            barBg.Add(fillA);

            string valueStr = showBoth ? $"{valA:F0}/{valB:F0}" : $"{valA:F0}";
            var valLbl = new Label(valueStr) { style = { width = 56, fontSize = 11, unityTextAlign = TextAnchor.MiddleRight } };

            row.Add(lbl);
            row.Add(barBg);
            row.Add(valLbl);
            parent.Add(row);
        }
    }
}
