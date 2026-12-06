using System;
using System.Globalization;

namespace CSManager.Core.Time
{
    /// <summary>
    /// Immutable calendar date (YYYY-MM-DD) compatible with .NET Standard 2.1 / Unity 6.
    /// Serves as the single time unit of the simulation world.
    /// </summary>
    public readonly struct GameDate : IComparable<GameDate>, IEquatable<GameDate>
    {
        private readonly DateTime _utcDate;

        public int Year => _utcDate.Year;
        public int Month => _utcDate.Month;
        public int Day => _utcDate.Day;
        public DayOfWeek DayOfWeek => _utcDate.DayOfWeek;
        public int DayOfYear => _utcDate.DayOfYear;

        public GameDate(int year, int month, int day)
        {
            _utcDate = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);
        }

        private GameDate(DateTime utcDate)
        {
            _utcDate = new DateTime(utcDate.Year, utcDate.Month, utcDate.Day, 0, 0, 0, DateTimeKind.Utc);
        }

        public static GameDate Parse(string isoDate)
        {
            if (string.IsNullOrWhiteSpace(isoDate))
            {
                throw new ArgumentException("Date string cannot be empty.", nameof(isoDate));
            }

            DateTime parsed = DateTime.ParseExact(
                isoDate.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
            return new GameDate(parsed);
        }

        public static bool TryParse(string isoDate, out GameDate result)
        {
            if (DateTime.TryParseExact(
                    isoDate?.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsed))
            {
                result = new GameDate(parsed);
                return true;
            }

            result = default;
            return false;
        }

        public GameDate AddDays(int days) => new GameDate(_utcDate.AddDays(days));
        public GameDate AddMonths(int months) => new GameDate(_utcDate.AddMonths(months));
        public GameDate AddYears(int years) => new GameDate(_utcDate.AddYears(years));

        public int DaysUntil(GameDate other)
        {
            return (int)(other._utcDate - _utcDate).TotalDays;
        }

        /// <summary>
        /// Calculates completed full years of age on this date given a birth date.
        /// </summary>
        public int CalculateAge(GameDate birthDate)
        {
            int age = Year - birthDate.Year;
            if (Month < birthDate.Month || (Month == birthDate.Month && Day < birthDate.Day))
            {
                age--;
            }

            return age;
        }

        public string ToIsoString() => _utcDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        public override string ToString() => ToIsoString();

        public int CompareTo(GameDate other) => _utcDate.CompareTo(other._utcDate);
        public bool Equals(GameDate other) => _utcDate.Equals(other._utcDate);
        public override bool Equals(object obj) => obj is GameDate other && Equals(other);
        public override int GetHashCode() => _utcDate.GetHashCode();

        public static bool operator ==(GameDate left, GameDate right) => left.Equals(right);
        public static bool operator !=(GameDate left, GameDate right) => !left.Equals(right);
        public static bool operator <(GameDate left, GameDate right) => left.CompareTo(right) < 0;
        public static bool operator >(GameDate left, GameDate right) => left.CompareTo(right) > 0;
        public static bool operator <=(GameDate left, GameDate right) => left.CompareTo(right) <= 0;
        public static bool operator >=(GameDate left, GameDate right) => left.CompareTo(right) >= 0;
    }
}
