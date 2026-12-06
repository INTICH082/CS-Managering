namespace CSManager.Domain.Players
{
    public enum PlayerRole
    {
        IGL = 0,
        AWPer = 1,
        EntryFragger = 2,
        Support = 3,
        Lurker = 4,
        Rifler = 5
    }

    public enum RosterStatus
    {
        Starter = 0,
        Substitute = 1,
        Bench = 2,
        Academy = 3,
        FreeAgent = 4,
        Retired = 5
    }
}
