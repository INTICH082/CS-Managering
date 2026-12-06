using System.Collections.Generic;
using CSManager.Domain.Common;

namespace CSManager.Domain.Players
{
    public sealed class HistoricalPlayerTemplate
    {
        public string TemplateId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Nickname { get; set; }
        public string InspiredBy { get; set; }
        public string BirthDateIso { get; set; }
        public string Nationality { get; set; }
        public EsportsRegion Region { get; set; }
        public int DebutYear { get; set; }
        public string PreferredOrgTemplateId { get; set; }
        public PlayerRole PrimaryRole { get; set; }
        public PlayerRole SecondaryRole { get; set; }
        public float PeakRating { get; set; }
        public float Potential { get; set; }
        public float LongevityFactor { get; set; }
    }

    /// <summary>
    /// Curated database of recognizable historical CS:GO/CS2 pros and wonderkids.
    /// Players with DebutYear <= CampaignStartYear spawn immediately; later talents emerge on schedule.
    /// </summary>
    public static class HistoricalPlayerCatalog
    {
        public static IReadOnlyList<HistoricalPlayerTemplate> GetAllTemplates()
        {
            return new[]
            {
                // 2012 Dawn Legends
                P("ply_f0xter", "Patrik", "Lindstrom", "f0xter", "f0rest", "1988-06-10", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.Rifler, PlayerRole.AWPer, 89f, 90f, 1.25f),
                P("ply_getr1ght", "Christopher", "Alesund", "GetR1ght", "GeT_RiGhT", "1990-05-29", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.Lurker, PlayerRole.Rifler, 91f, 92f, 1.05f),
                P("ply_x1ztr", "Richard", "Landqvist", "x1ztr", "Xizt", "1991-02-22", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.IGL, PlayerRole.Support, 82f, 83f, 1.10f),
                P("ply_fr1berg", "Adam", "Friberg", "fr1berg", "friberg", "1991-10-19", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 85f, 0.95f),
                P("ply_fiff", "Robin", "Johansson", "f1ff", "Fifflaren", "1987-11-30", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.Support, PlayerRole.AWPer, 77f, 78f, 0.85f),

                P("ply_zeusx", "Danylo", "Tesenko", "ZeusX", "Zeus", "1987-10-08", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.IGL, PlayerRole.Support, 84f, 85f, 1.20f),
                P("ply_edwardo", "Ioann", "Sukhariev", "Edw4rd", "Edward", "1987-12-28", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 85f, 1.15f),
                P("ply_markel", "Yegor", "Markelov", "markel0ff", "markeloff", "1988-02-12", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 86f, 0.90f),
                P("ply_starix", "Sergey", "Ischuk", "st4rix", "starix", "1987-12-14", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.Support, PlayerRole.Rifler, 81f, 82f, 0.95f),

                P("ply_n3ox", "Filip", "Kubski", "N3oX", "NEO", "1987-06-15", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.IGL, PlayerRole.Lurker, 86f, 87f, 1.20f),
                P("ply_tazx", "Wiktor", "Wojtas", "TaZx", "TaZ", "1986-06-06", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.Support, PlayerRole.IGL, 84f, 85f, 1.25f),
                P("ply_pashab", "Jaroslaw", "Jarzabkowski", "pashaB", "pashaBiceps", "1988-04-11", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.AWPer, PlayerRole.Rifler, 87f, 88f, 1.05f),
                P("ply_snax", "Janusz", "Pogorzelski", "Sn4x", "Snax", "1993-07-05", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.Lurker, PlayerRole.AWPer, 89f, 90f, 1.18f),

                P("ply_kennyz", "Kenny", "Schrub", "kennyZ", "kennyS", "1995-05-19", "FR", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.AWPer, PlayerRole.Rifler, 93f, 94f, 0.92f),
                P("ply_shoxie", "Richard", "Papillon", "sh0xie", "shox", "1992-05-27", "FR", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.Lurker, PlayerRole.IGL, 90f, 91f, 1.08f),
                P("ply_olofk", "Olof", "Kajbjer", "olofK", "olofmeister", "1992-01-31", "SE", EsportsRegion.Europe, 2012, "org_fury_logic", PlayerRole.Rifler, PlayerRole.AWPer, 92f, 93f, 1.05f),
                P("ply_flusha", "Robin", "Ronnquist", "fl0sha", "flusha", "1993-08-12", "SE", EsportsRegion.Europe, 2012, "org_fury_logic", PlayerRole.Lurker, PlayerRole.IGL, 89f, 90f, 1.05f),
                P("ply_karr1gan", "Finn", "Andersen", "karr1gan", "karrigan", "1990-04-14", "DK", EsportsRegion.Europe, 2012, "org_dignity_uk", PlayerRole.IGL, PlayerRole.EntryFragger, 88f, 89f, 1.35f),
                P("ply_dev1se", "Nicolai", "Reedtz", "dev1se", "device", "1995-09-08", "DK", EsportsRegion.Europe, 2013, "org_dignity_uk", PlayerRole.AWPer, PlayerRole.Rifler, 94f, 95f, 1.25f),

                // 2014–2016 Rising Stars & Era Icons
                P("ply_s1mplx", "Oleksandr", "Kostyliev", "s1mplX", "s1mple", "1997-10-02", "UA", EsportsRegion.CIS, 2014, "org_hell_riders", PlayerRole.AWPer, PlayerRole.Rifler, 98f, 99f, 1.12f),
                P("ply_n1ko", "Nikola", "Kovac", "N1Ko", "NiKo", "1997-02-16", "BA", EsportsRegion.Europe, 2014, "org_mousesport_eu", PlayerRole.Rifler, PlayerRole.EntryFragger, 96f, 97f, 1.25f),
                P("ply_fa11en", "Gabriel", "Toledo", "Fa11en", "FalleN", "1991-05-30", "BR", EsportsRegion.SouthAmerica, 2014, "org_luminosity_br", PlayerRole.IGL, PlayerRole.AWPer, 90f, 91f, 1.32f),
                P("ply_c0ld", "Marcelo", "David", "c0ldz", "coldzera", "1994-10-31", "BR", EsportsRegion.SouthAmerica, 2015, "org_luminosity_br", PlayerRole.Rifler, PlayerRole.Lurker, 94f, 95f, 0.95f),
                P("ply_gla1ve", "Lukas", "Rossander", "gla1v3", "gla1ve", "1995-06-07", "DK", EsportsRegion.Europe, 2014, "org_astral_union", PlayerRole.IGL, PlayerRole.Support, 90f, 91f, 1.18f),
                P("ply_stew2k", "Jake", "Yip", "Stew2X", "Stewie2K", "1998-01-07", "US", EsportsRegion.NorthAmerica, 2015, "org_cloud_nine", PlayerRole.EntryFragger, PlayerRole.IGL, 87f, 88f, 0.98f),
                P("ply_el1ge", "Jonathan", "Jablonowski", "El1GE", "EliGE", "1997-07-16", "US", EsportsRegion.NorthAmerica, 2015, "org_liquid_stream", PlayerRole.EntryFragger, PlayerRole.Rifler, 90f, 91f, 1.22f),

                // 2017–2020 Superstar Generation
                P("ply_zyw0x", "Mathieu", "Herbaut", "Zyw0x", "ZywOo", "2000-11-09", "FR", EsportsRegion.Europe, 2017, "org_nova_vitality", PlayerRole.AWPer, PlayerRole.Rifler, 98f, 99f, 1.20f),
                P("ply_r0pz", "Robin", "Kool", "r0pz", "ropz", "1999-12-22", "EE", EsportsRegion.Europe, 2017, "org_mousesport_eu", PlayerRole.Lurker, PlayerRole.Rifler, 94f, 95f, 1.20f),
                P("ply_electr0", "Denis", "Sharipov", "electr0", "electronic", "1998-09-02", "RU", EsportsRegion.CIS, 2017, "org_natus_nova", PlayerRole.Rifler, PlayerRole.IGL, 92f, 93f, 1.10f),
                P("ply_tw1st", "Russel", "Van Dulken", "Tw1st", "Twistzz", "1999-11-14", "CA", EsportsRegion.NorthAmerica, 2017, "org_liquid_stream", PlayerRole.Rifler, PlayerRole.Support, 92f, 93f, 1.18f),
                P("ply_sh1ro", "Dmitry", "Sokolov", "sh1r0", "sh1ro", "2001-07-15", "RU", EsportsRegion.CIS, 2019, "org_gambit_cis", PlayerRole.AWPer, PlayerRole.Lurker, 93f, 94f, 1.15f),
                P("ply_b1tx", "Valeriy", "Vakhovskiy", "b1tX", "b1t", "2003-01-05", "UA", EsportsRegion.CIS, 2020, "org_natus_nova", PlayerRole.Rifler, PlayerRole.Support, 91f, 92f, 1.15f),

                // 2021–2025 Wonderkids
                P("ply_m0n3sy", "Ilya", "Osipov", "m0N3SY", "m0NESY", "2005-05-01", "RU", EsportsRegion.CIS, 2021, "org_g2_samurai", PlayerRole.AWPer, PlayerRole.Rifler, 95f, 98f, 1.18f),
                P("ply_d0nk", "Danil", "Kryshkovets", "d0nk", "donk", "2007-01-25", "RU", EsportsRegion.CIS, 2023, "org_spirit_cis", PlayerRole.EntryFragger, PlayerRole.Rifler, 96f, 99f, 1.15f),
                P("ply_j1mp", "Jimi", "Salo", "J1mp", "Jimpphat", "2006-09-09", "FI", EsportsRegion.Europe, 2023, "org_mousesport_eu", PlayerRole.Lurker, PlayerRole.Support, 88f, 93f, 1.18f),
                P("ply_910x", "Usukhbayar", "Banzragch", "910X", "910", "2002-07-07", "MN", EsportsRegion.Asia, 2022, "org_mongolz_mn", PlayerRole.AWPer, PlayerRole.Rifler, 87f, 91f, 1.15f)
            };
        }

        private static HistoricalPlayerTemplate P(
            string id,
            string first,
            string last,
            string nick,
            string inspiredBy,
            string birthIso,
            string nat,
            EsportsRegion region,
            int debutYear,
            string preferredOrg,
            PlayerRole primary,
            PlayerRole secondary,
            float peak,
            float potential,
            float longevity)
        {
            // Note: Clutch passed cleanly as secondary fallback if needed? Keep valid PlayerRole only.
            return new HistoricalPlayerTemplate
            {
                TemplateId = id,
                FirstName = first,
                LastName = last,
                Nickname = nick,
                InspiredBy = inspiredBy,
                BirthDateIso = birthIso,
                Nationality = nat,
                Region = region,
                DebutYear = debutYear,
                PreferredOrgTemplateId = preferredOrg,
                PrimaryRole = primary,
                SecondaryRole = secondary,
                PeakRating = peak,
                Potential = potential,
                LongevityFactor = longevity
            };
        }
    }
}
