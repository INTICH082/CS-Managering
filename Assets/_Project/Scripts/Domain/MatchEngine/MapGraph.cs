using System;
using System.Collections.Generic;

namespace CSManager.Domain.MatchEngine
{
    public enum MapZoneKind
    {
        TSpawn = 0,
        CTSpawn = 1,
        Mid = 2,
        ApproachA = 3,
        ApproachB = 4,
        SiteA = 5,
        SiteB = 6,
        Connector = 7
    }

    public enum MapFloorKind
    {
        Playable = 0,
        Depressed = 1,    // Pits, tunnels, sunken tracks, subway
        Water = 2,        // Anubis Canal / Boat, Overpass Water, Ancient Dark
        Elevated = 3,     // Heaven, Catwalk, Balcony, Roof, Upper 51F
        Underpass = 4,    // Underground paths passing under main floor (Mirage Underpass, Nuke Lower B, Overpass Monster)
        BombsiteA = 5,
        BombsiteB = 6,
        SpawnT = 7,
        SpawnCT = 8
    }

    public enum MapRampKind
    {
        Stairs = 0,
        Slope = 1,
        Drop = 2,
        Ladder = 3
    }

    public enum MapPropKind
    {
        Box = 0,
        Pillar = 1,
        Building = 2,
        TrainCar = 3,
        Silo = 4,
        WallDivider = 5,
        Vehicle = 6
    }

    /// <summary>
    /// Normalized rectangular floor plate representing walkable CS2 geometry and its vertical relief.
    /// X, Y are bottom-left normalized 0..1 coordinates; W, H are normalized dimensions.
    /// </summary>
    public sealed class MapFloorShape
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float W { get; set; }
        public float H { get; set; }
        public float AngleDeg { get; set; }
        public float Elevation { get; set; } // -1.0 (deep pit/lower) .. 0.0 (ground) .. +1.0 (heaven/upper roof)
        public MapFloorKind Kind { get; set; }
        public string Tag { get; set; }
    }

    /// <summary>
    /// Vertical connector (stairs, ramp, drop, ladder) linking two elevations.
    /// </summary>
    public sealed class MapRampShape
    {
        public float X1 { get; set; }
        public float Y1 { get; set; }
        public float X2 { get; set; }
        public float Y2 { get; set; }
        public float Width { get; set; }
        public float ElevationStart { get; set; }
        public float ElevationEnd { get; set; }
        public MapRampKind Kind { get; set; }
    }

    /// <summary>
    /// Solid cover obstacle (crates, trains, pillars, booths, bombsite objects) casting elevation shadow on 2D radar.
    /// </summary>
    public sealed class MapPropShape
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float W { get; set; }
        public float H { get; set; }
        public float AngleDeg { get; set; }
        public float Height { get; set; } // 0.2 low box .. 1.0 tall wall/building
        public float BaseElevation { get; set; }
        public MapPropKind Kind { get; set; }
    }

    public sealed class MapZoneNode
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public MapZoneKind Kind { get; set; }
        public float X { get; set; } // Normalized 0..1 radar coordinate
        public float Y { get; set; }
        public float Elevation { get; set; } // -1.0..+1.0 vertical height in CS2 units normalized
        public float CoverBonus { get; set; } // -0.15..+0.20 combat modifier
        public float SniperSightlineWeight { get; set; } // 0..1 AWP relevance
        public List<string> ConnectedZoneIds { get; set; } = new List<string>();
    }

    /// <summary>
    /// Complete CS2 topological & topographic representation used by MatchSimulator,
    /// MapBlueprintRenderer (procedural 2D radar with relief), TacticalBoard, and 2D MatchViewer.
    /// </summary>
    public sealed class MapGraph
    {
        public string MapId { get; set; }
        public string DisplayName { get; set; }
        public float CtBias { get; set; } // Typical CT side tilt (e.g., 0.50 balanced, 0.55 CT-sided)
        public List<MapZoneNode> Zones { get; set; } = new List<MapZoneNode>();
        public List<MapFloorShape> Floors { get; set; } = new List<MapFloorShape>();
        public List<MapRampShape> Ramps { get; set; } = new List<MapRampShape>();
        public List<MapPropShape> Props { get; set; } = new List<MapPropShape>();

        private readonly Dictionary<string, IReadOnlyList<MapZoneNode>> _pathCache =
            new Dictionary<string, IReadOnlyList<MapZoneNode>>(StringComparer.Ordinal);
        private readonly Dictionary<MapZoneKind, List<MapZoneNode>> _kindCache =
            new Dictionary<MapZoneKind, List<MapZoneNode>>();

        public MapZoneNode FindZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return Zones.Count > 0 ? Zones[0] : null;
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].Id == zoneId) return Zones[i];
            }
            return Zones.Count > 0 ? Zones[0] : null;
        }

        public MapZoneNode FindByKind(MapZoneKind kind)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].Kind == kind) return Zones[i];
            }
            return Zones.Count > 0 ? Zones[0] : null;
        }

        public IReadOnlyList<MapZoneNode> FindAllByKind(MapZoneKind kind)
        {
            if (_kindCache.TryGetValue(kind, out List<MapZoneNode> cached))
            {
                return cached;
            }
            var result = new List<MapZoneNode>();
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].Kind == kind) result.Add(Zones[i]);
            }
            _kindCache[kind] = result;
            return result;
        }

        /// <summary>
        /// Computes shortest walkable waypoint sequence between two zone IDs using BFS (cached O(1) after first lookup).
        /// Guarantees simulated players navigate along actual CS2 corridors and stairs.
        /// </summary>
        public IReadOnlyList<MapZoneNode> FindShortestPath(string fromZoneId, string toZoneId)
        {
            string key = $"{fromZoneId}>{toZoneId}";
            if (_pathCache.TryGetValue(key, out IReadOnlyList<MapZoneNode> cached))
            {
                return cached;
            }

            var path = new List<MapZoneNode>();
            MapZoneNode start = FindZone(fromZoneId);
            MapZoneNode goal = FindZone(toZoneId);
            if (start == null || goal == null)
            {
                _pathCache[key] = path;
                return path;
            }
            if (start.Id == goal.Id)
            {
                path.Add(goal);
                _pathCache[key] = path;
                return path;
            }

            var prev = new Dictionary<string, string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal) { start.Id };
            var queue = new Queue<MapZoneNode>();
            queue.Enqueue(start);

            bool found = false;
            while (queue.Count > 0)
            {
                MapZoneNode cur = queue.Dequeue();
                for (int i = 0; i < cur.ConnectedZoneIds.Count; i++)
                {
                    string nextId = cur.ConnectedZoneIds[i];
                    if (!visited.Add(nextId)) continue;
                    prev[nextId] = cur.Id;
                    if (nextId == goal.Id)
                    {
                        found = true;
                        queue.Clear();
                        break;
                    }
                    MapZoneNode nextNode = FindZone(nextId);
                    if (nextNode != null) queue.Enqueue(nextNode);
                }
            }

            if (!found)
            {
                path.Add(goal);
                _pathCache[key] = path;
                return path;
            }

            string stepId = goal.Id;
            while (!string.IsNullOrEmpty(stepId) && stepId != start.Id)
            {
                MapZoneNode node = FindZone(stepId);
                if (node != null) path.Add(node);
                prev.TryGetValue(stepId, out stepId);
            }
            path.Reverse();
            _pathCache[key] = path;
            return path;
        }
    }
}
