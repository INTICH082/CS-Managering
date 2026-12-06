using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Finance;
using CSManager.Domain.Media;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Simulation;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Media;
using CSManager.Simulation.Players;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Modular UI presenter for Stage 7: Finance, Sponsors, Infrastructure, Loans, Youth Academy, and Social Media.
    /// </summary>
    public sealed class BusinessMediaPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly Action _onStateMutated;
        private readonly Action<string> _notify;

        private Label _financeForecastBanner;
        private ScrollView _sponsorsScroll;
        private ScrollView _infraScroll;
        private ScrollView _academyReportsScroll;

        private Label _socialMetricsBanner;
        private DropdownField _dropPostType;
        private TextField _inputPostContent;
        private ScrollView _socialFeedScroll;

        public BusinessMediaPresenter(CampaignServiceHost host, Action onStateMutated, Action<string> notify)
        {
            _host = host;
            _onStateMutated = onStateMutated;
            _notify = notify;
        }

        public void Bind(VisualElement root)
        {
            _financeForecastBanner = root.Q<Label>("FinanceForecastBanner");
            _sponsorsScroll = root.Q<ScrollView>("FinanceSponsorsScroll");
            _infraScroll = root.Q<ScrollView>("FinanceInfraScroll");
            _academyReportsScroll = root.Q<ScrollView>("FinanceAcademyReportsScroll");

            root.Q<Button>("BtnTakeLoanSmall").clicked += OnTakeLoan;
            root.Q<Button>("BtnRefreshSponsorOffers").clicked += OnRefreshSponsors;
            root.Q<Button>("BtnRecruitAcademy").clicked += OnRecruitAcademy;

            _socialMetricsBanner = root.Q<Label>("SocialMetricsBanner");
            _dropPostType = root.Q<DropdownField>("DropPostType");
            _dropPostType.choices = new List<string>(Enum.GetNames(typeof(SocialPostType)));
            _dropPostType.index = 2;
            _inputPostContent = root.Q<TextField>("InputPostContent");
            _socialFeedScroll = root.Q<ScrollView>("SocialFeedScroll");

            root.Q<Button>("BtnPublishPost").clicked += OnPublishPost;
            root.Q<Button>("BtnInterviewHumble").clicked += () => OnConductInterview(InterviewTone.Humble);
            root.Q<Button>("BtnInterviewConfident").clicked += () => OnConductInterview(InterviewTone.Confident);
            root.Q<Button>("BtnInterviewTrash").clicked += () => OnConductInterview(InterviewTone.BoldTrashTalk);
            root.Q<Button>("BtnRunAdCampaign").clicked += OnRunAdCampaign;
        }

        public void RefreshAll()
        {
            RefreshFinance();
            RefreshSocial();
        }

        private void RefreshFinance()
        {
            CampaignSession session = _host.ActiveSession;
            Organization org = session?.GetPlayerOrganization();
            if (session == null || org == null || _sponsorsScroll == null) return;

            MonthlyFinancialReport forecast = FinanceService.ForecastMonthlyReport(session.State, org, session.CurrentDate);
            _financeForecastBanner.text =
                $"Баланс: ${org.Balance:N0}  |  Прогноз/мес: Доход ${forecast.TotalIncome:N0} - Расход ${forecast.TotalExpenses:N0} = " +
                $"Net {(forecast.NetCashflow >= 0 ? "+" : "")}${forecast.NetCashflow:N0}";

            // Sponsors & Offers
            _sponsorsScroll.Clear();
            for (int i = 0; i < org.Sponsors.Count; i++)
            {
                SponsorDeal d = org.Sponsors[i];
                var card = new Label(
                    $"[ACTIVE] {d.SponsorName} ({d.Industry})\n" +
                    $"База: ${d.MonthlyBasePayment:N0}/мес  |  KPI (+${d.KpiBonusPayment:N0}): Top {d.TargetMaxRank}, {d.MinMonthlyPosts} постов/мес\n" +
                    $"До {d.ExpiryDateIso}");
                card.AddToClassList("csm-card");
                card.style.whiteSpace = WhiteSpace.Normal;
                _sponsorsScroll.Add(card);
            }

            if (org.SponsorOffers != null && org.SponsorOffers.Count > 0)
            {
                _sponsorsScroll.Add(new Label("ДОСТУПНЫЕ ПРЕДЛОЖЕНИЯ") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 6, marginBottom = 4 } });
                for (int i = 0; i < org.SponsorOffers.Count; i++)
                {
                    SponsorOffer off = org.SponsorOffers[i];
                    string capturedId = off.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.Add(new Label($"{off.SponsorName} ({off.Industry}) — ${off.MonthlyBasePayment:N0}/мес") { style = { unityFontStyleAndWeight = FontStyle.Bold } });
                    card.Add(new Label($"KPI +${off.KpiBonusPayment:N0} (Top {off.TargetMaxRank}, {off.MinMonthlyPosts} пост/мес)  •  {off.DurationMonths} мес.") { style = { fontSize = 11 } });
                    var btn = new Button(() =>
                    {
                        FinanceService.SignSponsorOffer(session.State, org.Id, capturedId, session.CurrentDate, out string msg);
                        _notify(msg);
                        _onStateMutated();
                    }) { text = "Подписать спонсора" };
                    btn.AddToClassList("csm-button");
                    btn.AddToClassList("csm-button--primary");
                    btn.style.marginTop = 6;
                    card.Add(btn);
                    _sponsorsScroll.Add(card);
                }
            }

            // Infrastructure & Loans
            _infraScroll.Clear();
            OrganizationInfrastructure infra = org.Infrastructure ?? new OrganizationInfrastructure();
            AddFacilityCard(session, org, FacilityType.TrainingFacility, "Тренировочная база", infra.TrainingFacilityLevel);
            AddFacilityCard(session, org, FacilityType.MediaStudio, "Медиа-студия", infra.MediaStudioLevel);
            AddFacilityCard(session, org, FacilityType.AnalyticsLab, "Аналитический центр", infra.AnalyticsLabLevel);
            AddFacilityCard(session, org, FacilityType.YouthAcademy, "Молодёжная академия", infra.YouthAcademyLevel);

            if (org.Loans != null && org.Loans.Count > 0)
            {
                _infraScroll.Add(new Label("АКТИВНЫЕ КРЕДИТЫ") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8, marginBottom = 4 } });
                for (int i = 0; i < org.Loans.Count; i++)
                {
                    DebtLoan loan = org.Loans[i];
                    string capturedLoanId = loan.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.Add(new Label($"Остаток: ${loan.PrincipalRemaining:N0} (${loan.MonthlyPayment:N0}/мес)"));
                    var repayBtn = new Button(() =>
                    {
                        FinanceService.RepayLoanEarly(session.State, org.Id, capturedLoanId, out string msg);
                        _notify(msg);
                        _onStateMutated();
                    }) { text = "Погасить досрочно" };
                    repayBtn.AddToClassList("csm-button");
                    repayBtn.style.marginTop = 4;
                    card.Add(repayBtn);
                    _infraScroll.Add(card);
                }
            }

            // Academy Roster & Monthly Financial Reports
            _academyReportsScroll.Clear();
            if (!string.IsNullOrEmpty(org.AcademyTeamId))
            {
                List<Player> juniors = TeamRosterService.GetTeamPlayers(session.State, org.AcademyTeamId);
                _academyReportsScroll.Add(new Label($"ЮНИОРЫ АКАДЕМИИ ({juniors.Count}/6)") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } });
                for (int i = 0; i < juniors.Count; i++)
                {
                    Player jp = juniors[i];
                    string capturedPid = jp.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.Add(new Label($"{jp.Nickname} ({jp.PrimaryRole})  |  OVR {jp.OverallRating:F0} / POT {jp.Potential:F0}"));
                    var promoteBtn = new Button(() =>
                    {
                        FinanceService.PromoteAcademyPlayerToMain(session.State, org.Id, capturedPid, out string msg);
                        _notify(msg);
                        _onStateMutated();
                    }) { text = "Перевести в основу" };
                    promoteBtn.AddToClassList("csm-button");
                    promoteBtn.style.marginTop = 4;
                    card.Add(promoteBtn);
                    _academyReportsScroll.Add(card);
                }
            }

            _academyReportsScroll.Add(new Label("ИСТОРИЯ МЕСЯЧНЫХ ОТЧЁТОВ") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8, marginBottom = 4 } });
            if (org.FinancialReports != null)
            {
                for (int i = 0; i < org.FinancialReports.Count; i++)
                {
                    MonthlyFinancialReport rep = org.FinancialReports[i];
                    var lbl = new Label(
                        $"[{rep.MonthKey}] Доход: ${rep.TotalIncome:N0} | Расход: ${rep.TotalExpenses:N0} | " +
                        $"Net: {(rep.NetCashflow >= 0 ? "+" : "")}${rep.NetCashflow:N0}");
                    lbl.AddToClassList("csm-card");
                    _academyReportsScroll.Add(lbl);
                }
            }
        }

        private void AddFacilityCard(CampaignSession session, Organization org, FacilityType type, string title, int level)
        {
            var card = new VisualElement();
            card.AddToClassList("csm-card");
            card.Add(new Label($"{title}: Уровень {level} / 5") { style = { unityFontStyleAndWeight = FontStyle.Bold } });

            if (level < 5)
            {
                double cost = FinanceService.GetFacilityUpgradeCost(session.State, type, level);
                var btn = new Button(() =>
                {
                    FinanceService.UpgradeFacility(session.State, org.Id, type, session.CurrentDate, session.Rng, out string msg);
                    _notify(msg);
                    _onStateMutated();
                })
                {
                    text = level == 0 ? $"Открыть (${cost:N0})" : $"Улучшить (${cost:N0})"
                };
                btn.AddToClassList("csm-button");
                btn.style.marginTop = 4;
                card.Add(btn);
            }
            _infraScroll.Add(card);
        }

        private void RefreshSocial()
        {
            CampaignSession session = _host.ActiveSession;
            Organization org = session?.GetPlayerOrganization();
            if (session == null || org == null || _socialFeedScroll == null) return;

            MediaProfile media = org.Media ?? new MediaProfile();
            _socialMetricsBanner.text =
                $"Подписчики: {org.FanBase:N0}  |  Настроение фанатов: {media.FanSentiment}/100  |  " +
                $"Привлекательность для спонсоров: {media.SponsorAppeal}/100  |  Постов в месяце: {media.PostsThisMonth}";

            _socialFeedScroll.Clear();
            for (int i = 0; i < session.State.SocialFeed.Count; i++)
            {
                SocialPost post = session.State.SocialFeed[i];
                string reactions = post.SampleReactions != null && post.SampleReactions.Count > 0
                    ? "\n" + string.Join("\n", post.SampleReactions)
                    : "";
                var card = new Label(
                    $"[{post.DateIso}] {post.AuthorName} [{post.AuthorTag}] ({post.PostType})\n" +
                    $"{post.Content}\n" +
                    $"Likes: {post.Likes:N0}  |  Reposts: {post.Reposts:N0}  |  Comments: {post.CommentsCount:N0}  |  +{post.FanDelta} fans" +
                    reactions);
                card.AddToClassList("csm-card");
                card.style.whiteSpace = WhiteSpace.Normal;
                _socialFeedScroll.Add(card);
            }
        }

        private void OnTakeLoan()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            double amount = Math.Round(100_000.0 * session.CurrentRuleset.EconomyScaleMultiplier, 0);
            FinanceService.TakeLoan(session.State, session.State.PlayerOrgId, Math.Max(10_000.0, amount), 12, session.CurrentDate, out string msg);
            _notify(msg);
            _onStateMutated();
        }

        private void OnRefreshSponsors()
        {
            CampaignSession session = _host.ActiveSession;
            Organization org = session?.GetPlayerOrganization();
            if (org == null) return;
            FinanceService.RefreshSponsorOffers(session.State, org, session.Rng);
            _notify("Список спонсорских предложений обновлён.");
            _onStateMutated();
        }

        private void OnRecruitAcademy()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            FinanceService.RecruitAcademyProspect(session.State, session.State.PlayerOrgId, session.CurrentDate, session.Rng, out string msg);
            _notify(msg);
            _onStateMutated();
        }

        private void OnPublishPost()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            SocialPostType type = (SocialPostType)Mathf.Clamp(_dropPostType.index, 0, 5);
            SocialPost post = MediaService.PublishPost(session.State, session.State.PlayerOrgId, type, _inputPostContent.value, session.CurrentDate, session.Rng);
            _inputPostContent.value = string.Empty;
            if (post != null) _notify($"Пост опубликован! +{post.FanDelta} фанатов, {post.Likes} лайков.");
            _onStateMutated();
        }

        private void OnConductInterview(InterviewTone tone)
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            SocialPost post = MediaService.ConductInterview(session.State, session.State.PlayerOrgId, tone, session.CurrentDate, session.Rng);
            if (post != null) _notify($"Интервью ({tone}) вышло! +{post.FanDelta} фанатов.");
            _onStateMutated();
        }

        private void OnRunAdCampaign()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            double budget = Math.Max(1500.0, Math.Round(15_000.0 * session.CurrentRuleset.EconomyScaleMultiplier, 0));
            MediaService.RunAdCampaign(session.State, session.State.PlayerOrgId, budget, session.CurrentDate, session.Rng, out string msg);
            _notify(msg);
            _onStateMutated();
        }
    }
}
