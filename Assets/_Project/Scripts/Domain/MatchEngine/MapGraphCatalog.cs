using System;
using System.Collections.Generic;

namespace CSManager.Domain.MatchEngine
{
    /// <summary>
    /// Provides canonical MapGraph definitions for all Counter-Strike maps across 2012..2026 eras.
    /// </summary>
    public static class MapGraphCatalog
    {
        private static readonly Dictionary<string, MapGraph> Maps = BuildCatalog();

        public static MapGraph GetMap(string mapId)
        {
            if (!string.IsNullOrEmpty(mapId) && Maps.TryGetValue(mapId, out MapGraph map))
            {
                return map;
            }
            return Maps["de_mirage"];
        }

        public static IReadOnlyCollection<string> GetAllMapIds() => Maps.Keys;

        private static Dictionary<string, MapGraph> BuildCatalog()
        {
            var dict = new Dictionary<string, MapGraph>(StringComparer.OrdinalIgnoreCase);

            dict["de_dust2"] = CreateStandardMap("de_dust2", "Dust II", 0.49f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.46f, 0.12f, 0.05f, 0.5f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.60f, 0.85f, 0.08f, 0.4f, "mid", "site_a", "site_b"),
                Z("mid", "Mid Doors", MapZoneKind.Mid, 0.46f, 0.52f, 0.02f, 0.9f, "t_spawn", "ct_spawn", "conn"),
                Z("app_a", "A Long / Cat", MapZoneKind.ApproachA, 0.78f, 0.35f, 0.04f, 0.7f, "t_spawn", "site_a", "conn"),
                Z("app_b", "B Tunnels", MapZoneKind.ApproachB, 0.20f, 0.38f, 0.03f, 0.3f, "t_spawn", "site_b", "mid"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.80f, 0.76f, 0.10f, 0.6f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.18f, 0.78f, 0.12f, 0.5f, "app_b", "ct_spawn", "mid"),
                Z("conn", "Short A", MapZoneKind.Connector, 0.62f, 0.62f, 0.06f, 0.5f, "mid", "app_a", "site_a"));

