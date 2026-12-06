using System;
using NUnit.Framework;
using CSManager.Core.Time;

namespace CSManager.Tests.EditMode
{
    public sealed class GameDateTests
    {
        [Test]
        public void ParseAndToIsoString_RoundTrip()
        {
            GameDate date = GameDate.Parse("2012-08-21");
            Assert.AreEqual(2012, date.Year);
            Assert.AreEqual(8, date.Month);
            Assert.AreEqual(21, date.Day);
            Assert.AreEqual("2012-08-21", date.ToIsoString());
        }

        [Test]
        public void CalculateAge_HandlesBirthdayBeforeAndAfter()
        {
            var birthDate = new GameDate(2000, 5, 15);
            Assert.AreEqual(12, new GameDate(2012, 8, 21).CalculateAge(birthDate));
            Assert.AreEqual(11, new GameDate(2012, 5, 14).CalculateAge(birthDate));
            Assert.AreEqual(12, new GameDate(2012, 5, 15).CalculateAge(birthDate));
        }

        [Test]
        public void DaysUntil_HandlesLeapYear()
        {
            var start = new GameDate(2024, 2, 28);
            var end = new GameDate(2024, 3, 1);
            Assert.AreEqual(2, start.DaysUntil(end));
        }
    }
}
