using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Media;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.World;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Simulation.Media
{
    public static class MediaService
    {
        private static readonly string[] PositiveReactions =
        {
            "@cs_fan99: Huge W from the org! Let's go!",
            "@hltv_enjoyer: Love the transparency and energy!",
            "@frag_hunter: This squad is about to cook on LAN.",
            "@esports_insider: Smart branding move right before the tournament."
        };

        private static readonly string[] SpicyReactions =
        {
            "@dramahound: Shots fired!! Bookmarking this for the rematch!",
            "@toxic_global: Bold talk, better back it up on the server.",
            "@major_watcher: Spicy interview! Love rivalries coming back!"
        };

        public static SocialPost PublishPost(
            WorldState state,
            string orgId,
            SocialPostType type,
            string customMessage,
            GameDate currentDate,
            IRandom rng)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null) return null;
            if (org.Media == null) org.Media = new MediaProfile();

            StaffModifierSummary mods = StaffService.GetModifiers(state, orgId);
            int studioLvl = org.Infrastructure?.MediaStudioLevel ?? 1;
            float studioBoost = 1f + (studioLvl - 1) * 0.22f;

            double reachFactor = (0.04 + (org.Reputation / 2500.0)) * studioBoost * mods.FanGrowthMultiplier;
            int likes = Math.Max(15, (int)(org.FanBase * reachFactor * rng.Range(0.75f, 1.35f)));
            int reposts = Math.Max(2, (int)(likes * rng.Range(0.10f, 0.22f)));
            int comments = Math.Max(3, (int)(likes * rng.Range(0.06f, 0.16f)));
            int fanDelta = Math.Max(12, (int)(likes * rng.Range(0.08f, 0.16f)));

            org.FanBase += fanDelta;
            org.Media.PostsThisMonth++;
            org.Media.FanSentiment = Math.Min(100, org.Media.FanSentiment + 2);
            org.Media.SponsorAppeal = Math.Min(100, org.Media.SponsorAppeal + (type == SocialPostType.SponsorActivation ? 4 : 2));

            string content = string.IsNullOrWhiteSpace(customMessage)
                ? DefaultMessageForType(org, type)
                : customMessage.Trim();

            var post = new SocialPost
            {
                Id = "post_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                DateIso = currentDate.ToIsoString(),
                AuthorOrgId = org.Id,
                AuthorName = org.Name,
                AuthorTag = org.Tag,
                PostType = type,
                Content = content,
                Likes = likes,
                Reposts = reposts,
                CommentsCount = comments,
                FanDelta = fanDelta,
                SampleReactions = new List<string>
                {
                    PositiveReactions[rng.NextInt(PositiveReactions.Length)],
                    PositiveReactions[rng.NextInt(PositiveReactions.Length)]
                }
            };

            state.SocialFeed.Insert(0, post);
            if (state.SocialFeed.Count > 80) state.SocialFeed.RemoveRange(80, state.SocialFeed.Count - 80);
            return post;
        }

        public static SocialPost ConductInterview(
            WorldState state,
            string orgId,
            InterviewTone tone,
            GameDate currentDate,
            IRandom rng)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null) return null;
            if (org.Media == null) org.Media = new MediaProfile();

            string quote;
            int sentimentDelta;
            int repDelta;
            float moraleDelta;

            switch (tone)
            {
                case InterviewTone.BoldTrashTalk:
                    quote = $"[{org.Tag} Interview] \"We aren't afraid of anyone in the bracket. See you on LAN.\"";
                    sentimentDelta = rng.Chance(0.6) ? 4 : -4;
                    repDelta = 5;
                    moraleDelta = 3f;
                    break;
                case InterviewTone.Confident:
                    quote = $"[{org.Tag} Interview] \"Our prep has been sharp and we're aiming for playoffs.\"";
                    sentimentDelta = 3;
                    repDelta = 3;
                    moraleDelta = 2f;
                    break;
                default:
                    quote = $"[{org.Tag} Interview] \"Respect to our opponents — we're taking it one map at a time.\"";
                    sentimentDelta = 4;
                    repDelta = 2;
                    moraleDelta = 1f;
                    break;
            }

            org.Media.FanSentiment = Math.Max(0, Math.Min(100, org.Media.FanSentiment + sentimentDelta));
            org.Reputation = Math.Min(1000, org.Reputation + repDelta);

            if (org.TeamIds.Count > 0)
            {
                List<Player> players = TeamRosterService.GetTeamPlayers(state, org.TeamIds[0]);
                for (int i = 0; i < players.Count; i++)
                {
                    players[i].Morale = Math.Min(99f, players[i].Morale + moraleDelta);
                }
            }

            SocialPost post = PublishPost(state, orgId, SocialPostType.Interview, quote, currentDate, rng);
            if (tone == InterviewTone.BoldTrashTalk && post != null)
            {
                post.Likes = (int)(post.Likes * 1.6f);
                post.FanDelta = (int)(post.FanDelta * 1.5f);
                org.FanBase += post.FanDelta / 2;
                post.SampleReactions = new List<string>
                {
                    SpicyReactions[rng.NextInt(SpicyReactions.Length)],
                    SpicyReactions[rng.NextInt(SpicyReactions.Length)]
                };
            }

            return post;
        }

        public static bool RunAdCampaign(
            WorldState state,
            string orgId,
            double budget,
            GameDate currentDate,
            IRandom rng,
            out string message)
        {
            Organization org = state?.Organizations.Find(o => o.Id == orgId);
            if (org == null || budget <= 0)
            {
                message = "Некорректный бюджет кампании.";
                return false;
            }

            if (org.Balance < budget)
            {
                message = $"Недостаточно средств (нужно ${budget:N0}).";
                return false;
            }

            if (org.Media == null) org.Media = new MediaProfile();
            org.Balance -= budget;
            org.Media.MonthlyMarketingSpendTracker += budget;

            StaffModifierSummary mods = StaffService.GetModifiers(state, orgId);
            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;
            int gainedFans = Math.Max(150, (int)((budget / Math.Max(0.12f, eraScale)) * 0.42 * mods.FanGrowthMultiplier));
            org.FanBase += gainedFans;
            org.Reputation = Math.Min(1000, org.Reputation + Math.Max(2, gainedFans / 1500));
            org.Media.SponsorAppeal = Math.Min(100, org.Media.SponsorAppeal + 5);

            if (org.TeamIds.Count > 0)
            {
                List<Player> players = TeamRosterService.GetTeamPlayers(state, org.TeamIds[0]);
                for (int i = 0; i < players.Count; i++)
                {
                    players[i].Popularity = Math.Min(1000, players[i].Popularity + 12);
                }
            }

            PublishPost(state, orgId, SocialPostType.AdCampaign, $"New #{org.Tag} merch & fan campaign live! Welcome {gainedFans:N0} new supporters!", currentDate, rng);
            message = $"Рекламная кампания запущена за ${budget:N0}: +{gainedFans:N0} фанатов!";
            return true;
        }

        private static string DefaultMessageForType(Organization org, SocialPostType type)
        {
            switch (type)
            {
                case SocialPostType.MatchResult:
                    return $"GGWP! Thanks to everyone cheering for {org.Name} [{org.Tag}] today.";
                case SocialPostType.TransferAnnouncement:
                    return $"Roster update incoming from {org.Name} — stay tuned! #{org.Tag}";
                case SocialPostType.SponsorActivation:
                    return $"Shoutout to our partners supporting {org.Name} on the road to trophies!";
                default:
                    return $"Training grind continues at the {org.Name} bootcamp. Drop your questions below!";
            }
        }
    }
}
