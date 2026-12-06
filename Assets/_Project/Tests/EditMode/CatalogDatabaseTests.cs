using System;
using System.Collections.Generic;
using NUnit.Framework;
using CSManager.Core.Time;
using CSManager.Domain.Competitions;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.World;
using CSManager.Simulation;

namespace CSManager.Tests.EditMode
{
    public sealed class CatalogDatabaseTests
    {
        [Test]
        public void HistoricalOrgCatalog_HasUniqueIdsAndBroadCoverage()
        {
            IReadOnlyList<HistoricalOrgTemplate> orgs = HistoricalOrgCatalog.GetAllTemplates();
            Assert.GreaterOrEqual(orgs.Count, 70);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HistoricalOrgTemplate o in orgs)
            {
                Assert.IsTrue(ids.Add(o.TemplateId), $"Duplicate org id: {o.TemplateId}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(o.Name));
                Assert.IsFalse(string.IsNullOrWhiteSpace(o.Tag));
            }
        }

        [Test]
        public void HistoricalPlayerCatalog_HasUniqueIdsValidDatesAndAllRoles()
        {
            IReadOnlyList<HistoricalOrgTemplate> orgs = HistoricalOrgCatalog.GetAllTemplates();
            var orgIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (HistoricalOrgTemplate o in orgs) orgIds.Add(o.TemplateId);

            IReadOnlyList<HistoricalPlayerTemplate> players = HistoricalPlayerCatalog.GetAllTemplates();
            Assert.GreaterOrEqual(players.Count, 500, "Player database must contain 500+ historical pros.");
            Assert.LessOrEqual(players.Count, 700, "Player database should stay within 500-700 curated pros.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rolesSeen = new HashSet<PlayerRole>();
            foreach (HistoricalPlayerTemplate p in players)
            {
                Assert.IsTrue(ids.Add(p.TemplateId), $"Duplicate player id: {p.TemplateId}");
                Assert.IsTrue(GameDate.TryParse(p.BirthDateIso, out _), $"Invalid birth date for {p.TemplateId}");
                if (!string.IsNullOrEmpty(p.PreferredOrgTemplateId))
                {
                    Assert.IsTrue(orgIds.Contains(p.PreferredOrgTemplateId), $"Unknown org '{p.PreferredOrgTemplateId}' on {p.TemplateId}");
                }
                rolesSeen.Add(p.PrimaryRole);
            }

            Assert.AreEqual(6, rolesSeen.Count, "All 6 player roles must be represented in catalog.");
        }

        [Test]
        public void HistoricalStaffCatalog_CoversAllEightRoles()
        {
            IReadOnlyList<HistoricalStaffTemplate> staff = HistoricalStaffCatalog.GetAllTemplates();
            Assert.GreaterOrEqual(staff.Count, 50);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rolesSeen = new HashSet<StaffRole>();
            foreach (HistoricalStaffTemplate s in staff)
            {
                Assert.IsTrue(ids.Add(s.Id), $"Duplicate staff id: {s.Id}");
                rolesSeen.Add(s.Role);
            }

            Assert.AreEqual(8, rolesSeen.Count, "All 8 staff roles must be represented in catalog.");
        }

        [Test]
        public void TournamentCatalogAndSchedule_CoversAllTiersAndFormats()
        {
            IReadOnlyList<TournamentBlueprint> blueprints = TournamentCatalog.GetAllBlueprints();
            var tiers = new HashSet<TournamentTier>();
            var formats = new HashSet<TournamentFormat>();
            foreach (TournamentBlueprint bp in blueprints)
            {
                tiers.Add(bp.Tier);
                formats.Add(bp.Format);
            }

            Assert.AreEqual(7, tiers.Count, "All 7 tournament tiers must be represented.");
            Assert.AreEqual(5, formats.Count, "All 5 tournament formats must be represented.");

            CampaignSession s2025 = CampaignSession.CreateNew(new CampaignCreateConfig
            {
                CampaignName = "Catalog 2025",
                Seed = 202599UL,
                StartMode = CareerStartMode.ExistingOrganization,
                StartDateIso = "2025-01-01",
                SelectedExistingOrgTemplateId = "org_spirit_cis"
            });

            Assert.GreaterOrEqual(s2025.State.ActiveTournaments.Count, 6);
            Assert.GreaterOrEqual(s2025.State.StaffMembers.Count, 210);
        }
    }
}
