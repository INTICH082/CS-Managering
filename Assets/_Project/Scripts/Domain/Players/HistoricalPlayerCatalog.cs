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
    /// Curated database of 175+ recognizable historical CS:GO/CS2 pros, champions, and wonderkids (2012..2026).
    /// Players with DebutYear <= CampaignStartYear spawn immediately; later talents emerge on schedule.
    /// </summary>
    public static partial class HistoricalPlayerCatalog
    {
        private static IReadOnlyList<HistoricalPlayerTemplate> _cachedAll;

        public static IReadOnlyList<HistoricalPlayerTemplate> GetAllTemplates()
        {
            if (_cachedAll != null) return _cachedAll;

            var list = new List<HistoricalPlayerTemplate>(650);
            list.AddRange(GetCoreTemplates());
            AddEuropePlayers(list);
            AddCisPlayers(list);
            AddAmericasAndApacPlayers(list);
            AddExtendedPlayers(list);
            _cachedAll = list;
            return _cachedAll;
        }

        private static HistoricalPlayerTemplate[] GetCoreTemplates()
        {
            return new[]
            {
                // ==================== 2012–2013 DAWN LEGENDS ====================
                // NiP
                P("ply_f0xter", "Patrik", "Lindstrom", "f0xter", "f0rest", "1988-06-10", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.Rifler, PlayerRole.AWPer, 89f, 90f, 1.25f),
                P("ply_getr1ght", "Christopher", "Alesund", "GetR1ght", "GeT_RiGhT", "1990-05-29", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.Lurker, PlayerRole.Rifler, 91f, 92f, 1.05f),
                P("ply_x1ztr", "Richard", "Landqvist", "x1ztr", "Xizt", "1991-02-22", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.IGL, PlayerRole.Support, 82f, 83f, 1.10f),
                P("ply_fr1berg", "Adam", "Friberg", "fr1berg", "friberg", "1991-10-19", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 85f, 0.95f),
                P("ply_fiff", "Robin", "Johansson", "f1ff", "Fifflaren", "1987-11-30", "SE", EsportsRegion.Europe, 2012, "org_nordic_ninjas", PlayerRole.Support, PlayerRole.AWPer, 77f, 78f, 0.85f),

                // NAVI
                P("ply_zeusx", "Danylo", "Tesenko", "ZeusX", "Zeus", "1987-10-08", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.IGL, PlayerRole.Support, 84f, 85f, 1.20f),
                P("ply_edwardo", "Ioann", "Sukhariev", "Edw4rd", "Edward", "1987-12-28", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 85f, 1.15f),
                P("ply_markel", "Yegor", "Markelov", "markel0ff", "markeloff", "1988-02-12", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 86f, 0.90f),
                P("ply_starix", "Sergey", "Ischuk", "st4rix", "starix", "1987-12-14", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.Support, PlayerRole.Rifler, 81f, 82f, 0.95f),
                P("ply_ceh9x", "Arsenij", "Trynozhenko", "c3h9", "ceh9", "1989-01-03", "UA", EsportsRegion.CIS, 2012, "org_natus_nova", PlayerRole.Support, PlayerRole.Rifler, 78f, 79f, 0.85f),
                P("ply_guardian", "Ladislav", "Kovacs", "Guard1an", "GuardiaN", "1991-07-09", "SK", EsportsRegion.Europe, 2012, "org_natus_nova", PlayerRole.AWPer, PlayerRole.Rifler, 91f, 92f, 1.05f),
                P("ply_seized", "Denis", "Kostin", "s3ized", "seized", "1994-09-09", "RU", EsportsRegion.CIS, 2013, "org_natus_nova", PlayerRole.Support, PlayerRole.IGL, 83f, 84f, 0.92f),

                // Virtus.pro Golden Five
                P("ply_n3ox", "Filip", "Kubski", "N3oX", "NEO", "1987-06-15", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.IGL, PlayerRole.Lurker, 86f, 87f, 1.20f),
                P("ply_tazx", "Wiktor", "Wojtas", "TaZx", "TaZ", "1986-06-06", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.Support, PlayerRole.IGL, 84f, 85f, 1.25f),
                P("ply_pashab", "Jaroslaw", "Jarzabkowski", "pashaB", "pashaBiceps", "1988-04-11", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.AWPer, PlayerRole.Rifler, 87f, 88f, 1.05f),
                P("ply_snax", "Janusz", "Pogorzelski", "Sn4x", "Snax", "1993-07-05", "PL", EsportsRegion.CIS, 2012, "org_virtus_vanguard", PlayerRole.Lurker, PlayerRole.AWPer, 89f, 90f, 1.25f),
                P("ply_byali", "Pawel", "Bielinski", "by4li", "byali", "1994-03-30", "PL", EsportsRegion.Europe, 2013, "org_virtus_vanguard", PlayerRole.Rifler, PlayerRole.EntryFragger, 85f, 86f, 0.92f),

                // VeryGames / Titan / French Core
                P("ply_kennyz", "Kenny", "Schrub", "kennyZ", "kennyS", "1995-05-19", "FR", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.AWPer, PlayerRole.Rifler, 93f, 94f, 0.92f),
                P("ply_shoxie", "Richard", "Papillon", "sh0xie", "shox", "1992-05-27", "FR", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.Lurker, PlayerRole.IGL, 90f, 91f, 1.08f),
                P("ply_ex6tenz", "Kevin", "Droolans", "Ex6T3nZ", "Ex6TenZ", "1990-04-30", "BE", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.IGL, PlayerRole.Support, 81f, 82f, 1.00f),
                P("ply_nbk", "Nathan", "Schmitt", "NBK-", "NBK-", "1994-06-05", "FR", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.Support, PlayerRole.IGL, 86f, 87f, 1.15f),
                P("ply_scream", "Adil", "Benrlitom", "Scr3aM", "ScreaM", "1994-07-02", "BE", EsportsRegion.Europe, 2012, "org_titan_forge", PlayerRole.EntryFragger, PlayerRole.Rifler, 88f, 89f, 0.90f),
                P("ply_apex", "Dan", "Madesclaire", "apEXx", "apEX", "1993-02-22", "FR", EsportsRegion.Europe, 2012, "org_nova_vitality", PlayerRole.IGL, PlayerRole.EntryFragger, 88f, 89f, 1.35f),
                P("ply_happy", "Vincent", "Schopenhauer", "H4ppy", "Happy", "1991-11-23", "FR", EsportsRegion.Europe, 2012, "org_epsilon_fr", PlayerRole.IGL, PlayerRole.Lurker, 86f, 87f, 0.95f),
                P("ply_kioshima", "Fabien", "Fiey", "kioSh1Ma", "kioShiMa", "1994-07-26", "FR", EsportsRegion.Europe, 2013, "org_epsilon_fr", PlayerRole.Support, PlayerRole.Rifler, 85f, 86f, 0.95f),
                P("ply_bodyy", "Alexandre", "Pianaro", "b0dyy", "bodyy", "1997-01-08", "FR", EsportsRegion.Europe, 2013, "org_3dmax_fr", PlayerRole.IGL, PlayerRole.Rifler, 82f, 83f, 1.22f),

                // Fnatic Sweden
                P("ply_olofk", "Olof", "Kajbjer", "olofK", "olofmeister", "1992-01-31", "SE", EsportsRegion.Europe, 2012, "org_fury_logic", PlayerRole.Rifler, PlayerRole.AWPer, 92f, 93f, 1.05f),
                P("ply_flusha", "Robin", "Ronnquist", "fl0sha", "flusha", "1993-08-12", "SE", EsportsRegion.Europe, 2012, "org_fury_logic", PlayerRole.Lurker, PlayerRole.IGL, 89f, 90f, 1.05f),
                P("ply_jw", "Jesper", "Wecksell", "JWz", "JW", "1995-02-23", "SE", EsportsRegion.Europe, 2012, "org_fury_logic", PlayerRole.AWPer, PlayerRole.EntryFragger, 88f, 89f, 1.10f),
                P("ply_krimz", "Freddy", "Johansson", "KR1MZ", "KRIMZ", "1994-04-25", "SE", EsportsRegion.Europe, 2013, "org_fury_logic", PlayerRole.Support, PlayerRole.Rifler, 89f, 90f, 1.32f),
                P("ply_pronax", "Markus", "Wallsten", "pr0nax", "pronax", "1991-06-24", "SE", EsportsRegion.Europe, 2012, "org_fury_logic", PlayerRole.IGL, PlayerRole.Support, 81f, 82f, 0.90f),
                P("ply_dennis", "Dennis", "Edman", "d3nnis", "dennis", "1991-01-07", "SE", EsportsRegion.Europe, 2013, "org_lgb_se", PlayerRole.Rifler, PlayerRole.IGL, 85f, 86f, 0.95f),

                // Danish Legends
                P("ply_karr1gan", "Finn", "Andersen", "karr1gan", "karrigan", "1990-04-14", "DK", EsportsRegion.Europe, 2012, "org_faze_clan", PlayerRole.IGL, PlayerRole.EntryFragger, 88f, 89f, 1.35f),
                P("ply_dev1se", "Nicolai", "Reedtz", "dev1se", "device", "1995-09-08", "DK", EsportsRegion.Europe, 2013, "org_astral_union", PlayerRole.AWPer, PlayerRole.Rifler, 94f, 95f, 1.25f),
                P("ply_dupreeh", "Peter", "Rasmussen", "dupr3eh", "dupreeh", "1993-03-26", "DK", EsportsRegion.Europe, 2012, "org_dignity_uk", PlayerRole.EntryFragger, PlayerRole.Rifler, 90f, 91f, 1.25f),
                P("ply_xyp9x", "Andreas", "Hojsleth", "Xyp9X", "Xyp9x", "1995-09-11", "DK", EsportsRegion.Europe, 2013, "org_dignity_uk", PlayerRole.Support, PlayerRole.Lurker, 87f, 88f, 1.15f),
                P("ply_cajunb", "Rene", "Borg", "cajunB", "cajunb", "1989-12-09", "DK", EsportsRegion.Europe, 2012, "org_cph_wolves", PlayerRole.AWPer, PlayerRole.Rifler, 83f, 84f, 1.00f),
                P("ply_msl", "Mathias", "Lauridsen", "MSL", "MSL", "1994-12-27", "DK", EsportsRegion.Europe, 2012, "org_cph_wolves", PlayerRole.IGL, PlayerRole.AWPer, 80f, 81f, 1.05f),
                P("ply_aizy", "Philip", "Aistrup", "a1zy", "aizy", "1996-06-27", "DK", EsportsRegion.Europe, 2013, "org_cph_wolves", PlayerRole.Rifler, PlayerRole.EntryFragger, 84f, 85f, 1.00f),

                // MOUZ / Germany / CIS / NA / Asia / OCE 2012-2013
                P("ply_gobb", "Fatih", "Dayik", "g0b_b", "gob b", "1987-07-10", "DE", EsportsRegion.Europe, 2012, "org_mousesport_eu", PlayerRole.IGL, PlayerRole.Support, 80f, 81f, 1.15f),
                P("ply_chrisj", "Chris", "de Jong", "chr1sJ", "chrisJ", "1990-05-25", "NL", EsportsRegion.Europe, 2012, "org_mousesport_eu", PlayerRole.AWPer, PlayerRole.IGL, 84f, 85f, 1.12f),
                P("ply_dosia", "Mihail", "Stolyarov", "D0sia", "Dosia", "1988-08-06", "RU", EsportsRegion.CIS, 2012, "org_hell_riders", PlayerRole.Lurker, PlayerRole.Support, 84f, 85f, 1.05f),
                P("ply_adren_kz", "Dauren", "Kystaubayev", "Adr3N", "AdreN", "1990-02-04", "KZ", EsportsRegion.CIS, 2012, "org_hell_riders", PlayerRole.Rifler, PlayerRole.IGL, 85f, 86f, 1.05f),
                P("ply_ange1", "Kirill", "Karasow", "ANGE1", "ANGE1", "1989-09-10", "UA", EsportsRegion.CIS, 2012, "org_hell_riders", PlayerRole.IGL, PlayerRole.EntryFragger, 82f, 83f, 1.15f),
                P("ply_b1ade_p", "Andrey", "Gorodenskiy", "B1ad3", "B1ad3 (Player)", "1986-11-11", "UA", EsportsRegion.CIS, 2012, "org_flipside_cis", PlayerRole.IGL, PlayerRole.Support, 78f, 79f, 1.10f),
                P("ply_n0thing", "Jordan", "Gilbert", "n0th1ng", "n0thing", "1990-10-25", "US", EsportsRegion.NorthAmerica, 2012, "org_complex_gaming", PlayerRole.Lurker, PlayerRole.Rifler, 84f, 85f, 1.05f),
                P("ply_hiko", "Spencer", "Martin", "H1ko", "Hiko", "1990-03-06", "US", EsportsRegion.NorthAmerica, 2012, "org_complex_gaming", PlayerRole.Lurker, PlayerRole.Support, 85f, 86f, 1.02f),
                P("ply_seangares", "Sean", "Gares", "sgares", "seang@res", "1988-06-08", "US", EsportsRegion.NorthAmerica, 2012, "org_complex_gaming", PlayerRole.IGL, PlayerRole.Support, 79f, 80f, 1.00f),
                P("ply_skadoodle", "Tyler", "Latham", "Skad00dle", "Skadoodle", "1993-07-21", "US", EsportsRegion.NorthAmerica, 2013, "org_ibuypower_na", PlayerRole.AWPer, PlayerRole.Rifler, 87f, 88f, 0.95f),
                P("ply_dazed", "Sam", "Marine", "DaZeD", "DaZeD", "1989-08-19", "US", EsportsRegion.NorthAmerica, 2013, "org_ibuypower_na", PlayerRole.IGL, PlayerRole.Rifler, 83f, 84f, 0.90f),
                P("ply_spunj", "Chad", "Burchill", "SPUNJ", "SPUNJ", "1989-07-10", "AU", EsportsRegion.Oceania, 2013, "org_vox_au", PlayerRole.IGL, PlayerRole.Support, 75f, 76f, 0.90f),
                P("ply_azr", "Aaron", "Ward", "AZR", "AZR", "1992-12-03", "AU", EsportsRegion.Oceania, 2013, "org_vox_au", PlayerRole.EntryFragger, PlayerRole.IGL, 80f, 81f, 1.08f),
                P("ply_mo_cn", "Ke", "Liu", "captainMo", "Mo", "1990-10-12", "CN", EsportsRegion.Asia, 2012, "org_tyloo_cn", PlayerRole.AWPer, PlayerRole.IGL, 78f, 79f, 1.02f),
                P("ply_somebody", "Haowen", "Xu", "somebody", "somebody", "1995-07-25", "CN", EsportsRegion.Asia, 2013, "org_tyloo_cn", PlayerRole.Lurker, PlayerRole.Rifler, 80f, 81f, 1.05f),

                // ==================== 2014–2017 RISING STARS & ERA ICONS ====================
                P("ply_s1mplx", "Oleksandr", "Kostyliev", "s1mplX", "s1mple", "1997-10-02", "UA", EsportsRegion.CIS, 2014, "org_natus_nova", PlayerRole.AWPer, PlayerRole.Rifler, 98f, 99f, 1.12f),
                P("ply_flamie", "Egor", "Vasilyev", "flam1e", "flamie", "1997-04-05", "RU", EsportsRegion.CIS, 2014, "org_natus_nova", PlayerRole.EntryFragger, PlayerRole.Rifler, 87f, 88f, 0.92f),
                P("ply_n1ko", "Nikola", "Kovac", "N1Ko", "NiKo", "1997-02-16", "BA", EsportsRegion.Europe, 2014, "org_falcons_sa", PlayerRole.Rifler, PlayerRole.EntryFragger, 96f, 97f, 1.30f),
                P("ply_rain", "Havard", "Nygaard", "ra1n", "rain", "1994-08-27", "NO", EsportsRegion.Europe, 2014, "org_faze_clan", PlayerRole.EntryFragger, PlayerRole.Rifler, 89f, 90f, 1.32f),

                // Brazilian Core
                P("ply_fa11en", "Gabriel", "Toledo", "Fa11en", "FalleN", "1991-05-30", "BR", EsportsRegion.SouthAmerica, 2014, "org_furia_br", PlayerRole.IGL, PlayerRole.AWPer, 90f, 91f, 1.35f),
                P("ply_c0ld", "Marcelo", "David", "c0ldz", "coldzera", "1994-10-31", "BR", EsportsRegion.SouthAmerica, 2015, "org_luminosity_br", PlayerRole.Rifler, PlayerRole.Lurker, 94f, 95f, 0.95f),
                P("ply_fer", "Fernando", "Alvarenga", "f3r", "fer", "1991-10-30", "BR", EsportsRegion.SouthAmerica, 2014, "org_luminosity_br", PlayerRole.EntryFragger, PlayerRole.Rifler, 90f, 91f, 1.00f),
                P("ply_taco", "Epitacio", "de Melo", "TAC0", "TACO", "1995-01-24", "BR", EsportsRegion.SouthAmerica, 2015, "org_luminosity_br", PlayerRole.Support, PlayerRole.EntryFragger, 82f, 83f, 1.05f),
                P("ply_fnx", "Lincoln", "Lau", "fnxX", "fnx", "1990-01-30", "BR", EsportsRegion.SouthAmerica, 2014, "org_sk_br", PlayerRole.Lurker, PlayerRole.Rifler, 85f, 86f, 0.92f),
                P("ply_boltz", "Ricardo", "Prass", "b0ltz", "boltz", "1997-04-10", "BR", EsportsRegion.SouthAmerica, 2015, "org_immortals_br", PlayerRole.Support, PlayerRole.Rifler, 84f, 85f, 0.98f),
                P("ply_kscerato", "Kaike", "Cerato", "KSCERATO", "KSCERATO", "1999-09-12", "BR", EsportsRegion.SouthAmerica, 2017, "org_furia_br", PlayerRole.Lurker, PlayerRole.Rifler, 91f, 92f, 1.25f),
                P("ply_yuurih", "Yuri", "Santos", "yuur1h", "yuurih", "1999-12-22", "BR", EsportsRegion.SouthAmerica, 2017, "org_furia_br", PlayerRole.Rifler, PlayerRole.Support, 88f, 89f, 1.22f),
                P("ply_chelo", "Marcelo", "Cespedes", "ch3lo", "chelo", "1998-06-02", "BR", EsportsRegion.SouthAmerica, 2017, "org_imperial_br", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 85f, 1.15f),

                // Astralis / Denmark 2014-2017
                P("ply_gla1ve", "Lukas", "Rossander", "gla1v3", "gla1ve", "1995-06-07", "DK", EsportsRegion.Europe, 2014, "org_astral_union", PlayerRole.IGL, PlayerRole.Support, 90f, 91f, 1.18f),
                P("ply_magisk", "Emil", "Reif", "Mag1sk", "Magisk", "1998-03-05", "DK", EsportsRegion.Europe, 2015, "org_astral_union", PlayerRole.Rifler, PlayerRole.Lurker, 91f, 92f, 1.22f),
                P("ply_k0nfig", "Kristian", "Wienecke", "k0nfig", "k0nfig", "1997-04-19", "DK", EsportsRegion.Europe, 2015, "org_north_dk", PlayerRole.EntryFragger, PlayerRole.Rifler, 87f, 88f, 1.05f),
                P("ply_valde", "Valdemar", "Vangsa", "v4lde", "valde", "1995-06-12", "DK", EsportsRegion.Europe, 2016, "org_north_dk", PlayerRole.Lurker, PlayerRole.IGL, 86f, 87f, 1.05f),
                P("ply_cadian", "Casper", "Moller", "cad1aN", "cadiaN", "1995-06-26", "DK", EsportsRegion.Europe, 2014, "org_astral_union", PlayerRole.IGL, PlayerRole.AWPer, 86f, 87f, 1.20f),
                P("ply_snappi", "Marco", "Pfeiffer", "Snapp1", "Snappi", "1990-06-09", "DK", EsportsRegion.Europe, 2015, "org_ence_fi", PlayerRole.IGL, PlayerRole.Support, 82f, 83f, 1.28f),

                // NA 2014-2017
                P("ply_stew2k", "Jake", "Yip", "Stew2X", "Stewie2K", "1998-01-07", "US", EsportsRegion.NorthAmerica, 2015, "org_cloud_nine", PlayerRole.EntryFragger, PlayerRole.IGL, 87f, 88f, 0.98f),
                P("ply_el1ge", "Jonathan", "Jablonowski", "El1GE", "EliGE", "1997-07-16", "US", EsportsRegion.NorthAmerica, 2015, "org_faze_clan", PlayerRole.EntryFragger, PlayerRole.Rifler, 91f, 92f, 1.25f),
                P("ply_autimatic", "Timothy", "Ta", "aut1matic", "autimatic", "1996-09-10", "US", EsportsRegion.NorthAmerica, 2015, "org_cloud_nine", PlayerRole.Rifler, PlayerRole.AWPer, 87f, 88f, 1.05f),
                P("ply_tarik", "Tarik", "Celik", "tar1k", "tarik", "1996-02-18", "US", EsportsRegion.NorthAmerica, 2014, "org_cloud_nine", PlayerRole.EntryFragger, PlayerRole.IGL, 87f, 88f, 0.95f),
                P("ply_rush", "Will", "Wierzba", "RUSH", "RUSH", "1994-06-07", "US", EsportsRegion.NorthAmerica, 2015, "org_cloud_nine", PlayerRole.EntryFragger, PlayerRole.Support, 83f, 84f, 1.00f),
                P("ply_nitr0", "Nick", "Cannella", "n1tr0", "nitr0", "1995-08-16", "US", EsportsRegion.NorthAmerica, 2014, "org_liquid_stream", PlayerRole.IGL, PlayerRole.Support, 84f, 85f, 1.10f),
                P("ply_naf", "Keith", "Markovic", "NAF", "NAF", "1997-11-24", "CA", EsportsRegion.NorthAmerica, 2014, "org_liquid_stream", PlayerRole.Lurker, PlayerRole.Rifler, 90f, 91f, 1.25f),
                P("ply_stanislaw", "Peter", "Jarguz", "stan1slaw", "stanislaw", "1994-03-31", "CA", EsportsRegion.NorthAmerica, 2015, "org_wildcard_na", PlayerRole.IGL, PlayerRole.Support, 80f, 81f, 1.20f),
                P("ply_brehze", "Vincent", "Cayonte", "Brehze", "Brehze", "1998-05-22", "US", EsportsRegion.NorthAmerica, 2016, "org_eg_na", PlayerRole.Rifler, PlayerRole.EntryFragger, 87f, 88f, 0.95f),
                P("ply_ethan", "Ethan", "Arnold", "Eth4n", "Ethan", "2000-03-02", "US", EsportsRegion.NorthAmerica, 2016, "org_eg_na", PlayerRole.Rifler, PlayerRole.Support, 86f, 87f, 1.00f),

                // EU / CIS / Asia / OCE 2014-2017
                P("ply_zyw0x", "Mathieu", "Herbaut", "Zyw0x", "ZywOo", "2000-11-09", "FR", EsportsRegion.Europe, 2017, "org_nova_vitality", PlayerRole.AWPer, PlayerRole.Rifler, 98f, 99f, 1.25f),
                P("ply_r0pz", "Robin", "Kool", "r0pz", "ropz", "1999-12-22", "EE", EsportsRegion.Europe, 2017, "org_nova_vitality", PlayerRole.Lurker, PlayerRole.Rifler, 94f, 95f, 1.25f),
                P("ply_electr0", "Denis", "Sharipov", "electr0", "electronic", "1998-09-02", "RU", EsportsRegion.CIS, 2017, "org_virtus_vanguard", PlayerRole.Rifler, PlayerRole.IGL, 92f, 93f, 1.12f),
                P("ply_tw1st", "Russel", "Van Dulken", "Tw1st", "Twistzz", "1999-11-14", "CA", EsportsRegion.NorthAmerica, 2017, "org_liquid_stream", PlayerRole.Rifler, PlayerRole.IGL, 92f, 93f, 1.22f),
                P("ply_tabsen", "Johannes", "Wodarz", "tabseN", "tabseN", "1995-04-05", "DE", EsportsRegion.Europe, 2014, "org_big_berlin", PlayerRole.IGL, PlayerRole.Rifler, 86f, 87f, 1.25f),
                P("ply_syrson", "Florian", "Rische", "syrsoN", "syrsoN", "1996-04-19", "DE", EsportsRegion.Europe, 2016, "org_big_berlin", PlayerRole.AWPer, PlayerRole.Rifler, 86f, 87f, 1.05f),
                P("ply_xantares", "Ismailcan", "Dortkardes", "XANTARES", "XANTARES", "1995-08-07", "TR", EsportsRegion.Europe, 2015, "org_eternal_tr", PlayerRole.EntryFragger, PlayerRole.Rifler, 91f, 92f, 1.28f),
                P("ply_woxic", "Ozgur", "Eker", "w0xic", "woxic", "1998-09-02", "TR", EsportsRegion.Europe, 2016, "org_eternal_tr", PlayerRole.AWPer, PlayerRole.Rifler, 88f, 89f, 1.15f),
                P("ply_maj3r", "Engin", "Kupeli", "MAJ3R", "MAJ3R", "1991-01-25", "TR", EsportsRegion.Europe, 2015, "org_eternal_tr", PlayerRole.IGL, PlayerRole.Support, 81f, 82f, 1.30f),
                P("ply_calyx", "Bugra", "Arkin", "Calyx", "Calyx", "1998-06-24", "TR", EsportsRegion.Europe, 2016, "org_space_soldiers", PlayerRole.Rifler, PlayerRole.Support, 82f, 83f, 1.15f),
                P("ply_oskar", "Tomas", "Stastny", "osk4r", "oskar", "1991-06-27", "CZ", EsportsRegion.Europe, 2014, "org_mousesport_eu", PlayerRole.AWPer, PlayerRole.Rifler, 88f, 89f, 1.05f),
                P("ply_sunny", "Miikka", "Kemppi", "suNny", "suNny", "1994-08-24", "FI", EsportsRegion.Europe, 2015, "org_ence_fi", PlayerRole.Rifler, PlayerRole.EntryFragger, 86f, 87f, 0.95f),
                P("ply_aleksib", "Aleksi", "Virolainen", "Aleksib", "Aleksib", "1997-03-30", "FI", EsportsRegion.Europe, 2016, "org_natus_nova", PlayerRole.IGL, PlayerRole.Support, 86f, 87f, 1.25f),
                P("ply_allu", "Aleksi", "Jalli", "alluX", "allu", "1992-05-20", "FI", EsportsRegion.Europe, 2014, "org_ence_fi", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 86f, 1.05f),
                P("ply_sergej", "Jere", "Salo", "sergej", "sergej", "2002-03-01", "FI", EsportsRegion.Europe, 2017, "org_ence_fi", PlayerRole.Rifler, PlayerRole.EntryFragger, 87f, 90f, 0.85f),
                P("ply_hobbit", "Abay", "Khassenov", "HObbit", "HObbit", "1994-05-18", "KZ", EsportsRegion.CIS, 2015, "org_gambit_cis", PlayerRole.Rifler, PlayerRole.Lurker, 88f, 89f, 1.18f),
                P("ply_jame", "Dzhami", "Ali", "J4me", "Jame", "1998-08-23", "RU", EsportsRegion.CIS, 2017, "org_parivision_cis", PlayerRole.IGL, PlayerRole.AWPer, 88f, 89f, 1.22f),
                P("ply_qikert", "Alexey", "Golubev", "Q1kert", "qikert", "1999-01-01", "KZ", EsportsRegion.CIS, 2017, "org_parivision_cis", PlayerRole.Support, PlayerRole.IGL, 84f, 85f, 1.15f),
                P("ply_chopper", "Leonid", "Vishnyakov", "ch0pper", "chopper", "1997-02-04", "RU", EsportsRegion.CIS, 2016, "org_spirit_cis", PlayerRole.IGL, PlayerRole.Support, 84f, 85f, 1.25f),
                P("ply_boombl4", "Kirill", "Mikhaylov", "Boombl4", "Boombl4", "1998-12-20", "RU", EsportsRegion.CIS, 2017, "org_betboom_cis", PlayerRole.IGL, PlayerRole.EntryFragger, 84f, 85f, 1.18f),
                P("ply_jks", "Justin", "Savage", "jks", "jks", "1995-12-12", "AU", EsportsRegion.Oceania, 2014, "org_flyquest_au", PlayerRole.Lurker, PlayerRole.Support, 87f, 88f, 1.20f),
                P("ply_jkaem", "Joakim", "Myrbostad", "jkaem", "jkaem", "1994-04-28", "NO", EsportsRegion.Europe, 2015, "org_renegades_au", PlayerRole.EntryFragger, PlayerRole.Rifler, 85f, 86f, 1.18f),
                P("ply_bntet", "Hansel", "Ferdinand", "BnTeT", "BnTeT", "1995-08-28", "ID", EsportsRegion.Asia, 2016, "org_tyloo_cn", PlayerRole.IGL, PlayerRole.Rifler, 83f, 84f, 1.10f),

                // ==================== 2018–2022 MODERN ERA ====================
                P("ply_sh1ro", "Dmitry", "Sokolov", "sh1r0", "sh1ro", "2001-07-15", "RU", EsportsRegion.CIS, 2019, "org_spirit_cis", PlayerRole.AWPer, PlayerRole.Lurker, 94f, 95f, 1.20f),
                P("ply_b1tx", "Valeriy", "Vakhovskiy", "b1tX", "b1t", "2003-01-05", "UA", EsportsRegion.CIS, 2020, "org_natus_nova", PlayerRole.Rifler, PlayerRole.Support, 91f, 92f, 1.20f),
                P("ply_m0n3sy", "Ilya", "Osipov", "m0N3SY", "m0NESY", "2005-05-01", "RU", EsportsRegion.CIS, 2021, "org_falcons_sa", PlayerRole.AWPer, PlayerRole.Rifler, 96f, 98f, 1.22f),
                P("ply_ax1le", "Sergey", "Rykhtorov", "Ax1Le", "Ax1Le", "2002-04-29", "RU", EsportsRegion.CIS, 2019, "org_betboom_cis", PlayerRole.Rifler, PlayerRole.Lurker, 91f, 92f, 1.05f),
                P("ply_nafany", "Vladislav", "Gorshkov", "nafany", "nafany", "2001-06-15", "RU", EsportsRegion.CIS, 2019, "org_gambit_cis", PlayerRole.IGL, PlayerRole.EntryFragger, 83f, 85f, 1.05f),
                P("ply_interz", "Timofey", "Yakushin", "interz", "interz", "2000-08-04", "RU", EsportsRegion.CIS, 2019, "org_gambit_cis", PlayerRole.Support, PlayerRole.Rifler, 82f, 84f, 1.10f),
                P("ply_perfecto", "Ilya", "Zalutskiy", "Perfect0", "Perfecto", "1999-11-24", "RU", EsportsRegion.CIS, 2018, "org_virtus_vanguard", PlayerRole.Support, PlayerRole.Lurker, 87f, 88f, 1.15f),
                P("ply_yekindar", "Mareks", "Galinskis", "YEK1NDAR", "YEKINDAR", "1999-10-04", "LV", EsportsRegion.Europe, 2018, "org_furia_br", PlayerRole.EntryFragger, PlayerRole.Rifler, 90f, 91f, 1.12f),
                P("ply_fl1t", "Evgeniy", "Lebedev", "FL1T", "FL1T", "2001-01-23", "RU", EsportsRegion.CIS, 2019, "org_virtus_vanguard", PlayerRole.Rifler, PlayerRole.EntryFragger, 88f, 90f, 1.15f),
                P("ply_fame", "Petr", "Bolyshev", "f4me", "fame", "2003-02-14", "RU", EsportsRegion.CIS, 2021, "org_virtus_vanguard", PlayerRole.Lurker, PlayerRole.Rifler, 86f, 89f, 1.15f),
                P("ply_magixx", "Boris", "Vorobiev", "magixx", "magixx", "2003-06-03", "RU", EsportsRegion.CIS, 2019, "org_spirit_cis", PlayerRole.Support, PlayerRole.Rifler, 85f, 87f, 1.15f),
                P("ply_degster", "Abdul", "Gasanov", "degster", "degster", "2001-07-21", "RU", EsportsRegion.CIS, 2019, "org_falcons_sa", PlayerRole.AWPer, PlayerRole.Rifler, 88f, 90f, 1.10f),
                P("ply_w0nderful", "Ihor", "Zhdanov", "w0nderful", "w0nderful", "2004-12-14", "UA", EsportsRegion.CIS, 2021, "org_natus_nova", PlayerRole.AWPer, PlayerRole.Rifler, 89f, 93f, 1.18f),
                P("ply_im", "Mihai", "Ivan", "iM", "iM", "1999-07-29", "RO", EsportsRegion.Europe, 2020, "org_natus_nova", PlayerRole.EntryFragger, PlayerRole.Rifler, 88f, 90f, 1.15f),
                P("ply_jl", "Justinas", "Lekavicius", "jL", "jL", "1999-09-29", "LT", EsportsRegion.Europe, 2020, "org_natus_nova", PlayerRole.Rifler, PlayerRole.EntryFragger, 89f, 90f, 1.15f),
                P("ply_hunter", "Nemanja", "Kovac", "huNter-", "huNter-", "1996-01-03", "BA", EsportsRegion.Europe, 2018, "org_g2_samurai", PlayerRole.Lurker, PlayerRole.Rifler, 88f, 89f, 1.20f),
                P("ply_malbsmd", "Mario", "Samayoa", "malbsMd", "malbsMd", "2002-11-11", "GT", EsportsRegion.NorthAmerica, 2021, "org_g2_samurai", PlayerRole.EntryFragger, PlayerRole.Rifler, 89f, 93f, 1.18f),
                P("ply_heavygod", "Nikita", "Martynenko", "HeavyGod", "HeavyGod", "2002-09-07", "IL", EsportsRegion.Europe, 2022, "org_g2_samurai", PlayerRole.Support, PlayerRole.Rifler, 87f, 91f, 1.18f),
                P("ply_snax_g2", "Kamil", "Sokolowski", "siuhy", "siuhy", "2002-08-26", "PL", EsportsRegion.Europe, 2021, "org_liquid_stream", PlayerRole.IGL, PlayerRole.Rifler, 86f, 90f, 1.22f),
                P("ply_broky", "Helvijs", "Saukants", "broky", "broky", "2001-02-14", "LV", EsportsRegion.Europe, 2019, "org_faze_clan", PlayerRole.AWPer, PlayerRole.Lurker, 91f, 92f, 1.18f),
                P("ply_frozen", "David", "Cernansky", "fr0zen", "frozen", "2002-07-18", "SK", EsportsRegion.Europe, 2018, "org_faze_clan", PlayerRole.Lurker, PlayerRole.Rifler, 91f, 93f, 1.22f),
                P("ply_spinx", "Lotan", "Giladi", "Spinx", "Spinx", "2000-09-13", "IL", EsportsRegion.Europe, 2020, "org_mousesport_eu", PlayerRole.Lurker, PlayerRole.Rifler, 90f, 92f, 1.18f),
                P("ply_flamez", "Shahar", "Shushan", "flameZ", "flameZ", "2003-06-22", "IL", EsportsRegion.Europe, 2020, "org_nova_vitality", PlayerRole.EntryFragger, PlayerRole.Rifler, 90f, 93f, 1.20f),
                P("ply_mezii", "William", "Merriman", "mezii", "mezii", "1998-10-08", "GB", EsportsRegion.Europe, 2019, "org_nova_vitality", PlayerRole.Support, PlayerRole.IGL, 86f, 88f, 1.18f),
                P("ply_torzsi", "Adam", "Torzsas", "torzsi", "torzsi", "2002-05-17", "HU", EsportsRegion.Europe, 2020, "org_mousesport_eu", PlayerRole.AWPer, PlayerRole.Rifler, 88f, 91f, 1.18f),
                P("ply_xertion", "Dorian", "Berman", "xertioN", "xertioN", "2004-07-21", "IL", EsportsRegion.Europe, 2021, "org_mousesport_eu", PlayerRole.EntryFragger, PlayerRole.Rifler, 89f, 92f, 1.18f),
                P("ply_brollan", "Ludvig", "Brolin", "Brollan", "Brollan", "2002-06-17", "SE", EsportsRegion.Europe, 2018, "org_mousesport_eu", PlayerRole.IGL, PlayerRole.Rifler, 86f, 89f, 1.18f),
                P("ply_stavn", "Martin", "Lund", "stavn", "stavn", "2002-03-26", "DK", EsportsRegion.Europe, 2018, "org_astral_union", PlayerRole.Rifler, PlayerRole.EntryFragger, 89f, 91f, 1.15f),
                P("ply_jabbi", "Jakob", "Nygaard", "jabbi", "jabbi", "2003-07-23", "DK", EsportsRegion.Europe, 2020, "org_astral_union", PlayerRole.Lurker, PlayerRole.EntryFragger, 87f, 90f, 1.15f),
                P("ply_teses", "Rasmus", "Madsen", "TeSeS", "TeSeS", "2000-12-12", "DK", EsportsRegion.Europe, 2019, "org_falcons_sa", PlayerRole.Rifler, PlayerRole.Support, 87f, 89f, 1.18f),
                P("ply_kyxsan", "Damjan", "Stoilkovski", "kyxsan", "kyxsan", "2000-06-11", "MK", EsportsRegion.Europe, 2021, "org_falcons_sa", PlayerRole.IGL, PlayerRole.Support, 84f, 87f, 1.22f),
                P("ply_nertz", "Guy", "Iluz", "NertZ", "NertZ", "1999-07-16", "IL", EsportsRegion.Europe, 2020, "org_liquid_stream", PlayerRole.EntryFragger, PlayerRole.Rifler, 88f, 90f, 1.18f),
                P("ply_sunpayus", "Alvaro", "Garcia", "SunPayus", "SunPayus", "1998-11-28", "ES", EsportsRegion.Europe, 2020, "org_heroic_dk", PlayerRole.AWPer, PlayerRole.Rifler, 88f, 89f, 1.15f),
                P("ply_blamef", "Benjamin", "Bremer", "blameF", "blameF", "1997-06-10", "DK", EsportsRegion.Europe, 2018, "org_fury_logic", PlayerRole.IGL, PlayerRole.Lurker, 87f, 88f, 1.18f),
                P("ply_rez", "Fredrik", "Sterner", "REZ", "REZ", "1998-01-11", "SE", EsportsRegion.Europe, 2018, "org_gamer_legion", PlayerRole.Rifler, PlayerRole.EntryFragger, 85f, 86f, 1.15f),
                P("ply_krimbo", "Karim", "Moussa", "Krimbo", "Krimbo", "2002-09-23", "DE", EsportsRegion.Europe, 2021, "org_big_berlin", PlayerRole.Lurker, PlayerRole.Rifler, 85f, 89f, 1.18f),
                P("ply_ultimate", "Roland", "Tomkowiak", "ultimate", "ultimate", "2003-08-29", "PL", EsportsRegion.Europe, 2022, "org_liquid_stream", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 89f, 1.18f),
                P("ply_jt", "Johnny", "Theodosiou", "JT", "JT", "1999-04-06", "ZA", EsportsRegion.NorthAmerica, 2019, "org_complex_gaming", PlayerRole.IGL, PlayerRole.Support, 82f, 84f, 1.18f),
                P("ply_hallzerk", "Hakon", "Fjaerli", "hallzerk", "hallzerk", "2000-07-04", "NO", EsportsRegion.NorthAmerica, 2020, "org_complex_gaming", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 87f, 1.15f),
                P("ply_grim", "Michael", "Wince", "Grim", "Grim", "2000-11-22", "US", EsportsRegion.NorthAmerica, 2019, "org_complex_gaming", PlayerRole.Rifler, PlayerRole.EntryFragger, 84f, 86f, 1.15f),
                P("ply_floppy", "Ricky", "Kemery", "floppy", "floppy", "1999-11-11", "US", EsportsRegion.NorthAmerica, 2019, "org_complex_gaming", PlayerRole.Lurker, PlayerRole.Support, 83f, 85f, 1.12f),
                P("ply_biguzera", "Rodrigo", "Bittencourt", "biguzera", "biguzera", "1997-01-13", "BR", EsportsRegion.SouthAmerica, 2019, "org_pain_br", PlayerRole.IGL, PlayerRole.EntryFragger, 85f, 87f, 1.20f),
                P("ply_nqz", "Lucas", "Soares", "nqz", "nqz", "2005-01-29", "BR", EsportsRegion.SouthAmerica, 2022, "org_pain_br", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 90f, 1.18f),
                P("ply_insani", "Felipe", "Yuji", "insani", "insani", "2004-06-21", "BR", EsportsRegion.SouthAmerica, 2022, "org_mibr_br", PlayerRole.EntryFragger, PlayerRole.Rifler, 87f, 91f, 1.18f),
                P("ply_exit", "Raphael", "Lacerda", "exit", "exit", "1996-05-08", "BR", EsportsRegion.SouthAmerica, 2018, "org_mibr_br", PlayerRole.IGL, PlayerRole.Lurker, 82f, 84f, 1.18f),
                P("ply_dumau", "Eduardo", "Wolkmer", "dumau", "dumau", "2003-11-20", "BR", EsportsRegion.SouthAmerica, 2020, "org_legacy_br", PlayerRole.Rifler, PlayerRole.EntryFragger, 83f, 87f, 1.15f),
                P("ply_blitz", "Garidmagnai", "Byambasuren", "bLitz", "bLitz", "2001-07-04", "MN", EsportsRegion.Asia, 2020, "org_mongolz_mn", PlayerRole.IGL, PlayerRole.Rifler, 86f, 89f, 1.22f),
                P("ply_techno4k", "Sodbayar", "Munkhbold", "Techno4K", "Techno4K", "2005-06-17", "MN", EsportsRegion.Asia, 2021, "org_mongolz_mn", PlayerRole.EntryFragger, PlayerRole.Rifler, 86f, 90f, 1.18f),
                P("ply_910x", "Usukhbayar", "Banzragch", "910X", "910", "2002-07-07", "MN", EsportsRegion.Asia, 2022, "org_mongolz_mn", PlayerRole.AWPer, PlayerRole.Rifler, 88f, 91f, 1.18f),
                P("ply_senzu", "Azbayar", "Munkhbold", "Senzu", "Senzu", "2006-09-21", "MN", EsportsRegion.Asia, 2022, "org_mongolz_mn", PlayerRole.Rifler, PlayerRole.EntryFragger, 89f, 94f, 1.18f),
                P("ply_mzinho", "Ayush", "Batbold", "mzinho", "mzinho", "2007-06-28", "MN", EsportsRegion.Asia, 2022, "org_mongolz_mn", PlayerRole.Support, PlayerRole.Lurker, 85f, 91f, 1.18f),
                P("ply_liazz", "Jay", "Tregillgas", "Liazz", "Liazz", "1997-08-05", "AU", EsportsRegion.Oceania, 2018, "org_flyquest_au", PlayerRole.Lurker, PlayerRole.Support, 81f, 83f, 1.12f),
                P("ply_ins", "Joshua", "Potter", "INS", "INS", "1998-06-22", "AU", EsportsRegion.Oceania, 2019, "org_flyquest_au", PlayerRole.IGL, PlayerRole.Rifler, 82f, 84f, 1.18f),
                P("ply_story", "Joao", "Vieira", "story", "story", "2002-06-05", "PT", EsportsRegion.Europe, 2021, "org_saw_pt", PlayerRole.AWPer, PlayerRole.Rifler, 84f, 88f, 1.15f),
                P("ply_ewjerkz", "Michel", "Pinto", "ewjerkz", "ewjerkz", "2000-09-14", "PT", EsportsRegion.Europe, 2021, "org_saw_pt", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 87f, 1.15f),
                P("ply_xant_maka", "Bryan", "Canda", "Maka", "Maka", "1997-11-26", "FR", EsportsRegion.Europe, 2019, "org_3dmax_fr", PlayerRole.IGL, PlayerRole.AWPer, 84f, 86f, 1.15f),
                P("ply_graviti", "Filip", "Brankovic", "Graviti", "Graviti", "2003-04-08", "FR", EsportsRegion.Europe, 2022, "org_3dmax_fr", PlayerRole.IGL, PlayerRole.Rifler, 82f, 86f, 1.18f),
                P("ply_s1ren", "Pavel", "Ogloblin", "s1ren", "s1ren", "2002-11-04", "RU", EsportsRegion.CIS, 2021, "org_betboom_cis", PlayerRole.Support, PlayerRole.Rifler, 84f, 87f, 1.15f),
                P("ply_magnojez", "Kirill", "Rodnov", "Magnojez", "Magnojez", "2004-07-04", "RU", EsportsRegion.CIS, 2022, "org_betboom_cis", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 89f, 1.18f),
                P("ply_headtr1ck", "Daniil", "Valitov", "headtr1ck", "headtr1ck", "2004-06-29", "UA", EsportsRegion.CIS, 2022, "org_b8_ua", PlayerRole.AWPer, PlayerRole.Rifler, 84f, 89f, 1.18f),
                P("ply_npl", "Andrii", "Kukharskyi", "npl", "npl", "2005-07-12", "UA", EsportsRegion.CIS, 2022, "org_b8_ua", PlayerRole.IGL, PlayerRole.Rifler, 82f, 87f, 1.18f),

                // ==================== 2023–2026 NEW WAVE & WONDERKIDS ====================
                P("ply_d0nk", "Danil", "Kryshkovets", "d0nk", "donk", "2007-01-25", "RU", EsportsRegion.CIS, 2023, "org_spirit_cis", PlayerRole.EntryFragger, PlayerRole.Rifler, 97f, 99f, 1.18f),
                P("ply_j1mp", "Jimi", "Salo", "J1mp", "Jimpphat", "2006-09-09", "FI", EsportsRegion.Europe, 2023, "org_mousesport_eu", PlayerRole.Lurker, PlayerRole.Support, 89f, 94f, 1.18f),
                P("ply_zont1x", "Myroslav", "Plakhotia", "zont1x", "zont1x", "2005-07-20", "UA", EsportsRegion.CIS, 2023, "org_spirit_cis", PlayerRole.Lurker, PlayerRole.Support, 88f, 92f, 1.18f),
                P("ply_wicadia", "Ali", "Haydar Yalcin", "Wicadia", "Wicadia", "2005-05-04", "TR", EsportsRegion.Europe, 2023, "org_eternal_tr", PlayerRole.EntryFragger, PlayerRole.Rifler, 87f, 92f, 1.18f),
                P("ply_jottaaa", "Samet", "Koklu", "jottAAA", "jottAAA", "2002-07-25", "TR", EsportsRegion.Europe, 2024, "org_eternal_tr", PlayerRole.Support, PlayerRole.Rifler, 84f, 88f, 1.15f),
                P("ply_snow_br", "Joao", "Vinicius", "snow", "snow", "2007-04-06", "BR", EsportsRegion.SouthAmerica, 2024, "org_pain_br", PlayerRole.Rifler, PlayerRole.EntryFragger, 84f, 91f, 1.18f),
                P("ply_lake_na", "Mason", "Sanderson", "Lake", "Lake", "2004-08-19", "US", EsportsRegion.NorthAmerica, 2024, "org_m80_na", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 89f, 1.18f),
                P("ply_swisher", "Michael", "Schmid", "Swisher", "Swisher", "2000-02-11", "US", EsportsRegion.NorthAmerica, 2023, "org_m80_na", PlayerRole.Rifler, PlayerRole.Support, 82f, 85f, 1.15f),
                P("ply_sl3nd", "Henrik", "Szabo", "sl3nd", "sl3nd", "2004-10-11", "HU", EsportsRegion.Europe, 2023, "org_gamer_legion", PlayerRole.AWPer, PlayerRole.Rifler, 84f, 89f, 1.18f),
                P("ply_pr_gl", "Oldrich", "Novy", "PR", "PR", "2007-07-15", "CZ", EsportsRegion.Europe, 2024, "org_gamer_legion", PlayerRole.Rifler, PlayerRole.EntryFragger, 83f, 90f, 1.18f),
                P("ply_tn1r", "Andrey", "Tatarinovich", "tN1R", "tN1R", "2001-02-19", "BY", EsportsRegion.CIS, 2023, "org_heroic_dk", PlayerRole.Rifler, PlayerRole.EntryFragger, 86f, 90f, 1.15f),
                P("ply_gr1ks", "Gleb", "Gazizov", "gr1ks", "gr1ks", "2005-06-14", "BY", EsportsRegion.CIS, 2024, "org_aurora_cis", PlayerRole.AWPer, PlayerRole.Rifler, 84f, 90f, 1.18f),
                P("ply_molodoy", "Danil", "Golubenko", "molodoy", "molodoy", "2005-01-10", "KZ", EsportsRegion.CIS, 2024, "org_furia_br", PlayerRole.AWPer, PlayerRole.Rifler, 86f, 92f, 1.18f),
                P("ply_kyousuke", "Maxim", "Lukin", "kyousuke", "kyousuke", "2008-01-30", "RU", EsportsRegion.CIS, 2025, "org_spirit_cis", PlayerRole.EntryFragger, PlayerRole.Rifler, 88f, 96f, 1.18f),
                P("ply_makazze", "Drin", "Shaqiri", "makazze", "makazze", "2007-02-14", "XK", EsportsRegion.Europe, 2025, "org_natus_nova", PlayerRole.EntryFragger, PlayerRole.Rifler, 84f, 91f, 1.18f),
                P("ply_zweih", "Ivan", "Gogin", "zweih", "zweih", "2007-09-19", "RU", EsportsRegion.CIS, 2025, "org_nemiga_cis", PlayerRole.Rifler, PlayerRole.Support, 84f, 91f, 1.18f),
                P("ply_xkacpersky", "Kacper", "Gabara", "xKacpersky", "xKacpersky", "2006-08-29", "PL", EsportsRegion.Europe, 2024, "org_ence_fi", PlayerRole.Rifler, PlayerRole.EntryFragger, 84f, 90f, 1.18f),
                P("ply_podi", "Paavo", "Heiskanen", "podi", "podi", "2004-07-06", "FI", EsportsRegion.Europe, 2024, "org_ence_fi", PlayerRole.AWPer, PlayerRole.Rifler, 83f, 88f, 1.18f),
                P("ply_jemkin", "Maksim", "Batorov", "Jemkin", "JamYoung", "2001-07-23", "CN", EsportsRegion.Asia, 2023, "org_tyloo_cn", PlayerRole.Rifler, PlayerRole.EntryFragger, 84f, 88f, 1.15f),
                P("ply_westmelon", "Zhe", "Niu", "Westmelon", "Westmelon", "2000-02-12", "CN", EsportsRegion.Asia, 2023, "org_lynn_cn", PlayerRole.IGL, PlayerRole.Rifler, 80f, 83f, 1.15f),
                P("ply_regali", "Iulian", "Harjau", "regali", "regali", "2002-09-10", "RO", EsportsRegion.Europe, 2023, "org_flyquest_au", PlayerRole.AWPer, PlayerRole.Rifler, 84f, 88f, 1.15f),
                P("ply_jba", "Josh", "Barutt", "JBa", "JBa", "2004-04-27", "US", EsportsRegion.NorthAmerica, 2024, "org_wildcard_na", PlayerRole.Rifler, PlayerRole.Lurker, 82f, 87f, 1.18f),
                P("ply_phzy", "Love", "Smidebrant", "phzy", "phzy", "2002-09-02", "SE", EsportsRegion.Europe, 2023, "org_wildcard_na", PlayerRole.AWPer, PlayerRole.Rifler, 83f, 87f, 1.15f),
                P("ply_nilo", "Linus", "Bergman", "nilo", "nilo", "2005-03-04", "SE", EsportsRegion.Europe, 2023, "org_nordic_ninjas", PlayerRole.Rifler, PlayerRole.EntryFragger, 84f, 90f, 1.18f),
                P("ply_r1nkle", "Artem", "Moroz", "r1nkle", "r1nkle", "2004-09-12", "UA", EsportsRegion.CIS, 2023, "org_nordic_ninjas", PlayerRole.AWPer, PlayerRole.Rifler, 85f, 90f, 1.18f),
                P("ply_sjuush", "Rasmus", "Beck", "sjuush", "sjuush", "1999-01-03", "DK", EsportsRegion.Europe, 2023, "org_nordic_ninjas", PlayerRole.Support, PlayerRole.Rifler, 85f, 87f, 1.18f),
                P("ply_mail09", "Liam", "Tugel", "MaiL09", "MaiL09", "2009-04-12", "SE", EsportsRegion.Europe, 2026, "", PlayerRole.Rifler, PlayerRole.AWPer, 82f, 93f, 1.20f)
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
