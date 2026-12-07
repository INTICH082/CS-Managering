using System;
using System.Collections.Generic;

namespace CSManager.Domain.MatchEngine
{
    /// <summary>
    /// Provides canonical CS2 MapGraph definitions with authentic floorplan architecture,
    /// multi-level relief (depressions/pits/water/tunnels &amp; elevated platforms/heaven/catwalks),
    /// stairs/ramps/drops, solid cover props, and connected tactical callout waypoints.
    /// </summary>
    public static partial class MapGraphCatalog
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
            AddCoreCs2Maps(dict);
            AddClassicMaps(dict);
            return dict;
        }

        private static MapGraph CreateMap(
            string id,
            string displayName,
            float ctBias,
            List<MapFloorShape> floors,
            List<MapRampShape> ramps,
            List<MapPropShape> props,
            params MapZoneNode[] nodes)
        {
            var graph = new MapGraph
            {
                MapId = id,
                DisplayName = displayName,
                CtBias = ctBias,
                Floors = floors ?? new List<MapFloorShape>(),
                Ramps = ramps ?? new List<MapRampShape>(),
                Props = props ?? new List<MapPropShape>(),
                Zones = new List<MapZoneNode>(nodes)
            };

            // Guarantee undirected reciprocal links so BFS pathfinding is symmetric and complete
            for (int i = 0; i < graph.Zones.Count; i++)
            {
                MapZoneNode a = graph.Zones[i];
                for (int c = 0; c < a.ConnectedZoneIds.Count; c++)
                {
                    MapZoneNode b = graph.FindZone(a.ConnectedZoneIds[c]);
                    if (b != null && b.Id != a.Id && !b.ConnectedZoneIds.Contains(a.Id))
                    {
                        b.ConnectedZoneIds.Add(a.Id);
                    }
                }
            }

            return graph;
        }

        private static MapZoneNode Z(
            string id,
            string name,
            MapZoneKind kind,
            float x,
            float y,
            float elevation,
            float cover,
            float sniperWeight,
            params string[] links)
        {
            return new MapZoneNode
            {
                Id = id,
                DisplayName = name,
                Kind = kind,
                X = Clamp01(x),
                Y = Clamp01(y),
                Elevation = elevation,
                CoverBonus = cover,
                SniperSightlineWeight = sniperWeight,
                ConnectedZoneIds = new List<string>(links)
            };
        }

        private static MapFloorShape Floor(float x, float y, float w, float h, float elev = 0f, MapFloorKind kind = MapFloorKind.Playable, float angleDeg = 0f, string tag = null)
        {
            return new MapFloorShape
            {
                X = x,
                Y = y,
                W = w,
                H = h,
                Elevation = elev,
                Kind = kind,
                AngleDeg = angleDeg,
                Tag = tag
            };
        }

        private static MapFloorShape Depressed(float x, float y, float w, float h, float elev = -0.55f, float angleDeg = 0f, string tag = null)
            => Floor(x, y, w, h, elev, MapFloorKind.Depressed, angleDeg, tag);

        private static MapFloorShape Water(float x, float y, float w, float h, float elev = -0.80f, float angleDeg = 0f, string tag = null)
            => Floor(x, y, w, h, elev, MapFloorKind.Water, angleDeg, tag);

        private static MapFloorShape Elevated(float x, float y, float w, float h, float elev = 0.65f, float angleDeg = 0f, string tag = null)
            => Floor(x, y, w, h, elev, MapFloorKind.Elevated, angleDeg, tag);

        private static MapFloorShape Underpass(float x, float y, float w, float h, float elev = -0.75f, float angleDeg = 0f, string tag = null)
            => Floor(x, y, w, h, elev, MapFloorKind.Underpass, angleDeg, tag);

        private static MapFloorShape SiteAFloor(float x, float y, float w, float h, float elev = 0.15f)
            => Floor(x, y, w, h, elev, MapFloorKind.BombsiteA, 0f, "A");

        private static MapFloorShape SiteBFloor(float x, float y, float w, float h, float elev = 0.15f)
            => Floor(x, y, w, h, elev, MapFloorKind.BombsiteB, 0f, "B");

        private static MapFloorShape TSpawnFloor(float x, float y, float w, float h, float elev = 0f)
            => Floor(x, y, w, h, elev, MapFloorKind.SpawnT, 0f, "T");

        private static MapFloorShape CtSpawnFloor(float x, float y, float w, float h, float elev = 0f)
            => Floor(x, y, w, h, elev, MapFloorKind.SpawnCT, 0f, "CT");

        private static MapRampShape Ramp(float x1, float y1, float x2, float y2, float width, float e1, float e2, MapRampKind kind)
        {
            return new MapRampShape
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Width = width,
                ElevationStart = e1,
                ElevationEnd = e2,
                Kind = kind
            };
        }

        private static MapPropShape Prop(float x, float y, float w, float h, MapPropKind kind, float height = 0.5f, float baseElev = 0f, float angleDeg = 0f)
        {
            return new MapPropShape
            {
                X = x,
                Y = y,
                W = w,
                H = h,
                Kind = kind,
                Height = height,
                BaseElevation = baseElev,
                AngleDeg = angleDeg
            };
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
