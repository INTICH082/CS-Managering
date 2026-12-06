using System.Collections.Generic;
using CSManager.Domain.Common;

namespace CSManager.Domain.Staff
{
    public sealed class HistoricalStaffTemplate
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string InspiredBy { get; set; }
        public string Nationality { get; set; }
        public EsportsRegion Region { get; set; }
        public int Age { get; set; }
        public StaffRole Role { get; set; }
        public float Skill { get; set; }
        public int ExperienceYears { get; set; }
        public string Specialization { get; set; }
        public string PreferredOrgId { get; set; }
    }

    /// <summary>
    /// Curated database of recognizable esports coaches, analysts, scouts, managers,
    /// sports psychologists, PR directors, and performance coaches across all 8 StaffRoles.
    /// </summary>
    public static class HistoricalStaffCatalog
    {
        public static IReadOnlyList<HistoricalStaffTemplate> GetAllTemplates()
        {
            return new[]
            {
                // Head Coaches (18)
                S("stf_zonic", "Danny \"z0nic\" Sorensen", "zonic", "DK", EsportsRegion.Europe, 38, StaffRole.HeadCoach, 93f, 13, "Major Championship Systems", "org_falcons_sa"),
                S("stf_b1ad3", "Andrey \"B1ad3X\" Gorodenskiy", "B1ad3", "UA", EsportsRegion.CIS, 38, StaffRole.HeadCoach, 95f, 15, "Structured Macro & Youth", "org_natus_nova"),
                S("stf_xtqzzz", "Remy \"XTQZZ\" Quoniam", "XTQZZZ", "FR", EsportsRegion.Europe, 36, StaffRole.HeadCoach, 88f, 10, "Superstar Synergy", "org_nova_vitality"),
                S("stf_hally", "Sergey \"h4lly\" Shavaev", "hally", "RU", EsportsRegion.CIS, 31, StaffRole.HeadCoach, 90f, 8, "AggressiveCIS Meta", "org_spirit_cis"),
                S("stf_sycrone", "Dennis \"sycr0ne\" Nielsen", "sycrone", "DK", EsportsRegion.Europe, 29, StaffRole.HeadCoach, 89f, 7, "Academy Integration", "org_mousesport_eu"),
                S("stf_taz_coach", "Wiktor \"TaZ\" Wojtas", "TaZ (Coach)", "PL", EsportsRegion.Europe, 38, StaffRole.HeadCoach, 85f, 6, "LAN Composure", "org_g2_samurai"),
                S("stf_ashhh", "Ashley \"ashhh\" Battye", "ashhh", "GB", EsportsRegion.Europe, 34, StaffRole.HeadCoach, 88f, 8, "Moneyball Scouting & Prep", "org_gamer_legion"),
                S("stf_saw_coach", "Eetu \"sAw\" Saha", "sAw", "FI", EsportsRegion.Europe, 32, StaffRole.HeadCoach, 87f, 7, "Tactical Discipline", "org_heroic_dk"),
                S("stf_groove", "Konstantin \"groove\" Pikiner", "groove", "RU", EsportsRegion.CIS, 39, StaffRole.HeadCoach, 85f, 14, "Structured Utility", ""),
                S("stf_kuben", "Jakub \"kuben\" Gurczynski", "kuben", "PL", EsportsRegion.Europe, 36, StaffRole.HeadCoach, 84f, 11, "Veteran Leadership", ""),
                S("stf_robban", "Robert \"RobbaN\" Dahlstrom", "RobbaN", "SE", EsportsRegion.Europe, 40, StaffRole.HeadCoach, 86f, 12, "Star Lineup Management", ""),
                S("stf_zews", "Wilton \"zews\" Prado", "zews", "BR", EsportsRegion.SouthAmerica, 37, StaffRole.HeadCoach, 85f, 11, "Championship Motivation", ""),
                S("stf_guerri", "Nicholas \"guerri\" Nogueira", "guerri", "BR", EsportsRegion.SouthAmerica, 34, StaffRole.HeadCoach, 84f, 8, "Aggressive Protocols", "org_furia_br"),
                S("stf_adren_na", "Eric \"adreN\" Hoag", "adreN (NA)", "US", EsportsRegion.NorthAmerica, 34, StaffRole.HeadCoach, 85f, 9, "NA Tactical Defaults", ""),
                S("stf_daps", "Damian \"daps\" Steele", "daps", "CA", EsportsRegion.NorthAmerica, 31, StaffRole.HeadCoach, 83f, 8, "Roster Rebuilding", ""),
                S("stf_maaraa", "Erdenedalai \"maaRaa\" Bayanbat", "maaRaa", "MN", EsportsRegion.Asia, 33, StaffRole.HeadCoach, 87f, 7, "Asian Speed & Discipline", "org_mongolz_mn"),
                S("stf_mithr", "Torbjorn \"mithR\" Nyborg", "mithR", "DK", EsportsRegion.Europe, 35, StaffRole.HeadCoach, 83f, 9, "Regional Development", "org_liquid_stream"),
                S("stf_xizt_coach", "Richard \"Xizt\" Landqvist", "Xizt (Coach)", "SE", EsportsRegion.Europe, 33, StaffRole.HeadCoach, 84f, 6, "Nordic Mid-Round Calls", "org_nordic_ninjas"),

                // Assistant Coaches (6)
                S("stf_neo_ac", "Filip \"NEO\" Kubski", "NEO (Coach)", "PL", EsportsRegion.Europe, 37, StaffRole.AssistantCoach, 86f, 6, "Clutch & Mid-Round Review", "org_faze_clan"),
                S("stf_swani", "Jan \"Swani\" Muller", "Swani", "DE", EsportsRegion.Europe, 29, StaffRole.AssistantCoach, 84f, 7, "Prep & Anti-Strat Support", ""),
                S("stf_tizian_ac", "Tizian \"tiziaN\" Feldbusch", "tiziaN", "DE", EsportsRegion.Europe, 28, StaffRole.AssistantCoach, 80f, 5, "Support Utility & Spacing", "org_big_berlin"),
                S("stf_peacemaker", "Luis \"peacemaker\" Tadeu", "peacemaker", "BR", EsportsRegion.SouthAmerica, 36, StaffRole.AssistantCoach, 81f, 10, "Practice Structure", ""),
                S("stf_flashie", "Viktor \"flashie\" Tamas Bea", "flashie", "HU", EsportsRegion.Europe, 30, StaffRole.AssistantCoach, 82f, 6, "Tactical Drills & Veto", "org_natus_nova"),
                S("stf_maikelele_ac", "Mikail \"Maikelele\" Bill", "Maikelele", "SE", EsportsRegion.Europe, 33, StaffRole.AssistantCoach, 77f, 5, "AWP Mechanics Coaching", ""),

                // Analysts (7)
                S("stf_innershine", "Vyacheslav \"innersh1ne\" Britvin", "innersh1ne", "RU", EsportsRegion.CIS, 30, StaffRole.Analyst, 89f, 8, "Deep Opponent Demo Analysis", ""),
                S("stf_vendetta", "Halvor \"vENdetta\" Gulestol", "vENdetta", "NO", EsportsRegion.Europe, 34, StaffRole.Analyst, 85f, 9, "Map Pool & Economy Data", ""),
                S("stf_ynk", "Janko \"YNk\" Paunovic", "YNk", "RS", EsportsRegion.Europe, 32, StaffRole.Analyst, 84f, 8, "CT Setup Breakdown", ""),
                S("stf_pita", "Faruk \"pita\" Pita", "pita", "SE", EsportsRegion.Europe, 34, StaffRole.Analyst, 82f, 9, "Pistol & Anti-Eco Prep", ""),
                S("stf_pradiggg", "Sam \"pradigg\" Brooks", "Pradiggg", "US", EsportsRegion.NorthAmerica, 28, StaffRole.Analyst, 81f, 5, "Statistical Opponent Profiling", ""),
                S("stf_ner0", "Harry \"ner0\" Richards", "ner0", "GB", EsportsRegion.Europe, 27, StaffRole.Analyst, 86f, 5, "HLTV Rating & Role Metrics", ""),
                S("stf_tohka", "Pavel \"tohka\" Volkov", "Tohka", "RU", EsportsRegion.CIS, 26, StaffRole.Analyst, 80f, 4, "Utility Lineup Databases", ""),

                // Scouts (6)
                S("stf_overdrive", "Alexey \"OverDr1ve\" Birukov", "OverDrive", "RU", EsportsRegion.CIS, 35, StaffRole.Scout, 90f, 11, "CIS & EU Wonderkids", ""),
                S("stf_harumi", "Vladislav \"harumi\" Radvilovich", "harumi", "RU", EsportsRegion.CIS, 24, StaffRole.Scout, 83f, 5, "Tier-2/3 CIS & Academy Gems", ""),
                S("stf_nel", "Guillaume \"neL\" Canelo", "neL", "FR", EsportsRegion.Europe, 33, StaffRole.Scout, 86f, 9, "Western Europe Contracts", ""),
                S("stf_striker", "Milan \"Striker\" Svejda", "Striker", "CZ", EsportsRegion.Europe, 31, StaffRole.Scout, 85f, 8, "Global Tier-1/2 Prospects", ""),
                S("stf_dust_na", "Dustin \"dusT\" Mouret", "dusT", "US", EsportsRegion.NorthAmerica, 34, StaffRole.Scout, 80f, 8, "NA Collegiate & ECL Talent", ""),
                S("stf_ksc_br", "Bruno \"Chucky\" Silva", "South America Scout", "BR", EsportsRegion.SouthAmerica, 29, StaffRole.Scout, 84f, 6, "Brazilian FPL & Academy Pool", ""),

                // Managers (6)
                S("stf_peca", "Petar \"peca\" Markovic", "peca", "RS", EsportsRegion.Europe, 35, StaffRole.Manager, 89f, 10, "Buyouts & Roster Contracts", "org_g2_samurai"),
                S("stf_carn", "Patrik \"cArn\" Sattermon", "cArn", "SE", EsportsRegion.Europe, 39, StaffRole.Manager, 91f, 15, "Esports Operations & Sponsors", "org_fury_logic"),
                S("stf_jokasteve", "Steve \"jokasteve\" Perino", "jokasteve", "US", EsportsRegion.NorthAmerica, 37, StaffRole.Manager, 86f, 11, "International Travel & Visas", "org_liquid_stream"),
                S("stf_dead_br", "Ricardo \"dead\" Sinigaglia", "dead", "BR", EsportsRegion.SouthAmerica, 40, StaffRole.Manager, 84f, 12, "Roster Logistics & Deals", ""),
                S("stf_ugnius", "Ugnius \"ugnius\" Kairys", "Team Ops Director", "LT", EsportsRegion.Europe, 31, StaffRole.Manager, 82f, 7, "Bootcamps & Scheduling", ""),
                S("stf_cheshir", "Nikita \"Cheshir\" Chukalin", "Cheshir", "RU", EsportsRegion.CIS, 34, StaffRole.Manager, 90f, 9, "Academy Pipeline & Contracts", "org_spirit_cis"),

                // Psychologists (5)
                S("stf_mind", "Mia \"MindForge\" Lind", "Astralis Performance Staff", "DK", EsportsRegion.Europe, 34, StaffRole.Psychologist, 89f, 9, "Major Stage Pressure", "org_astral_union"),
                S("stf_troels", "Troels \"MindPeak\" Hansen", "Sports Psych EU", "DK", EsportsRegion.Europe, 37, StaffRole.Psychologist, 86f, 10, "Team Conflict Resolution", ""),
                S("stf_ursula", "Ursula \"CalmCore\" Korhonen", "Nordic Sports Psych", "FI", EsportsRegion.Europe, 35, StaffRole.Psychologist, 84f, 8, "Tilt Prevention & Reset", ""),
                S("stf_kris_psy", "Kristina \"Aura\" Ivanova", "CIS Sports Psych", "UA", EsportsRegion.CIS, 32, StaffRole.Psychologist, 83f, 7, "Confidence & Clutch Focus", ""),
                S("stf_rafael_psy", "Rafael \"MindSet\" Mendes", "SA Sports Psych", "BR", EsportsRegion.SouthAmerica, 36, StaffRole.Psychologist, 81f, 8, "Emotional Control on LAN", ""),

                // PR Managers (4)
                S("stf_banks_pr", "James \"Banks\" Banks", "BanKs", "GB", EsportsRegion.Europe, 35, StaffRole.PRManager, 88f, 11, "Broadcast & Media Relations", ""),
                S("stf_fiffy_pr", "Robin \"FiffPR\" Johansson", "Fifflaren Media", "SE", EsportsRegion.Europe, 37, StaffRole.PRManager, 83f, 9, "Sponsor Campaigns", ""),
                S("stf_pala_pr", "Pala \"Mantrousse\" Gilroy", "Pala", "GB", EsportsRegion.Europe, 33, StaffRole.PRManager, 85f, 9, "Viral Social Content", ""),
                S("stf_gaules_pr", "Lucas \"TriboPR\" Almeida", "BR Media Ops", "BR", EsportsRegion.SouthAmerica, 31, StaffRole.PRManager, 86f, 7, "Fanbase Activation", ""),

                // Performance Coaches (4)
                S("stf_kasper_perf", "Kasper \"Kinesis\" Jensen", "Performance Lab DK", "DK", EsportsRegion.Europe, 33, StaffRole.PerformanceCoach, 88f, 8, "Sleep, Nutrition & Ergonomics", "org_nova_vitality"),
                S("stf_niels_perf", "Niels \"VitalFlow\" Bakker", "EU Performance", "NL", EsportsRegion.Europe, 31, StaffRole.PerformanceCoach, 83f, 6, "Travel Jetlag Recovery", ""),
                S("stf_artem_perf", "Artem \"BioCore\" Sokolov", "CIS Performance", "RU", EsportsRegion.CIS, 30, StaffRole.PerformanceCoach, 84f, 6, "Reaction & Endurance", ""),
                S("stf_cole_perf", "Cole \"PeakForm\" Bennett", "NA Performance", "US", EsportsRegion.NorthAmerica, 34, StaffRole.PerformanceCoach, 82f, 7, "Bootcamp Fatigue Control", "")
            };
        }

        private static HistoricalStaffTemplate S(
            string id,
            string fullName,
            string inspiredBy,
            string nat,
            EsportsRegion region,
            int age,
            StaffRole role,
            float skill,
            int exp,
            string spec,
            string preferredOrgId)
        {
            return new HistoricalStaffTemplate
            {
                Id = id,
                FullName = fullName,
                InspiredBy = inspiredBy,
                Nationality = nat,
                Region = region,
                Age = age,
                Role = role,
                Skill = skill,
                ExperienceYears = exp,
                Specialization = spec,
                PreferredOrgId = preferredOrgId
            };
        }
    }
}
