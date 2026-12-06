using System.Collections.Generic;

namespace CSManager.Domain.Media
{
    public enum SocialPostType
    {
        MatchResult = 0,
        TransferAnnouncement = 1,
        CommunityInteraction = 2,
        Interview = 3,
        AdCampaign = 4,
        SponsorActivation = 5
    }

    public enum InterviewTone
    {
        Humble = 0,
        Confident = 1,
        BoldTrashTalk = 2
    }

    public sealed class SocialPost
    {
        public string Id { get; set; }
        public string DateIso { get; set; }
        public string AuthorOrgId { get; set; }
        public string AuthorName { get; set; }
        public string AuthorTag { get; set; }
        public SocialPostType PostType { get; set; }
        public string Content { get; set; }
        public int Likes { get; set; }
        public int Reposts { get; set; }
        public int CommentsCount { get; set; }
        public int FanDelta { get; set; }
        public List<string> SampleReactions { get; set; } = new List<string>();
    }

    public sealed class MediaProfile
    {
        public int FanSentiment { get; set; } = 65;   // 0..100
        public int SponsorAppeal { get; set; } = 50;  // 0..100
        public int PostsThisMonth { get; set; }
        public double MonthlyMerchTracker { get; set; }
        public double MonthlyPrizeTracker { get; set; }
        public double MonthlyTransferIncomeTracker { get; set; }
        public double MonthlyMarketingSpendTracker { get; set; }
    }
}