            dict["de_mirage"] = CreateStandardMap("de_mirage", "Mirage", 0.52f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.85f, 0.36f, 0.05f, 0.3f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.22f, 0.80f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Top Mid", MapZoneKind.Mid, 0.52f, 0.50f, 0.04f, 0.9f, "t_spawn", "conn", "app_b"),
                Z("app_a", "A Ramp / Palace", MapZoneKind.ApproachA, 0.58f, 0.76f, 0.05f, 0.5f, "t_spawn", "site_a", "conn"),
                Z("app_b", "B Apartments", MapZoneKind.ApproachB, 0.42f, 0.18f, 0.04f, 0.3f, "t_spawn", "site_b", "mid"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.38f, 0.80f, 0.10f, 0.6f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.18f, 0.24f, 0.11f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Connector / Window", MapZoneKind.Connector, 0.36f, 0.56f, 0.09f, 0.7f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_inferno"] = CreateStandardMap("de_inferno", "Inferno", 0.51f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.12f, 0.35f, 0.05f, 0.3f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.82f, 0.78f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Top Mid", MapZoneKind.Mid, 0.46f, 0.44f, 0.04f, 0.7f, "t_spawn", "app_a", "conn"),
                Z("app_a", "Apartments / Arch", MapZoneKind.ApproachA, 0.66f, 0.30f, 0.06f, 0.4f, "t_spawn", "mid", "site_a"),
                Z("app_b", "Banana", MapZoneKind.ApproachB, 0.38f, 0.68f, 0.05f, 0.7f, "t_spawn", "site_b", "conn"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.80f, 0.34f, 0.11f, 0.4f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.48f, 0.84f, 0.12f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Speedway / Arch", MapZoneKind.Connector, 0.64f, 0.62f, 0.07f, 0.6f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_nuke"] = CreateStandardMap("de_nuke", "Nuke", 0.56f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.16f, 0.52f, 0.04f, 0.4f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.84f, 0.48f, 0.08f, 0.4f, "site_a", "site_b", "conn"),
                Z("mid", "Outside", MapZoneKind.Mid, 0.52f, 0.82f, 0.03f, 0.9f, "t_spawn", "app_b", "conn"),
                Z("app_a", "Lobby / Squeaky", MapZoneKind.ApproachA, 0.42f, 0.46f, 0.05f, 0.3f, "t_spawn", "site_a", "conn"),
                Z("app_b", "Secret / Ramp", MapZoneKind.ApproachB, 0.62f, 0.22f, 0.06f, 0.5f, "t_spawn", "mid", "site_b"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.58f, 0.48f, 0.13f, 0.4f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site (Lower)", MapZoneKind.SiteB, 0.60f, 0.30f, 0.12f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Heaven / Vents", MapZoneKind.Connector, 0.70f, 0.56f, 0.10f, 0.6f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_train"] = CreateStandardMap("de_train", "Train", 0.55f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.15f, 0.25f, 0.04f, 0.4f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.85f, 0.75f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Ivy", MapZoneKind.Mid, 0.55f, 0.24f, 0.05f, 0.8f, "t_spawn", "site_a", "conn"),
                Z("app_a", "T Main / Popdog", MapZoneKind.ApproachA, 0.42f, 0.46f, 0.05f, 0.7f, "t_spawn", "site_a", "conn"),
                Z("app_b", "B Halls", MapZoneKind.ApproachB, 0.36f, 0.72f, 0.05f, 0.5f, "t_spawn", "site_b"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.64f, 0.46f, 0.11f, 0.9f, "app_a", "mid", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.62f, 0.76f, 0.12f, 0.7f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Z Connector", MapZoneKind.Connector, 0.68f, 0.62f, 0.08f, 0.7f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_overpass"] = CreateStandardMap("de_overpass", "Overpass", 0.54f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.46f, 0.14f, 0.05f, 0.4f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.48f, 0.86f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Fountain / Playground", MapZoneKind.Mid, 0.32f, 0.46f, 0.04f, 0.7f, "t_spawn", "app_a", "conn"),
                Z("app_a", "Long / Bathrooms", MapZoneKind.ApproachA, 0.26f, 0.68f, 0.06f, 0.8f, "t_spawn", "mid", "site_a"),
                Z("app_b", "Monster / Short B", MapZoneKind.ApproachB, 0.74f, 0.46f, 0.04f, 0.4f, "t_spawn", "site_b", "conn"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.40f, 0.82f, 0.11f, 0.6f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.72f, 0.72f, 0.12f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Connector", MapZoneKind.Connector, 0.54f, 0.54f, 0.07f, 0.5f, "mid", "app_b", "site_a", "site_b"));

            dict["de_cobblestone"] = CreateStandardMap("de_cobblestone", "Cobblestone", 0.49f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.14f, 0.22f, 0.05f, 0.4f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.82f, 0.80f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Courtyard / Mid", MapZoneKind.Mid, 0.44f, 0.46f, 0.05f, 0.7f, "t_spawn", "app_a", "conn"),
                Z("app_a", "A Long / Balcony", MapZoneKind.ApproachA, 0.68f, 0.28f, 0.06f, 0.8f, "t_spawn", "mid", "site_a"),
                Z("app_b", "Drop / B Plat", MapZoneKind.ApproachB, 0.30f, 0.72f, 0.05f, 0.4f, "t_spawn", "site_b", "conn"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.84f, 0.44f, 0.10f, 0.6f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.48f, 0.84f, 0.12f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Rock / Statue", MapZoneKind.Connector, 0.62f, 0.62f, 0.07f, 0.5f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_cache"] = CreateStandardMap("de_cache", "Cache", 0.51f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.14f, 0.50f, 0.05f, 0.4f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.88f, 0.50f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Mid Garage", MapZoneKind.Mid, 0.48f, 0.50f, 0.04f, 0.8f, "t_spawn", "conn", "app_a", "app_b"),
                Z("app_a", "A Main / Squeaky", MapZoneKind.ApproachA, 0.44f, 0.80f, 0.05f, 0.6f, "t_spawn", "mid", "site_a"),
                Z("app_b", "B Main / Checkers", MapZoneKind.ApproachB, 0.44f, 0.20f, 0.06f, 0.4f, "t_spawn", "mid", "site_b"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.74f, 0.78f, 0.11f, 0.5f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.74f, 0.22f, 0.12f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Highway / Vents", MapZoneKind.Connector, 0.66f, 0.50f, 0.07f, 0.6f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_vertigo"] = CreateStandardMap("de_vertigo", "Vertigo", 0.50f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.20f, 0.18f, 0.05f, 0.3f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.56f, 0.86f, 0.08f, 0.4f, "site_a", "site_b", "conn"),
                Z("mid", "Mid Boost", MapZoneKind.Mid, 0.48f, 0.56f, 0.04f, 0.6f, "t_spawn", "conn", "app_b"),
                Z("app_a", "A Ramp", MapZoneKind.ApproachA, 0.74f, 0.32f, 0.05f, 0.5f, "t_spawn", "site_a", "conn"),
                Z("app_b", "B Stairs", MapZoneKind.ApproachB, 0.20f, 0.60f, 0.04f, 0.4f, "t_spawn", "mid", "site_b"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.76f, 0.70f, 0.11f, 0.5f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.26f, 0.80f, 0.10f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Elevator / Heaven", MapZoneKind.Connector, 0.54f, 0.68f, 0.07f, 0.5f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_ancient"] = CreateStandardMap("de_ancient", "Ancient", 0.52f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.50f, 0.14f, 0.05f, 0.3f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.52f, 0.86f, 0.08f, 0.5f, "site_a", "site_b", "conn"),
                Z("mid", "Mid / Red Room", MapZoneKind.Mid, 0.50f, 0.50f, 0.04f, 0.8f, "t_spawn", "conn", "app_a", "app_b"),
                Z("app_a", "A Main", MapZoneKind.ApproachA, 0.22f, 0.44f, 0.06f, 0.5f, "t_spawn", "mid", "site_a"),
                Z("app_b", "B Ramp / Cave", MapZoneKind.ApproachB, 0.78f, 0.42f, 0.05f, 0.4f, "t_spawn", "mid", "site_b"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.24f, 0.76f, 0.11f, 0.5f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.78f, 0.72f, 0.12f, 0.4f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Donut / Temple", MapZoneKind.Connector, 0.38f, 0.66f, 0.08f, 0.6f, "mid", "site_a", "site_b", "ct_spawn"));

            dict["de_anubis"] = CreateStandardMap("de_anubis", "Anubis", 0.47f,
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.48f, 0.12f, 0.05f, 0.4f, "mid", "app_a", "app_b"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.52f, 0.88f, 0.08f, 0.4f, "site_a", "site_b", "conn"),
                Z("mid", "Mid Bridge", MapZoneKind.Mid, 0.50f, 0.48f, 0.03f, 0.8f, "t_spawn", "conn", "app_b"),
                Z("app_a", "A Main / Boat", MapZoneKind.ApproachA, 0.78f, 0.44f, 0.05f, 0.6f, "t_spawn", "site_a", "conn"),
                Z("app_b", "B Main / Canal", MapZoneKind.ApproachB, 0.24f, 0.42f, 0.04f, 0.5f, "t_spawn", "mid", "site_b"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.76f, 0.78f, 0.10f, 0.5f, "app_a", "ct_spawn", "conn"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.22f, 0.74f, 0.11f, 0.5f, "app_b", "ct_spawn", "conn"),
                Z("conn", "Connector / Palace", MapZoneKind.Connector, 0.38f, 0.60f, 0.07f, 0.6f, "mid", "app_a", "site_a", "site_b"));

            return dict;
        }

        private static MapGraph CreateStandardMap(string id, string displayName, float ctBias, params MapZoneNode[] nodes)
        {
            return new MapGraph
            {
                MapId = id,
                DisplayName = displayName,
                CtBias = ctBias,
                Zones = new List<MapZoneNode>(nodes)
            };
        }

        private static MapGraph CloneWithRename(MapGraph template, string id, string displayName, float ctBias)
        {
            var zones = new List<MapZoneNode>(template.Zones.Count);
            for (int i = 0; i < template.Zones.Count; i++)
            {
                MapZoneNode src = template.Zones[i];
                zones.Add(new MapZoneNode
                {
                    Id = src.Id,
                    DisplayName = src.DisplayName,
                    Kind = src.Kind,
                    X = src.X,
                    Y = src.Y,
                    CoverBonus = src.CoverBonus,
                    SniperSightlineWeight = src.SniperSightlineWeight,
                    ConnectedZoneIds = new List<string>(src.ConnectedZoneIds)
                });
            }

            return new MapGraph
            {
                MapId = id,
                DisplayName = displayName,
                CtBias = ctBias,
                Zones = zones
            };
        }

        private static MapZoneNode Z(
            string id,
            string name,
            MapZoneKind kind,
            float x,
            float y,
            float cover,
            float sniperWeight,
            params string[] links)
        {
            return new MapZoneNode
            {
                Id = id,
                DisplayName = name,
                Kind = kind,
                X = x,
                Y = y,
                CoverBonus = cover,
                SniperSightlineWeight = sniperWeight,
                ConnectedZoneIds = new List<string>(links)
            };
        }
    }
}
