using System.Collections.Generic;
using CSManager.Domain.Common;

namespace CSManager.Domain.Competitions
{
    public sealed class TournamentBlueprint
    {
        public string Id { get; set; }
        public string NamePattern { get; set; }
        public string Organizer { get; set; }
        public string InspiredBy { get; set; }
        public TournamentTier Tier { get; set; }
        public TournamentFormat Format { get; set; }
        public int MaxTeams { get; set; }
        public double BasePrizePool2025 { get; set; }
        public int PreferredMonth { get; set; } // 0 = any month
    }

    /// <summary>
    /// Curated catalog of iconic Counter-Strike tournaments across all 7 tiers and 5 formats.
    /// </summary>
    public static class TournamentCatalog
    {
        private static readonly string[] MajorCities =
        {
            "Katowice", "Cologne", "Stockholm", "Antwerp", "Rio de Janeiro",
            "Paris", "Copenhagen", "Shanghai", "Austin", "Budapest", "Krakow", "Boston"
        };

        public static string PickMajorCity(int year, int month)
        {
            int idx = (year * 12 + month) % MajorCities.Length;
            if (idx < 0) idx += MajorCities.Length;
            return MajorCities[idx];
        }

        public static IReadOnlyList<TournamentBlueprint> GetAllBlueprints()
        {
            return new[]
            {
                // Local & Regional Cups (Tier 3 / Amateur entry)
                B("bp_local_weekend", "{REGION} Weekend Clash #{M}", "Faceit Circuit", "ESL Open / ESEA Cash Cup", TournamentTier.LocalCup, TournamentFormat.SingleElimination, 8, 12_000, 0),
                B("bp_regional_open", "{REGION} Open Cup #{M}", "Regional Ops", "CCT / ESL Challenger Qualifier", TournamentTier.RegionalCup, TournamentFormat.SingleElimination, 8, 25_000, 0),
                B("bp_regional_series", "{REGION} Regional Masters S{S}", "Regional Ops", "DreamHack Open Regional", TournamentTier.RegionalCup, TournamentFormat.DoubleElimination, 8, 45_000, 0),

                // Online Leagues (Tier 2 / Tier 3)
                B("bp_cct_league", "Challenger Online Series #{M}", "Apex League Ops", "CCT Online Finals", TournamentTier.OnlineLeague, TournamentFormat.GroupsAndPlayoffs, 8, 100_000, 0),
                B("bp_elisa_league", "Nordic Online League S{S}", "Elisa Esports", "Elisa Invitational", TournamentTier.OnlineLeague, TournamentFormat.RoundRobin, 6, 75_000, 0),
                B("bp_pinnacle_cup", "Pinnacle Contenders Cup #{M}", "Pinnacle Global", "Pinnacle Cup / BetBoom Playlist", TournamentTier.OnlineLeague, TournamentFormat.SwissSystem, 16, 120_000, 0),

                // LAN Events (A-Tier)
                B("bp_starseries", "StarSeries LAN {CITY} {Y}", "StarLadder", "StarLadder StarSeries", TournamentTier.LanEvent, TournamentFormat.GroupsAndPlayoffs, 8, 300_000, 0),
                B("bp_dacha", "Dacha Masters {Y}", "FISSURE", "BetBoom Dacha", TournamentTier.LanEvent, TournamentFormat.DoubleElimination, 8, 250_000, 0),
                B("bp_yalla", "Compass LAN {Y}", "YaLLa Esports", "YaLLa Compass", TournamentTier.LanEvent, TournamentFormat.RoundRobin, 6, 400_000, 0),
                B("bp_thunderpick", "Thunderpick World Finals {Y}", "Thunderpick", "Thunderpick World Championship", TournamentTier.LanEvent, TournamentFormat.SingleElimination, 8, 500_000, 0),
                B("bp_iem_dallas", "Masters Dallas {Y}", "ESL Circuit", "IEM Dallas", TournamentTier.LanEvent, TournamentFormat.DoubleElimination, 8, 250_000, 5),
                B("bp_iem_chengdu", "Masters Chengdu {Y}", "ESL Circuit", "IEM Chengdu", TournamentTier.LanEvent, TournamentFormat.GroupsAndPlayoffs, 8, 250_000, 4),

                // International Championships (S-Tier)
                B("bp_katowice", "Cathedral Masters Katowice {Y}", "ESL Circuit", "IEM Katowice", TournamentTier.InternationalChampionship, TournamentFormat.GroupsAndPlayoffs, 16, 1_000_000, 2),
                B("bp_cologne", "Cathedral Masters Cologne {Y}", "ESL Circuit", "IEM Cologne", TournamentTier.InternationalChampionship, TournamentFormat.GroupsAndPlayoffs, 16, 1_000_000, 8),
                B("bp_epl", "Global Pro League S{S}", "ESL Circuit", "ESL Pro League", TournamentTier.InternationalChampionship, TournamentFormat.GroupsAndPlayoffs, 16, 850_000, 3),
                B("bp_blast_final", "Pulse Premier World Final {Y}", "Pulse Premier", "BLAST Premier World Final", TournamentTier.InternationalChampionship, TournamentFormat.DoubleElimination, 8, 1_000_000, 11),
                B("bp_pgl_arena", "PGL Arena Bucharest {Y}", "PGL", "PGL Bucharest / Astana", TournamentTier.InternationalChampionship, TournamentFormat.SwissSystem, 16, 625_000, 4),
                B("bp_ewc", "World Esports Cup Riyadh {Y}", "EWC Foundation", "Esports World Cup", TournamentTier.InternationalChampionship, TournamentFormat.SingleElimination, 16, 1_250_000, 7),

                // Majors & Qualifiers (post-2013)
                B("bp_major", "{CITY} Major Championship {Y}", "Valve Major Circuit", "Valve Major Championship", TournamentTier.Major, TournamentFormat.SwissSystem, 16, 1_250_000, 0),
                B("bp_rmr", "{REGION} Major Qualifier", "Valve Major Circuit", "RMR / Major Regional Qualifier", TournamentTier.Qualifier, TournamentFormat.DoubleElimination, 8, 35_000, 0)
            };
        }

        private static TournamentBlueprint B(
            string id,
            string namePattern,
            string organizer,
            string inspiredBy,
            TournamentTier tier,
            TournamentFormat format,
            int maxTeams,
            double prize2025,
            int preferredMonth)
        {
            return new TournamentBlueprint
            {
                Id = id,
                NamePattern = namePattern,
                Organizer = organizer,
                InspiredBy = inspiredBy,
                Tier = tier,
                Format = format,
                MaxTeams = maxTeams,
                BasePrizePool2025 = prize2025,
                PreferredMonth = preferredMonth
            };
        }
    }
}
