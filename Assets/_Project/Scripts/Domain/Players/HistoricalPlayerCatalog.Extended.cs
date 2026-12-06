using System.Collections.Generic;
using CSManager.Domain.Common;

namespace CSManager.Domain.Players
{
    public static partial class HistoricalPlayerCatalog
    {
        private static void AddExtendedPlayers(List<HistoricalPlayerTemplate> list)
        {
            list.AddRange(new[]
            {
                // ==================== ADDITIONAL ICONIC HLTV / LIQUIPEDIA PROS (2012-2026) ====================
                P("ply_ext_sense", "Asbjorn", "Mikkelsen", "sense", "sense", "2004-06-14", "NO", EsportsRegion.Europe, 2022, "", PlayerRole.IGL, PlayerRole.Support, 78f, 84f, 1.15f),
                P("ply_ext_miGHTYMAX", "Max", "Heath", "MiGHTYMAX", "MiGHTYMAX", "1997-04-11", "GB", EsportsRegion.Europe, 2018, "", PlayerRole.IGL, PlayerRole.Support, 78f, 80f, 1.15f),
                P("ply_ext_dav1g", "David", "Granado Bermudo", "dav1g", "dav1g", "2001-01-12", "ES", EsportsRegion.Europe, 2020, "", PlayerRole.Support, PlayerRole.Rifler, 78f, 81f, 1.12f),
                P("ply_ext_adamS", "Adam", "Marian", "adamS", "adamS", "2003-07-04", "RO", EsportsRegion.Europe, 2022, "", PlayerRole.Rifler, PlayerRole.EntryFragger, 79f, 85f, 1.15f),
                P("ply_ext_altekz", "Alexander", "Givskov", "Altekz", "Altekz", "2003-04-06", "DK", EsportsRegion.Europe, 2022, "org_astral_union", PlayerRole.Rifler, PlayerRole.EntryFragger, 80f, 86f, 1.15f),
                P("ply_ext_freddieb", "Fredrik", "Buo", "freddieb", "freddieb", "1994-11-28", "SE", EsportsRegion.Europe, 2016, "org_godsent_se", PlayerRole.IGL, PlayerRole.Support, 78f, 79f, 1.08f),
                P("ply_ext_fxy0", "Joey", "Schlosser", "fxy0", "fxy0", "1994-06-21", "FR", EsportsRegion.Europe, 2013, "org_epsilon_fr", PlayerRole.AWPer, PlayerRole.Rifler, 82f, 83f, 0.90f),
                P("ply_ext_kressy", "Tobias", "Seifert", "kressy", "kressy", "1996-06-15", "DE", EsportsRegion.Europe, 2016, "org_sprout_de", PlayerRole.EntryFragger, PlayerRole.Rifler, 79f, 80f, 1.08f),
                P("ply_ext_sensei", "Dmytro", "Shvorak", "SENSEi", "SENSEi", "1999-07-23", "UA", EsportsRegion.CIS, 2018, "", PlayerRole.AWPer, PlayerRole.Rifler, 80f, 82f, 1.10f),
                P("ply_ext_smike", "Sergey", "Sklyarenko", "smike", "smike", "1996-11-28", "UA", EsportsRegion.CIS, 2015, "", PlayerRole.AWPer, PlayerRole.Rifler, 78f, 79f, 1.05f),
                P("ply_ext_kvem", "Vladislav", "Kovalev", "Kvem", "Kvem", "2005-06-14", "UA", EsportsRegion.CIS, 2023, "org_passion_ua", PlayerRole.Rifler, PlayerRole.EntryFragger, 80f, 87f, 1.18f),
                P("ply_ext_roman_pt", "Roman", "Kovalenko", "roman", "roman (PT)", "1992-08-19", "PT", EsportsRegion.Europe, 2014, "org_saw_pt", PlayerRole.Support, PlayerRole.Rifler, 81f, 82f, 1.25f),
                P("ply_ext_adreN_na", "Eric", "Hoag", "adreN", "adreN (NA)", "1990-02-27", "US", EsportsRegion.NorthAmerica, 2012, "org_liquid_stream", PlayerRole.IGL, PlayerRole.AWPer, 80f, 81f, 1.05f),
                P("ply_ext_fns", "Pujan", "Mehta", "FNS", "FNS", "1992-03-09", "CA", EsportsRegion.NorthAmerica, 2013, "org_clg_na", PlayerRole.IGL, PlayerRole.Support, 79f, 80f, 1.10f),
                P("ply_ext_ptr", "Peter", "Gurney", "ptr", "ptr", "1990-05-12", "US", EsportsRegion.NorthAmerica, 2014, "org_clg_na", PlayerRole.AWPer, PlayerRole.IGL, 78f, 79f, 1.05f),
                P("ply_ext_yay", "Jaccob", "Whiteaker", "yay", "yay", "1998-09-09", "US", EsportsRegion.NorthAmerica, 2017, "org_complex_gaming", PlayerRole.Rifler, PlayerRole.AWPer, 81f, 83f, 1.05f),
                P("ply_ext_maluk3", "Pedro", "Campos", "Maluk3", "Maluk3", "1992-07-04", "BR", EsportsRegion.SouthAmerica, 2015, "", PlayerRole.IGL, PlayerRole.AWPer, 78f, 79f, 1.12f),
                P("ply_ext_xiaosage", "Jing", "Zhi", "xiaosaGe", "xiaosaGe", "1999-11-11", "CN", EsportsRegion.Asia, 2018, "org_lynn_cn", PlayerRole.Rifler, PlayerRole.Support, 78f, 81f, 1.12f),
                P("ply_ext_erkast", "Tengis", "Erdene", "erkaSt", "erkaSt", "1995-07-17", "MN", EsportsRegion.Asia, 2016, "org_renegades_au", PlayerRole.Support, PlayerRole.Rifler, 79f, 80f, 1.10f),
                P("ply_ext_nin9", "Bilguun", "Bayarsaikhan", "nin9", "nin9", "1997-05-03", "MN", EsportsRegion.Asia, 2017, "", PlayerRole.AWPer, PlayerRole.Rifler, 78f, 80f, 1.10f),
                P("ply_ext_cool4st", "Garid", "Bat-Erdene", "cool4st", "cool4st", "2003-08-29", "MN", EsportsRegion.Asia, 2022, "", PlayerRole.Rifler, PlayerRole.EntryFragger, 78f, 84f, 1.15f),
                P("ply_ext_fury5k", "Davaasuren", "Ganbaatar", "fury5k", "fury5k", "2002-12-03", "MN", EsportsRegion.Asia, 2021, "", PlayerRole.Rifler, PlayerRole.Support, 78f, 83f, 1.15f)
            });
        }
    }
}
