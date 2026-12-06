using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Localization;
using CSManager.Domain.MatchEngine;

namespace CSManager.Tests.EditMode
{
    public sealed class LocalizationAndUiDataTests
    {
        [Test]
        public void Loc_SupportsRussianAndEnglishSwitchingAndPreservesCsTerms()
        {
            Loc.SetLanguage(GameLanguage.Ru);
            Assert.AreEqual("RU", Loc.LanguageCode);
            Assert.AreEqual("Обзор", Loc.Get("nav.dashboard"));
            Assert.IsTrue(Loc.Get("tt.kast").Contains("KAST"));
            Assert.IsTrue(Loc.Get("tt.adr").Contains("ADR"));
            Assert.AreNotEqual("menu.continue", Loc.Get("menu.continue"));
            Assert.AreNotEqual("set.title", Loc.Get("set.title"));
            Assert.AreNotEqual("matchday.title", Loc.Get("matchday.title"));
            Assert.AreNotEqual("tt.stat_aim", Loc.Get("tt.stat_aim"));

            Loc.SetLanguage(GameLanguage.En);
            Assert.AreEqual("EN", Loc.LanguageCode);
            Assert.AreEqual("Dashboard", Loc.Get("nav.dashboard"));
            Assert.AreNotEqual("menu.continue", Loc.Get("menu.continue"));
            Assert.AreNotEqual("set.title", Loc.Get("set.title"));
            Assert.AreNotEqual("matchday.title", Loc.Get("matchday.title"));
            Assert.AreNotEqual("tt.stat_aim", Loc.Get("tt.stat_aim"));

            // Restore default
            Loc.SetLanguage(GameLanguage.Ru);
        }

        [Test]
        public void MapGraphCatalog_AllElevenMapsHaveValidUniqueLayouts()
        {
            IReadOnlyCollection<string> ids = MapGraphCatalog.GetAllMapIds();
            Assert.AreEqual(11, ids.Count);

            var signatures = new HashSet<string>();
            foreach (string id in ids)
            {
                MapGraph map = MapGraphCatalog.GetMap(id);
                Assert.IsNotNull(map);
                Assert.AreEqual(8, map.Zones.Count);

                string sig = "";
                foreach (MapZoneNode z in map.Zones)
                {
                    Assert.GreaterOrEqual(z.X, 0f);
                    Assert.LessOrEqual(z.X, 1f);
                    Assert.GreaterOrEqual(z.Y, 0f);
                    Assert.LessOrEqual(z.Y, 1f);
                    sig += $"{z.X:F2},{z.Y:F2};";
                }
                Assert.IsTrue(signatures.Add(sig), $"Duplicate map geometry detected on {id}");
            }
        }
    }
}
