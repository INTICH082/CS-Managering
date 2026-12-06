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

    public sealed class MapZoneNode
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public MapZoneKind Kind { get; set; }
        public float X { get; set; } // Normalized 0..1 radar coordinate
        public float Y { get; set; }
        public float CoverBonus { get; set; } // -0.15..+0.20 combat modifier
        public float SniperSightlineWeight { get; set; } // 0..1 AWP relevance
        public List<string> ConnectedZoneIds { get; set; } = new List<string>();
    }

    /// <summary>
    /// Topological & spatial representation of a Counter-Strike map used by both MatchSimulator and 2D MatchViewer.
    /// </summary>
    public sealed class MapGraph
    {
        public string MapId { get; set; }
        public string DisplayName { get; set; }
        public float CtBias { get; set; } // Typical CT side tilt (e.g., 0.50 balanced, 0.55 CT-sided)
        public List<MapZoneNode> Zones { get; set; } = new List<MapZoneNode>();

        public MapZoneNode FindZone(string zoneId)
        {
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
    }
}
