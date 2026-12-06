using System;

namespace CSManager.Core.Ids
{
    /// <summary>
    /// Strongly typed identifier helper interface for domain entities.
    /// </summary>
    public interface IEntityId
    {
        string Value { get; }
        bool IsEmpty { get; }
    }

    public readonly struct OrgId : IEntityId, IEquatable<OrgId>, IComparable<OrgId>
    {
        public static readonly OrgId Empty = new OrgId(string.Empty);
        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public OrgId(string value)
        {
            Value = value ?? string.Empty;
        }

        public static OrgId New() => new OrgId("org_" + Guid.NewGuid().ToString("N"));
        public bool Equals(OrgId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public int CompareTo(OrgId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is OrgId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(OrgId left, OrgId right) => left.Equals(right);
        public static bool operator !=(OrgId left, OrgId right) => !left.Equals(right);
    }

    public readonly struct TeamId : IEntityId, IEquatable<TeamId>, IComparable<TeamId>
    {
        public static readonly TeamId Empty = new TeamId(string.Empty);
        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public TeamId(string value)
        {
            Value = value ?? string.Empty;
        }

        public static TeamId New() => new TeamId("team_" + Guid.NewGuid().ToString("N"));
        public bool Equals(TeamId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public int CompareTo(TeamId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is TeamId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(TeamId left, TeamId right) => left.Equals(right);
        public static bool operator !=(TeamId left, TeamId right) => !left.Equals(right);
    }

    public readonly struct PlayerId : IEntityId, IEquatable<PlayerId>, IComparable<PlayerId>
    {
        public static readonly PlayerId Empty = new PlayerId(string.Empty);
        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public PlayerId(string value)
        {
            Value = value ?? string.Empty;
        }

        public static PlayerId New() => new PlayerId("ply_" + Guid.NewGuid().ToString("N"));
        public bool Equals(PlayerId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public int CompareTo(PlayerId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(PlayerId left, PlayerId right) => left.Equals(right);
        public static bool operator !=(PlayerId left, PlayerId right) => !left.Equals(right);
    }

    public readonly struct StaffId : IEntityId, IEquatable<StaffId>, IComparable<StaffId>
    {
        public static readonly StaffId Empty = new StaffId(string.Empty);
        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public StaffId(string value)
        {
            Value = value ?? string.Empty;
        }

        public static StaffId New() => new StaffId("stf_" + Guid.NewGuid().ToString("N"));
        public bool Equals(StaffId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public int CompareTo(StaffId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is StaffId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(StaffId left, StaffId right) => left.Equals(right);
        public static bool operator !=(StaffId left, StaffId right) => !left.Equals(right);
    }

    public readonly struct TournamentId : IEntityId, IEquatable<TournamentId>, IComparable<TournamentId>
    {
        public static readonly TournamentId Empty = new TournamentId(string.Empty);
        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public TournamentId(string value)
        {
            Value = value ?? string.Empty;
        }

        public static TournamentId New() => new TournamentId("trn_" + Guid.NewGuid().ToString("N"));
        public bool Equals(TournamentId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public int CompareTo(TournamentId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is TournamentId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(TournamentId left, TournamentId right) => left.Equals(right);
        public static bool operator !=(TournamentId left, TournamentId right) => !left.Equals(right);
    }

    public readonly struct MatchId : IEntityId, IEquatable<MatchId>, IComparable<MatchId>
    {
        public static readonly MatchId Empty = new MatchId(string.Empty);
        public string Value { get; }
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public MatchId(string value)
        {
            Value = value ?? string.Empty;
        }

        public static MatchId New() => new MatchId("mch_" + Guid.NewGuid().ToString("N"));
        public bool Equals(MatchId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public int CompareTo(MatchId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is MatchId other && Equals(other);
        public override int GetHashCode() => Value != null ? StringComparer.Ordinal.GetHashCode(Value) : 0;
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(MatchId left, MatchId right) => left.Equals(right);
        public static bool operator !=(MatchId left, MatchId right) => !left.Equals(right);
    }
}
