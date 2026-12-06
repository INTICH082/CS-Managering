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
    /// Curated database of 75 recognizable organizations across 2010..2026 eras,
    /// spanning all 6 competitive regions and Tier 1..3 levels.
    /// </summary>
    public static class HistoricalOrgCatalog
    {
        public static IReadOnlyList<HistoricalOrgTemplate> GetAllTemplates()
        {
            return new[]
            {
                // ==================== 2010–2013 DAWN ERA ====================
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
                T("org_vox_au", "Vox Southern", "VOX", "Vox Eminor", EsportsRegion.Oceania, "AU", 2013, TeamTier.Tier2, 630, 600_000, "#10B981", "#064E3B", "#FFFFFF"),
                T("org_tyloo_cn", "DragonTide", "DRG", "TYLOO", EsportsRegion.Asia, "CN", 2012, TeamTier.Tier2, 650, 850_000, "#EF4444", "#1F2937", "#FDE047"),
                T("org_cph_wolves", "Copenhagen Pack", "CPH", "Copenhagen Wolves", EsportsRegion.Europe, "DK", 2012, TeamTier.Tier2, 660, 650_000, "#38BDF8", "#111827", "#FFFFFF"),
                T("org_alternate_de", "Attax Berlin", "ATX", "ALTERNATE aTTaX", EsportsRegion.Europe, "DE", 2012, TeamTier.Tier3, 560, 420_000, "#3B82F6", "#0F172A", "#FFFFFF"),
                T("org_esc_pl", "Warsaw Five", "WSW", "ESC Gaming", EsportsRegion.Europe, "PL", 2012, TeamTier.Tier2, 640, 550_000, "#F59E0B", "#18181B", "#FFFFFF"),
                T("org_3dmax_fr", "Redline FR", "3DM", "3DMAX", EsportsRegion.Europe, "FR", 2013, TeamTier.Tier2, 670, 720_000, "#DC2626", "#18181B", "#FFFFFF"),
                T("org_flipside_cis", "FlipSide Tactics", "FST", "FlipSid3 Tactics", EsportsRegion.CIS, "UA", 2013, TeamTier.Tier2, 650, 680_000, "#22C55E", "#090D16", "#FFFFFF"),
                T("org_lgb_se", "Nordic Legion", "LGB", "LGB eSports", EsportsRegion.Europe, "SE", 2013, TeamTier.Tier2, 645, 580_000, "#EF4444", "#1F2937", "#FFFFFF"),
                T("org_clan_mystik", "Mystik Paris", "MYS", "Clan-Mystik", EsportsRegion.Europe, "FR", 2013, TeamTier.Tier3, 580, 400_000, "#8B5CF6", "#111827", "#FFFFFF"),
                T("org_kabum_br", "Samba Core", "SMB", "KaBuM! / Keyd Stars", EsportsRegion.SouthAmerica, "BR", 2013, TeamTier.Tier2, 610, 520_000, "#F97316", "#0F172A", "#FFFFFF"),
                T("org_cyberzen_cn", "Jade Dynasty", "JDY", "CyberZen / ViCi", EsportsRegion.Asia, "CN", 2013, TeamTier.Tier3, 550, 480_000, "#10B981", "#111827", "#FFFFFF"),

                // ==================== 2014–2017 EXPANSION ERA ====================
                T("org_cloud_nine", "Skyline Nine", "SK9", "Cloud9", EsportsRegion.NorthAmerica, "US", 2014, TeamTier.Tier1, 830, 2_200_000, "#0284C7", "#0F172A", "#FFFFFF"),
                T("org_liquid_stream", "Team Torrent", "TRT", "Team Liquid", EsportsRegion.NorthAmerica, "US", 2015, TeamTier.Tier1, 860, 2_500_000, "#1D4ED8", "#0A192F", "#FFFFFF"),
                T("org_g2_samurai", "G2 Ronin", "G2R", "Gamers2 / G2 Esports", EsportsRegion.Europe, "DE", 2015, TeamTier.Tier1, 890, 2_700_000, "#E11D48", "#111111", "#FFFFFF"),
                T("org_luminosity_br", "Luminar BR", "LUM", "Luminosity Gaming", EsportsRegion.SouthAmerica, "BR", 2015, TeamTier.Tier1, 840, 1_900_000, "#22C55E", "#052E16", "#FACC15"),
                T("org_astral_union", "Astral Union", "AST", "Astralis", EsportsRegion.Europe, "DK", 2016, TeamTier.Tier1, 880, 2_100_000, "#DC2626", "#09090B", "#FFFFFF"),
                T("org_faze_clan", "Apex Strike", "APX", "FaZe Clan", EsportsRegion.Europe, "US", 2016, TeamTier.Tier1, 910, 2_800_000, "#E11D48", "#18181B", "#FFFFFF"),
                T("org_gambit_cis", "Gambit Core", "GMB", "Gambit Esports", EsportsRegion.CIS, "RU", 2016, TeamTier.Tier1, 780, 1_500_000, "#EF4444", "#111827", "#FFFFFF"),
                T("org_big_berlin", "BIG Berlin", "BIG", "Berlin International Gaming (BIG)", EsportsRegion.Europe, "DE", 2017, TeamTier.Tier2, 740, 1_300_000, "#E4E4E7", "#18181B", "#3B82F6"),
                T("org_envy_fr", "Envy Paris", "ENV", "Team EnVyUs", EsportsRegion.Europe, "FR", 2015, TeamTier.Tier1, 800, 1_500_000, "#38BDF8", "#0A0E17", "#FFFFFF"),
                T("org_north_dk", "North Crown", "NTH", "North", EsportsRegion.Europe, "DK", 2017, TeamTier.Tier2, 730, 1_250_000, "#3B82F6", "#0F172A", "#FFFFFF"),
                T("org_optic_na", "Optic Horizon", "OPH", "OpTic Gaming", EsportsRegion.NorthAmerica, "US", 2016, TeamTier.Tier2, 740, 1_400_000, "#22C55E", "#111827", "#FFFFFF"),
                T("org_sk_br", "Crown Brazil", "CRB", "SK Gaming", EsportsRegion.SouthAmerica, "BR", 2016, TeamTier.Tier1, 845, 1_950_000, "#38BDF8", "#0F172A", "#FFFFFF"),
                T("org_immortals_br", "Immortals SA", "IMS", "Immortals", EsportsRegion.SouthAmerica, "BR", 2016, TeamTier.Tier2, 725, 1_100_000, "#14B8A6", "#0F172A", "#FFFFFF"),
                T("org_clg_na", "Counter Logic NA", "CLG", "CLG", EsportsRegion.NorthAmerica, "US", 2015, TeamTier.Tier2, 680, 950_000, "#38BDF8", "#090D16", "#FFFFFF"),
                T("org_tsm_na", "SoloMid NA", "SMN", "TSM", EsportsRegion.NorthAmerica, "US", 2015, TeamTier.Tier2, 710, 1_350_000, "#E2E8F0", "#09090B", "#FFFFFF"),
                T("org_godsent_se", "Godsent Five", "GDS", "GODSENT", EsportsRegion.Europe, "SE", 2016, TeamTier.Tier2, 670, 820_000, "#FACC15", "#18181B", "#FFFFFF"),
                T("org_space_soldiers", "Ottoman Force", "OTF", "Space Soldiers", EsportsRegion.Europe, "TR", 2015, TeamTier.Tier2, 685, 780_000, "#38BDF8", "#111827", "#FFFFFF"),
                T("org_vega_cis", "Vega Sharks", "VGS", "Vega Squadron", EsportsRegion.CIS, "RU", 2016, TeamTier.Tier2, 665, 650_000, "#0EA5E9", "#0B1120", "#FFFFFF"),
                T("org_renegades_au", "Outback Renegades", "RNG", "Renegades", EsportsRegion.Oceania, "AU", 2015, TeamTier.Tier2, 715, 920_000, "#EF4444", "#111827", "#FFFFFF"),
                T("org_nrg_na", "Surge NRG", "SRG", "NRG Esports", EsportsRegion.NorthAmerica, "US", 2016, TeamTier.Tier2, 745, 1_450_000, "#F43F5E", "#09090B", "#FFFFFF"),
                T("org_sprout_de", "Sprout Esport", "SPR", "Sprout", EsportsRegion.Europe, "DE", 2017, TeamTier.Tier3, 610, 620_000, "#22C55E", "#0F172A", "#FFFFFF"),
                T("org_forze_cis", "Forze Moscow", "FRZ", "forZe", EsportsRegion.CIS, "RU", 2017, TeamTier.Tier2, 680, 850_000, "#F59E0B", "#18181B", "#FFFFFF"),
                T("org_nemiga_cis", "Nemiga Minsk", "NMG", "Nemiga Gaming", EsportsRegion.CIS, "BY", 2017, TeamTier.Tier3, 620, 580_000, "#E11D48", "#111827", "#FFFFFF"),
                T("org_mvp_kr", "Seoul PK", "SPK", "MVP PK", EsportsRegion.Asia, "KR", 2016, TeamTier.Tier3, 590, 540_000, "#3B82F6", "#111827", "#FFFFFF"),

                // ==================== 2018–2026 MODERN ERA ====================
                T("org_nova_vitality", "Team Pulse", "PLS", "Team Vitality", EsportsRegion.Europe, "FR", 2018, TeamTier.Tier1, 920, 3_000_000, "#FACC15", "#111827", "#FFFFFF"),
                T("org_ence_fi", "NorthStar FI", "NST", "ENCE", EsportsRegion.Europe, "FI", 2018, TeamTier.Tier2, 760, 1_400_000, "#FB923C", "#1E293B", "#FFFFFF"),
                T("org_furia_br", "PantherBR", "PBR", "FURIA", EsportsRegion.SouthAmerica, "BR", 2018, TeamTier.Tier1, 820, 1_900_000, "#F8FAFC", "#09090B", "#38BDF8"),
                T("org_heroic_dk", "Valiant DK", "VLD", "Heroic", EsportsRegion.Europe, "NO", 2018, TeamTier.Tier1, 810, 1_750_000, "#EF4444", "#0F172A", "#FFFFFF"),
                T("org_spirit_cis", "Team Phantom", "PHM", "Team Spirit", EsportsRegion.CIS, "RS", 2018, TeamTier.Tier1, 905, 2_600_000, "#E2E8F0", "#020617", "#38BDF8"),
                T("org_eternal_tr", "Anatolia Fire", "ANF", "Eternal Fire / Aurora", EsportsRegion.Europe, "TR", 2021, TeamTier.Tier1, 800, 1_600_000, "#F59E0B", "#111827", "#FFFFFF"),
                T("org_mongolz_mn", "Steppe Wolves", "STW", "The MongolZ", EsportsRegion.Asia, "MN", 2022, TeamTier.Tier1, 830, 1_350_000, "#D97706", "#1C1917", "#FFFFFF"),
                T("org_falcons_sa", "Sovereign Falcons", "SVF", "Team Falcons", EsportsRegion.Europe, "SA", 2022, TeamTier.Tier1, 850, 4_500_000, "#10B981", "#064E3B", "#FFFFFF"),
                T("org_eg_na", "Dark Genius NA", "DGN", "Evil Geniuses", EsportsRegion.NorthAmerica, "US", 2019, TeamTier.Tier2, 745, 1_800_000, "#38BDF8", "#090D16", "#FFFFFF"),
                T("org_og_eu", "Original Five EU", "OG5", "OG Esports", EsportsRegion.Europe, "DK", 2019, TeamTier.Tier2, 735, 1_550_000, "#0EA5E9", "#0F172A", "#FFFFFF"),
                T("org_pain_br", "Pain Brasil", "PNB", "paiN Gaming", EsportsRegion.SouthAmerica, "BR", 2018, TeamTier.Tier2, 755, 1_250_000, "#EF4444", "#111827", "#FFFFFF"),
                T("org_mibr_br", "Made in Rio", "MIR", "MIBR", EsportsRegion.SouthAmerica, "BR", 2018, TeamTier.Tier2, 765, 1_500_000, "#22C55E", "#0B1120", "#FACC15"),
                T("org_imperial_br", "Imperial Rio", "IMP", "Imperial Esports", EsportsRegion.SouthAmerica, "BR", 2022, TeamTier.Tier2, 730, 1_100_000, "#10B981", "#090D16", "#FFFFFF"),
                T("org_legacy_br", "Legacy SA", "LGC", "Legacy", EsportsRegion.SouthAmerica, "BR", 2023, TeamTier.Tier2, 700, 900_000, "#F59E0B", "#111827", "#FFFFFF"),
                T("org_9z_sa", "Violet Nine", "9ZV", "9z Team", EsportsRegion.SouthAmerica, "AR", 2020, TeamTier.Tier2, 710, 950_000, "#8B5CF6", "#111827", "#FFFFFF"),
                T("org_gamer_legion", "Legion Europe", "LGE", "GamerLegion", EsportsRegion.Europe, "DE", 2019, TeamTier.Tier2, 755, 1_200_000, "#38BDF8", "#0F172A", "#FFFFFF"),
                T("org_monte_ua", "Monte Kyiv", "MNT", "Monte", EsportsRegion.CIS, "UA", 2022, TeamTier.Tier2, 715, 950_000, "#FACC15", "#0B1120", "#FFFFFF"),
                T("org_b8_ua", "B8 Esports", "B8E", "B8", EsportsRegion.CIS, "UA", 2021, TeamTier.Tier2, 705, 850_000, "#EAB308", "#18181B", "#FFFFFF"),
                T("org_betboom_cis", "Boom Squad", "BBS", "BetBoom Team", EsportsRegion.CIS, "RU", 2023, TeamTier.Tier2, 745, 1_650_000, "#EF4444", "#09090B", "#FFFFFF"),
                T("org_parivision_cis", "Pari Vision", "PRV", "PARIVISION", EsportsRegion.CIS, "RU", 2023, TeamTier.Tier2, 735, 1_400_000, "#22C55E", "#0F172A", "#FFFFFF"),
                T("org_9pandas_cis", "Nine Pandas", "9PD", "9 Pandas", EsportsRegion.CIS, "RU", 2023, TeamTier.Tier3, 660, 880_000, "#F8FAFC", "#18181B", "#EF4444"),
                T("org_aurora_cis", "Aurora Dawn", "AUR", "Aurora Gaming", EsportsRegion.CIS, "RS", 2022, TeamTier.Tier2, 750, 1_500_000, "#38BDF8", "#0A0E17", "#FFFFFF"),
                T("org_saw_pt", "Iberia Warriors", "IBW", "SAW", EsportsRegion.Europe, "PT", 2020, TeamTier.Tier2, 720, 920_000, "#EF4444", "#18181B", "#FFFFFF"),
                T("org_ecstatic_dk", "Ecstatic DK", "ECS", "ECSTATIC", EsportsRegion.Europe, "DK", 2021, TeamTier.Tier3, 665, 650_000, "#F97316", "#111827", "#FFFFFF"),
                T("org_m80_na", "M80 North", "M80", "M80", EsportsRegion.NorthAmerica, "US", 2023, TeamTier.Tier2, 720, 1_050_000, "#22C55E", "#090D16", "#FFFFFF"),
                T("org_wildcard_na", "Wildcard US", "WLD", "Wildcard", EsportsRegion.NorthAmerica, "US", 2023, TeamTier.Tier2, 705, 980_000, "#F59E0B", "#111827", "#FFFFFF"),
                T("org_flyquest_au", "Southern Quest", "SQS", "FlyQuest", EsportsRegion.Oceania, "AU", 2024, TeamTier.Tier2, 730, 1_200_000, "#10B981", "#052E16", "#FFFFFF"),
                T("org_lynn_cn", "Lynn Vision", "LVG", "Lynn Vision", EsportsRegion.Asia, "CN", 2019, TeamTier.Tier2, 680, 750_000, "#3B82F6", "#0F172A", "#FFFFFF"),
                T("org_rare_atom", "Rare Atom", "RAT", "Rare Atom", EsportsRegion.Asia, "CN", 2022, TeamTier.Tier3, 655, 700_000, "#8B5CF6", "#0F172A", "#FFFFFF"),
                T("org_passion_ua", "Passion UA", "PSN", "Passion UA", EsportsRegion.CIS, "UA", 2023, TeamTier.Tier3, 670, 720_000, "#FACC15", "#090D16", "#FFFFFF")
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
