using System.Collections.Generic;
using CSManager.Domain.Common;

namespace CSManager.Domain.Organization
{
    public sealed class HistoricalOrgTemplate
    {
        public string TemplateId { get; set; }
        public string Name { get; set; }
        public string Tag { get; set; }
        public string InspiredBy { get; set; }
        public EsportsRegion Region { get; set; }
        public string CountryCode { get; set; }
        public int ActiveFromYear { get; set; }
        public TeamTier Tier { get; set; }
        public int BaseReputation { get; set; }
        public double BaseBalance2025 { get; set; }
        public BrandColors Colors { get; set; }
    }

    /// <summary>
    /// Curated recognizable fictional organizations with explicit InspiredBy prototype references
    /// and historical founding years so 2012..2025+ starting eras match the era landscape.
    /// </summary>
    public static class HistoricalOrgCatalog
    {
        public static IReadOnlyList<HistoricalOrgTemplate> GetAllTemplates()
        {
            return new[]
            {
                // 2012 Dawn Era Classics
                T("org_nordic_ninjas", "Nordic Ninjas", "NN", "Ninjas in Pyjamas (NiP)", EsportsRegion.Europe, "SE", 2012, TeamTier.Tier1, 860, 1_800_000, "#A88B4A", "#141414", "#FFFFFF"),
                T("org_natus_nova", "Natus Nova", "NNV", "Natus Vincere (NAVI)", EsportsRegion.CIS, "UA", 2010, TeamTier.Tier1, 900, 2_400_000, "#FACC15", "#111111", "#FFFFFF"),
                T("org_virtus_vanguard", "Virtus Vanguard", "VV", "Virtus.pro", EsportsRegion.CIS, "PL", 2012, TeamTier.Tier1, 820, 1_900_000, "#F97316", "#18181B", "#FFFFFF"),
                T("org_fury_logic", "FuryLogic", "FLG", "Fnatic", EsportsRegion.Europe, "GB", 2012, TeamTier.Tier1, 870, 2_000_000, "#FF5900", "#111827", "#FFFFFF"),
                T("org_titan_forge", "TitanForge", "TF", "VeryGames / Titan", EsportsRegion.Europe, "FR", 2012, TeamTier.Tier1, 800, 1_200_000, "#0EA5E9", "#0F172A", "#F8FAFC"),
                T("org_complex_gaming", "CompLex Gaming", "CPX", "Complexity Gaming", EsportsRegion.NorthAmerica, "US", 2012, TeamTier.Tier2, 730, 1_500_000, "#2563EB", "#0B1120", "#FFFFFF"),
                T("org_mousesport_eu", "Mouz Esports", "MEZ", "MOUZ (mousesports)", EsportsRegion.Europe, "DE", 2012, TeamTier.Tier1, 810, 1_850_000, "#DC2626", "#171717", "#FFFFFF"),
                T("org_dignity_uk", "Dignity Esport", "DGN", "Dignitas", EsportsRegion.Europe, "DK", 2012, TeamTier.Tier2, 710, 1_100_000, "#EAB308", "#18181B", "#FFFFFF"),
                T("org_hell_riders", "HellRiders", "HRD", "Astana Dragons / HellRaisers", EsportsRegion.CIS, "UA", 2013, TeamTier.Tier2, 680, 750_000, "#B91C1C", "#111111", "#FDE047"),
                T("org_epsilon_fr", "Epsilon Zenith", "EPZ", "LDLC / Epsilon", EsportsRegion.Europe, "FR", 2013, TeamTier.Tier2, 700, 850_000, "#38BDF8", "#0F172A", "#FFFFFF"),
                T("org_ibuypower_na", "CorePower NA", "CPW", "iBUYPOWER", EsportsRegion.NorthAmerica, "US", 2013, TeamTier.Tier2, 690, 900_000, "#EF4444", "#111827", "#FFFFFF"),
                T("org_vox_au", "Vox Southern", "VOX", "Vox Eminor / Renegades", EsportsRegion.Oceania, "AU", 2013, TeamTier.Tier2, 630, 600_000, "#10B981", "#064E3B", "#FFFFFF"),
                T("org_tyloo_cn", "DragonTide", "DRG", "TYLOO", EsportsRegion.Asia, "CN", 2012, TeamTier.Tier2, 650, 850_000, "#EF4444", "#1F2937", "#FDE047"),

                // 2014–2017 Expansion Era
                T("org_cloud_nine", "Skyline Nine", "SK9", "Cloud9", EsportsRegion.NorthAmerica, "US", 2014, TeamTier.Tier1, 830, 2_200_000, "#0284C7", "#0F172A", "#FFFFFF"),
                T("org_liquid_stream", "Team Torrent", "TRT", "Team Liquid", EsportsRegion.NorthAmerica, "US", 2015, TeamTier.Tier1, 860, 2_500_000, "#1D4ED8", "#0A192F", "#FFFFFF"),
                T("org_g2_samurai", "G2 Ronin", "G2R", "Gamers2 / G2 Esports", EsportsRegion.Europe, "DE", 2015, TeamTier.Tier1, 890, 2_700_000, "#E11D48", "#111111", "#FFFFFF"),
                T("org_luminosity_br", "Luminar BR", "LUM", "Luminosity / SK / MIBR", EsportsRegion.SouthAmerica, "BR", 2015, TeamTier.Tier1, 840, 1_900_000, "#22C55E", "#052E16", "#FACC15"),
                T("org_astral_union", "Astral Union", "AST", "Astralis", EsportsRegion.Europe, "DK", 2016, TeamTier.Tier1, 880, 2_100_000, "#DC2626", "#09090B", "#FFFFFF"),
                T("org_faze_clan", "Apex Strike", "APX", "FaZe Clan", EsportsRegion.Europe, "US", 2016, TeamTier.Tier1, 910, 2_800_000, "#E11D48", "#18181B", "#FFFFFF"),
                T("org_gambit_cis", "Gambit Core", "GMB", "Gambit Esports", EsportsRegion.CIS, "RU", 2016, TeamTier.Tier1, 780, 1_500_000, "#EF4444", "#111827", "#FFFFFF"),
                T("org_big_berlin", "BIG Berlin", "BIG", "Berlin International Gaming (BIG)", EsportsRegion.Europe, "DE", 2017, TeamTier.Tier2, 740, 1_300_000, "#E4E4E7", "#18181B", "#3B82F6"),

                // 2018–2025 Modern Era
                T("org_nova_vitality", "Team Pulse", "PLS", "Team Vitality", EsportsRegion.Europe, "FR", 2018, TeamTier.Tier1, 920, 3_000_000, "#FACC15", "#111827", "#FFFFFF"),
                T("org_ence_fi", "NorthStar FI", "NST", "ENCE", EsportsRegion.Europe, "FI", 2018, TeamTier.Tier2, 760, 1_400_000, "#FB923C", "#1E293B", "#FFFFFF"),
                T("org_furia_br", "PantherBR", "PBR", "FURIA", EsportsRegion.SouthAmerica, "BR", 2018, TeamTier.Tier1, 820, 1_900_000, "#F8FAFC", "#09090B", "#38BDF8"),
                T("org_heroic_dk", "Valiant DK", "VLD", "Heroic", EsportsRegion.Europe, "NO", 2018, TeamTier.Tier1, 810, 1_750_000, "#EF4444", "#0F172A", "#FFFFFF"),
                T("org_spirit_cis", "Team Phantom", "PHM", "Team Spirit", EsportsRegion.CIS, "RS", 2018, TeamTier.Tier1, 905, 2_600_000, "#E2E8F0", "#020617", "#38BDF8"),
                T("org_eternal_tr", "Anatolia Fire", "ANF", "Eternal Fire / Aurora", EsportsRegion.Europe, "TR", 2021, TeamTier.Tier1, 800, 1_600_000, "#F59E0B", "#111827", "#FFFFFF"),
                T("org_mongolz_mn", "Steppe Wolves", "STW", "The MongolZ", EsportsRegion.Asia, "MN", 2022, TeamTier.Tier1, 830, 1_350_000, "#D97706", "#1C1917", "#FFFFFF"),
                T("org_falcons_sa", "Sovereign Falcons", "SVF", "Team Falcons", EsportsRegion.Europe, "SA", 2022, TeamTier.Tier1, 850, 4_500_000, "#10B981", "#064E3B", "#FFFFFF")
            };
        }

        private static HistoricalOrgTemplate T(
            string id,
            string name,
            string tag,
            string inspiredBy,
            EsportsRegion region,
            string country,
            int activeFromYear,
            TeamTier tier,
            int rep,
            double balance2025,
            string primary,
            string secondary,
            string accent)
        {
            return new HistoricalOrgTemplate
            {
                TemplateId = id,
                Name = name,
                Tag = tag,
                InspiredBy = inspiredBy,
                Region = region,
                CountryCode = country,
                ActiveFromYear = activeFromYear,
                Tier = tier,
                BaseReputation = rep,
                BaseBalance2025 = balance2025,
                Colors = new BrandColors(primary, secondary, accent)
            };
        }
    }
}
