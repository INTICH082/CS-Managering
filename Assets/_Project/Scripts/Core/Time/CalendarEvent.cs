using System;

namespace CSManager.Core.Time
{
    public enum CalendarEventCategory
    {
        General = 0,
        Training = 1,
        Match = 2,
        TournamentStart = 3,
        TournamentInvite = 4,
        TransferOffer = 5,
        ContractExpiring = 6,
        FinanceWarning = 7,
        EraMilestone = 8
    }

    /// <summary>
    /// Scheduled event on a specific calendar date.
    /// Can optionally interrupt fast-forward simulation when relevant to the player.
    /// </summary>
    public sealed class CalendarEvent
    {
        public string Id { get; }
        public GameDate Date { get; }
        public CalendarEventCategory Category { get; }
        public string Title { get; }
        public string ReferenceId { get; }
        public bool InterruptsFastForward { get; }

        public CalendarEvent(
            string id,
            GameDate date,
            CalendarEventCategory category,
            string title,
            bool interruptsFastForward = false,
            string referenceId = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Event id cannot be empty.", nameof(id));
            }

            Id = id;
            Date = date;
            Category = category;
            Title = title ?? string.Empty;
            InterruptsFastForward = interruptsFastForward;
            ReferenceId = referenceId ?? string.Empty;
        }
    }
}
