namespace CSManager.Domain.MatchEngine
{
    public enum MatchSide
    {
        CT = 0,
        T = 1
    }

    public enum SeriesFormat
    {
        Bo1 = 1,
        Bo3 = 3,
        Bo5 = 5
    }

    public enum RoundBuyType
    {
        Pistol = 0,
        Eco = 1,
        ForceBuy = 2,
        HalfBuy = 3,
        FullBuy = 4
    }

    public enum WeaponTier
    {
        Pistol = 0,
        LightSmg = 1,
        ForceRifle = 2,
        MainRifle = 3,
        SniperAwp = 4
    }

    public enum RoundEndReason
    {
        EliminationT = 0,
        EliminationCT = 1,
        BombExploded = 2,
        BombDefused = 3,
        TimeExpired = 4
    }

    public enum MatchEventType
    {
        RoundStart = 0,
        BuySummary = 1,
        TacticalCall = 2,
        UtilityThrown = 3,
        ZoneMove = 4,
        Kill = 5,
        BombPlanted = 6,
        BombDefused = 7,
        BombExploded = 8,
        RoundEnd = 9
    }

    public enum TacticalCallT
    {
        DefaultSpread = 0,
        FastExecuteA = 1,
        FastExecuteB = 2,
        MidSplitA = 3,
        MidSplitB = 4,
        FakeAThenB = 5
    }

    public enum TacticalCallCT
    {
        Standard212 = 0,
        AggressiveMid = 1,
        StackASite = 2,
        StackBSite = 3,
        PassiveDefault = 4
    }
}
