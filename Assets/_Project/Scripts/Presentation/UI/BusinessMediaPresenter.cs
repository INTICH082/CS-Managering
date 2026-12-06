using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Domain.Finance;
using CSManager.Domain.Media;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Presentation.UI.Widgets;
using CSManager.Simulation;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Media;
using CSManager.Simulation.Players;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Presenter for Finance, Sponsors, Infrastructure, Loans, Youth Academy, and Social Media.
    /// </summary>
    public sealed class BusinessMediaPresenter
    {
        private readonly CampaignServiceHost _host;
        private readonly UiOverlayService _overlay;
        private readonly Action _onStateMutated;

        private Label _financeHeaderTitle;
        private VisualElement _financeKpiRow;
        private Label _financeSponsorsTitle;
        private Button _btnRefreshSponsors;
        private ScrollView _sponsorsScroll;
        private Label _financeInfraTitle;
        private Button _btnTakeLoan;
        private ScrollView _infraScroll;
        private Label _financeAcademyTitle;
        private Button _btnRecruitAcademy;
        private TrendChartElement _pnlChart;
        private ScrollView _academyReportsScroll;

        private Label _socialHeaderTitle;
        private VisualElement _socialKpiRow;
        private Label _socialComposerTitle;
        private Label _socialInterviewsTitle;
        private Label _socialFeedTitle;
        private DropdownField _dropPostType;
        private TextField _inputPostContent;
        private Button _btnPublishPost;
        private Button _btnIntHumble;
        private Button _btnIntConfident;
        private Button _btnIntTrash;
        private Button _btnAdCampaign;
        private ScrollView _socialFeedScroll;

        public BusinessMediaPresenter(CampaignServiceHost host, UiOverlayService overlay, Action onStateMutated)
        {
            _host = host;
            _overlay = overlay;
            _onStateMutated = onStateMutated;
        }

        public void Bind(VisualElement root)
        {
            _financeHeaderTitle = root.Q<Label>("FinanceHeaderTitle");
            _financeKpiRow = root.Q<VisualElement>("FinanceKpiRow");
            _financeSponsorsTitle = root.Q<Label>("FinanceSponsorsTitle");
            _btnRefreshSponsors = root.Q<Button>("BtnRefreshSponsorOffers");
            _sponsorsScroll = root.Q<ScrollView>("FinanceSponsorsScroll");
            _financeInfraTitle = root.Q<Label>("FinanceInfraTitle");
            _btnTakeLoan = root.Q<Button>("BtnTakeLoanSmall");
            _infraScroll = root.Q<ScrollView>("FinanceInfraScroll");
            _financeAcademyTitle = root.Q<Label>("FinanceAcademyTitle");
            _btnRecruitAcademy = root.Q<Button>("BtnRecruitAcademy");
            _academyReportsScroll = root.Q<ScrollView>("FinanceAcademyReportsScroll");
            UiFonts.ApplyDisplay(_financeHeaderTitle, bold: true);

            VisualElement chartHost = root.Q<VisualElement>("FinancePnlChartHost");
            if (chartHost != null)
            {
                _pnlChart = new TrendChartElement(135f);
                chartHost.Add(_pnlChart);
            }

            _btnTakeLoan.clicked += OnTakeLoan;
            _btnRefreshSponsors.clicked += OnRefreshSponsors;
            _btnRecruitAcademy.clicked += OnRecruitAcademy;

            _socialHeaderTitle = root.Q<Label>("SocialHeaderTitle");
            _socialKpiRow = root.Q<VisualElement>("SocialKpiRow");
            _socialComposerTitle = root.Q<Label>("SocialComposerTitle");
            _socialInterviewsTitle = root.Q<Label>("SocialInterviewsTitle");
            _socialFeedTitle = root.Q<Label>("SocialFeedTitle");
            _dropPostType = root.Q<DropdownField>("DropPostType");
            _inputPostContent = root.Q<TextField>("InputPostContent");
            _btnPublishPost = root.Q<Button>("BtnPublishPost");
            _btnIntHumble = root.Q<Button>("BtnInterviewHumble");
            _btnIntConfident = root.Q<Button>("BtnInterviewConfident");
            _btnIntTrash = root.Q<Button>("BtnInterviewTrash");
            _btnAdCampaign = root.Q<Button>("BtnRunAdCampaign");
            _socialFeedScroll = root.Q<ScrollView>("SocialFeedScroll");
            UiFonts.ApplyDisplay(_socialHeaderTitle, bold: true);

            _dropPostType.choices = new List<string>(Enum.GetNames(typeof(SocialPostType)));
            _dropPostType.index = 2;

            _btnPublishPost.clicked += OnPublishPost;
            _btnIntHumble.clicked += () => OnConductInterview(InterviewTone.Humble);
            _btnIntConfident.clicked += () => OnConductInterview(InterviewTone.Confident);
            _btnIntTrash.clicked += () => OnConductInterview(InterviewTone.BoldTrashTalk);
            _btnAdCampaign.clicked += OnRunAdCampaign;

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            if (_financeHeaderTitle == null) return;
            _financeHeaderTitle.text = Loc.Get("fin.title");
            _financeSponsorsTitle.text = Loc.Get("fin.sponsors");
            _btnRefreshSponsors.text = Loc.Get("fin.refresh_sponsors");
            _financeInfraTitle.text = Loc.Get("fin.infra_loans");
            _btnTakeLoan.text = Loc.Format("fin.take_loan", 100);
            _financeAcademyTitle.text = Loc.Get("fin.academy_pnl");
            _btnRecruitAcademy.text = Loc.Get("fin.recruit_junior");

            _socialHeaderTitle.text = Loc.Get("soc.title");
            _socialComposerTitle.text = Loc.Get("soc.composer");
            _dropPostType.label = Loc.Get("soc.post_type");
            _inputPostContent.label = Loc.Get("soc.post_text");
            _btnPublishPost.text = Loc.Get("soc.publish");
            _socialInterviewsTitle.text = Loc.Get("soc.interviews");
            _btnIntHumble.text = Loc.Get("soc.int_humble");
            _btnIntConfident.text = Loc.Get("soc.int_confident");
            _btnIntTrash.text = Loc.Get("soc.int_trash");
            _btnAdCampaign.text = Loc.Format("soc.ad_campaign", 15000);
            _socialFeedTitle.text = Loc.Get("soc.feed");

            RefreshAll();
        }

        public void RefreshView(string viewKey)
        {
            if (viewKey == "Finance") RefreshFinance();
            else if (viewKey == "Social") RefreshSocial();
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
            string sign = forecast.NetCashflow >= 0 ? "+" : "";

            _financeKpiRow.Clear();
            _financeKpiRow.Add(UiWidgets.CreateKpiTile(Loc.Get("top.budget"), $"${org.Balance:N0}", null, accentOverride: org.Balance < 0 ? new Color(0.94f, 0.27f, 0.27f) : new Color(0.13f, 0.77f, 0.37f)));
            _financeKpiRow.Add(UiWidgets.CreateKpiTile("INCOME / MO", $"${forecast.TotalIncome:N0}", null, accentOverride: new Color(0.13f, 0.77f, 0.37f)));
            _financeKpiRow.Add(UiWidgets.CreateKpiTile("EXPENSES / MO", $"${forecast.TotalExpenses:N0}", null, accentOverride: new Color(0.98f, 0.57f, 0.24f)));
            _financeKpiRow.Add(UiWidgets.CreateKpiTile("NET CASHFLOW", $"{sign}${forecast.NetCashflow:N0}", null, isLast: true));

            // Sponsors
            _sponsorsScroll.Clear();
            int postsThisMonth = org.Media != null ? org.Media.PostsThisMonth : 0;
            for (int i = 0; i < org.Sponsors.Count; i++)
            {
                SponsorDeal d = org.Sponsors[i];
                var card = new VisualElement();
                card.AddToClassList("csm-card");
                card.AddToClassList("csm-card--success-left");

                var hdr = new Label($"{d.SponsorName} ({d.Industry})");
                hdr.AddToClassList("csm-label-bold");
                var pay = new Label($"${d.MonthlyBasePayment:N0}{Loc.Get("common.per_month")}  ·  KPI +${d.KpiBonusPayment:N0} (Top {d.TargetMaxRank})");
                pay.AddToClassList("csm-label-muted");
                UiFonts.ApplyMono(pay);

                float postPct = d.MinMonthlyPosts > 0 ? Mathf.Clamp01(postsThisMonth / (float)d.MinMonthlyPosts) * 100f : 100f;
                var postBar = UiWidgets.CreateStatBar($"Posts {postsThisMonth}/{d.MinMonthlyPosts}", postPct);
                postBar.style.marginTop = 6;

                var exp = new Label($"Expires: {d.ExpiryDateIso}");
                exp.AddToClassList("csm-label-dim");
                card.Add(hdr);
                card.Add(pay);
                card.Add(postBar);
                card.Add(exp);
                _sponsorsScroll.Add(card);
            }

            if (org.SponsorOffers != null && org.SponsorOffers.Count > 0)
            {
                _sponsorsScroll.Add(UiWidgets.CreateSectionHeader("AVAILABLE OFFERS"));
                for (int i = 0; i < org.SponsorOffers.Count; i++)
                {
                    SponsorOffer off = org.SponsorOffers[i];
                    string capturedId = off.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.Add(new Label($"{off.SponsorName} ({off.Industry})") { style = { unityFontStyleAndWeight = FontStyle.Bold } });
                    var meta = new Label($"${off.MonthlyBasePayment:N0}{Loc.Get("common.per_month")}  ·  KPI +${off.KpiBonusPayment:N0} (Top {off.TargetMaxRank}, {off.MinMonthlyPosts}p)  ·  {off.DurationMonths}m");
                    meta.AddToClassList("csm-label-muted");
                    meta.AddToClassList("csm-text-wrap");
                    UiFonts.ApplyMono(meta);

                    var btn = new Button(() =>
                    {
                        FinanceService.SignSponsorOffer(session.State, org.Id, capturedId, session.CurrentDate, out string msg);
                        _overlay.ShowToast(msg);
                        _onStateMutated?.Invoke();
                    }) { text = Loc.Get("fin.sign_sponsor") };
                    btn.AddToClassList("csm-button");
                    btn.AddToClassList("csm-button--sm");
                    btn.AddToClassList("csm-button--primary");
                    btn.style.marginTop = 6;
                    btn.style.alignSelf = Align.FlexStart;

                    card.Add(meta);
                    card.Add(btn);
                    _sponsorsScroll.Add(card);
                }
            }

            // Infrastructure & Loans
            _infraScroll.Clear();
            OrganizationInfrastructure infra = org.Infrastructure ?? new OrganizationInfrastructure();
            AddFacilityCard(session, org, FacilityType.TrainingFacility, "Training Facility", infra.TrainingFacilityLevel);
            AddFacilityCard(session, org, FacilityType.MediaStudio, "Media Studio", infra.MediaStudioLevel);
            AddFacilityCard(session, org, FacilityType.AnalyticsLab, "Analytics Lab", infra.AnalyticsLabLevel);
            AddFacilityCard(session, org, FacilityType.YouthAcademy, "Youth Academy", infra.YouthAcademyLevel);

            if (org.Loans != null && org.Loans.Count > 0)
            {
                _infraScroll.Add(UiWidgets.CreateSectionHeader("ACTIVE LOANS"));
                for (int i = 0; i < org.Loans.Count; i++)
                {
                    DebtLoan loan = org.Loans[i];
                    string capturedLoanId = loan.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.AddToClassList("csm-card--danger-left");

                    var lbl = new Label($"Remaining: ${loan.PrincipalRemaining:N0} (${loan.MonthlyPayment:N0}{Loc.Get("common.per_month")})");
                    lbl.AddToClassList("csm-label-bold");
                    UiFonts.ApplyMono(lbl);

                    var repayBtn = new Button(() =>
                    {
                        FinanceService.RepayLoanEarly(session.State, org.Id, capturedLoanId, out string msg);
                        _overlay.ShowToast(msg);
                        _onStateMutated?.Invoke();
                    }) { text = Loc.Get("fin.repay_loan") };
                    repayBtn.AddToClassList("csm-button");
                    repayBtn.AddToClassList("csm-button--sm");
                    repayBtn.style.marginTop = 6;
                    repayBtn.style.alignSelf = Align.FlexStart;

                    card.Add(lbl);
                    card.Add(repayBtn);
                    _infraScroll.Add(card);
                }
            }

            // P&L Chart
            var chartPts = new List<TrendBarPoint>();
            if (org.FinancialReports != null)
            {
                int start = Mathf.Max(0, org.FinancialReports.Count - 6);
                for (int i = start; i < org.FinancialReports.Count; i++)
                {
                    MonthlyFinancialReport rep = org.FinancialReports[i];
                    chartPts.Add(new TrendBarPoint
                    {
                        Label = rep.MonthKey,
                        PositiveValue = (float)rep.TotalIncome,
                        NegativeValue = (float)rep.TotalExpenses,
                        NetValue = (float)rep.NetCashflow
                    });
                }
            }
            if (chartPts.Count == 0)
            {
                chartPts.Add(new TrendBarPoint
                {
                    Label = "Est",
                    PositiveValue = (float)forecast.TotalIncome,
                    NegativeValue = (float)forecast.TotalExpenses,
                    NetValue = (float)forecast.NetCashflow
                });
            }
            _pnlChart?.SetPoints(chartPts);

            // Academy & Reports
            _academyReportsScroll.Clear();
            if (!string.IsNullOrEmpty(org.AcademyTeamId))
            {
                List<Player> juniors = TeamRosterService.GetTeamPlayers(session.State, org.AcademyTeamId);
                _academyReportsScroll.Add(UiWidgets.CreateSectionHeader($"ACADEMY ({juniors.Count}/6)"));
                for (int i = 0; i < juniors.Count; i++)
                {
                    Player jp = juniors[i];
                    string capturedPid = jp.Id;
                    var card = new VisualElement();
                    card.AddToClassList("csm-card");
                    card.style.flexDirection = FlexDirection.Row;
                    card.style.justifyContent = Justify.SpaceBetween;
                    card.style.alignItems = Align.Center;

                    var left = new VisualElement();
                    var nameLbl = new Label($"{jp.Nickname} ({jp.PrimaryRole})");
                    nameLbl.AddToClassList("csm-label-bold");
                    var statLbl = new Label($"OVR {jp.OverallRating:F0} / POT {jp.Potential:F0}");
                    statLbl.AddToClassList("csm-label-dim");
                    UiFonts.ApplyMono(statLbl);
                    left.Add(nameLbl);
                    left.Add(statLbl);

                    var promoteBtn = new Button(() =>
                    {
                        FinanceService.PromoteAcademyPlayerToMain(session.State, org.Id, capturedPid, out string msg);
                        _overlay.ShowToast(msg);
                        _onStateMutated?.Invoke();
                    }) { text = Loc.Get("fin.promote_junior") };
                    promoteBtn.AddToClassList("csm-button");
                    promoteBtn.AddToClassList("csm-button--sm");
                    promoteBtn.AddToClassList("csm-button--primary");
                    promoteBtn.style.marginRight = 0;

                    card.Add(left);
                    card.Add(promoteBtn);
                    _academyReportsScroll.Add(card);
                }
            }

            _academyReportsScroll.Add(UiWidgets.CreateSectionHeader("MONTHLY REPORTS"));
            if (org.FinancialReports != null)
            {
                for (int i = org.FinancialReports.Count - 1; i >= 0; i--)
                {
                    MonthlyFinancialReport rep = org.FinancialReports[i];
                    var card = new VisualElement();
                    card.AddToClassList("csm-table-row");
                    card.Add(new Label(rep.MonthKey) { style = { width = 70, fontSize = 11 } });
                    var inc = new Label($"+${rep.TotalIncome:N0}") { style = { flexGrow = 1, fontSize = 11, color = new StyleColor(new Color(0.13f, 0.77f, 0.37f)) } };
                    var exp = new Label($"-${rep.TotalExpenses:N0}") { style = { flexGrow = 1, fontSize = 11, color = new StyleColor(new Color(0.94f, 0.35f, 0.35f)) } };
                    var net = new Label($"{(rep.NetCashflow >= 0 ? "+" : "")}${rep.NetCashflow:N0}") { style = { width = 85, fontSize = 11, unityTextAlign = TextAnchor.MiddleRight } };
                    UiFonts.ApplyMono(inc);
                    UiFonts.ApplyMono(exp);
                    UiFonts.ApplyMono(net, bold: true);
                    card.Add(inc);
                    card.Add(exp);
                    card.Add(net);
                    _academyReportsScroll.Add(card);
                }
            }
        }

        private void AddFacilityCard(CampaignSession session, Organization org, FacilityType type, string title, int level)
        {
            var card = new VisualElement();
            card.AddToClassList("csm-card");

            var top = new VisualElement();
            top.AddToClassList("csm-row");
            top.AddToClassList("csm-space-between");

            var nameLbl = new Label(title);
            nameLbl.AddToClassList("csm-label-bold");

            var lvlLbl = new Label($"LVL {level}/5");
            lvlLbl.AddToClassList("csm-badge");
            lvlLbl.AddToClassList("csm-badge--ct");
            lvlLbl.style.marginRight = 0;
            UiFonts.ApplyMono(lvlLbl, bold: true);

            top.Add(nameLbl);
            top.Add(lvlLbl);
            card.Add(top);
            card.Add(UiWidgets.CreateLevelPips(level));

            if (level < 5)
            {
                double cost = FinanceService.GetFacilityUpgradeCost(session.State, type, level);
                var btn = new Button(() =>
                {
                    FinanceService.UpgradeFacility(session.State, org.Id, type, session.CurrentDate, session.Rng, out string msg);
                    _overlay.ShowToast(msg);
                    _onStateMutated?.Invoke();
                })
                {
                    text = level == 0 ? Loc.Format("fin.unlock", cost) : Loc.Format("fin.upgrade", cost)
                };
                btn.AddToClassList("csm-button");
                btn.AddToClassList("csm-button--sm");
                btn.style.alignSelf = Align.FlexStart;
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
            _socialKpiRow.Clear();
            _socialKpiRow.Add(UiWidgets.CreateKpiTile("FOLLOWERS", $"{org.FanBase:N0}", null, accentOverride: new Color(0.22f, 0.74f, 0.97f)));
            _socialKpiRow.Add(UiWidgets.CreateKpiTile("FAN SENTIMENT", $"{media.FanSentiment}/100", null, accentOverride: new Color(0.13f, 0.77f, 0.37f)));
            _socialKpiRow.Add(UiWidgets.CreateKpiTile("SPONSOR APPEAL", $"{media.SponsorAppeal}/100", null, accentOverride: new Color(0.96f, 0.62f, 0.04f)));
            _socialKpiRow.Add(UiWidgets.CreateKpiTile("POSTS (MONTH)", $"{media.PostsThisMonth}", null, isLast: true));

            _socialFeedScroll.Clear();
            for (int i = 0; i < session.State.SocialFeed.Count; i++)
            {
                SocialPost post = session.State.SocialFeed[i];
                Organization authorOrg = session.State.Organizations.Find(o => o.Tag == post.AuthorTag);

                var card = new VisualElement();
                card.AddToClassList("csm-card");

                var header = new VisualElement();
                header.AddToClassList("csm-row");
                header.AddToClassList("csm-space-between");

                var left = new VisualElement();
                left.AddToClassList("csm-row");

                var badge = new ClubBadgeElement(30f);
                badge.SetClub(authorOrg?.Id, authorOrg?.LogoPresetId, post.AuthorTag, authorOrg?.Colors);
                badge.style.marginRight = 8;

                var authorInfo = new VisualElement();
                var nameLbl = new Label($"{post.AuthorName}  @{post.AuthorTag.ToLowerInvariant()}");
                nameLbl.AddToClassList("csm-label-bold");
                var dateLbl = new Label($"{post.DateIso} · {post.PostType}");
                dateLbl.AddToClassList("csm-label-dim");
                authorInfo.Add(nameLbl);
                authorInfo.Add(dateLbl);

                left.Add(badge);
                left.Add(authorInfo);

                var fanDelta = new Label($"+{post.FanDelta} fans");
                fanDelta.AddToClassList("csm-badge");
                fanDelta.AddToClassList("csm-badge--success");
                fanDelta.style.marginRight = 0;
                UiFonts.ApplyMono(fanDelta, bold: true);

                header.Add(left);
                header.Add(fanDelta);
                card.Add(header);

                var body = new Label(post.Content);
                body.AddToClassList("csm-label-primary");
                body.AddToClassList("csm-text-wrap");
                body.style.marginTop = 8;
                body.style.marginBottom = 8;
                card.Add(body);

                var metrics = new Label($"Likes: {post.Likes:N0}   ·   Reposts: {post.Reposts:N0}   ·   Replies: {post.CommentsCount:N0}");
                metrics.AddToClassList("csm-label-muted");
                UiFonts.ApplyMono(metrics);
                card.Add(metrics);

                if (post.SampleReactions != null && post.SampleReactions.Count > 0)
                {
                    var repliesBox = new VisualElement();
                    repliesBox.AddToClassList("csm-well");
                    repliesBox.style.marginTop = 8;
                    for (int r = 0; r < post.SampleReactions.Count; r++)
                    {
                        var replyLbl = new Label(post.SampleReactions[r]);
                        replyLbl.AddToClassList("csm-label-muted");
                        replyLbl.AddToClassList("csm-text-wrap");
                        replyLbl.style.fontSize = 11;
                        replyLbl.style.marginBottom = 2;
                        repliesBox.Add(replyLbl);
                    }
                    card.Add(repliesBox);
                }

                _socialFeedScroll.Add(card);
            }
        }

        private void OnTakeLoan()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            double amount = Math.Round(100_000.0 * session.CurrentRuleset.EconomyScaleMultiplier, 0);
            double finalAmount = Math.Max(10_000.0, amount);

            _overlay.ShowConfirm(
                Loc.Get("modal.loan_title"),
                Loc.Format("modal.loan_msg", finalAmount),
                () =>
                {
                    FinanceService.TakeLoan(session.State, session.State.PlayerOrgId, finalAmount, 12, session.CurrentDate, out string msg);
                    _overlay.ShowToast(msg);
                    _onStateMutated?.Invoke();
                },
                isDanger: false);
        }

        private void OnRefreshSponsors()
        {
            CampaignSession session = _host.ActiveSession;
            Organization org = session?.GetPlayerOrganization();
            if (org == null) return;
            FinanceService.RefreshSponsorOffers(session.State, org, session.Rng);
            _overlay.ShowToast("Sponsor offers refreshed.");
            _onStateMutated?.Invoke();
        }

        private void OnRecruitAcademy()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            FinanceService.RecruitAcademyProspect(session.State, session.State.PlayerOrgId, session.CurrentDate, session.Rng, out string msg);
            _overlay.ShowToast(msg);
            _onStateMutated?.Invoke();
        }

        private void OnPublishPost()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            SocialPostType type = (SocialPostType)Mathf.Clamp(_dropPostType.index, 0, 5);
            SocialPost post = MediaService.PublishPost(session.State, session.State.PlayerOrgId, type, _inputPostContent.value, session.CurrentDate, session.Rng);
            _inputPostContent.value = string.Empty;
            if (post != null) _overlay.ShowToast($"Published! +{post.FanDelta} fans", ToastKind.Success);
            _onStateMutated?.Invoke();
        }

        private void OnConductInterview(InterviewTone tone)
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            SocialPost post = MediaService.ConductInterview(session.State, session.State.PlayerOrgId, tone, session.CurrentDate, session.Rng);
            if (post != null) _overlay.ShowToast($"Interview ({tone}) +{post.FanDelta} fans", ToastKind.Success);
            _onStateMutated?.Invoke();
        }

        private void OnRunAdCampaign()
        {
            CampaignSession session = _host.ActiveSession;
            if (session == null) return;
            double budget = Math.Max(1500.0, Math.Round(15_000.0 * session.CurrentRuleset.EconomyScaleMultiplier, 0));
            MediaService.RunAdCampaign(session.State, session.State.PlayerOrgId, budget, session.CurrentDate, session.Rng, out string msg);
            _overlay.ShowToast(msg);
            _onStateMutated?.Invoke();
        }
    }
}
