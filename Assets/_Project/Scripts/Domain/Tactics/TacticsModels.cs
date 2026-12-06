using System.Collections.Generic;
using CSManager.Domain.MatchEngine;

namespace CSManager.Domain.Tactics
{
    public enum EconomyDirective
    {
        Standard = 0,
        AggressiveForce = 1,
        DisciplinedEco = 2
    }

    public sealed class MapTacticConfig
    {
        public string MapId { get; set; }
        public TacticalCallT DefaultCallT { get; set; } = TacticalCallT.DefaultSpread;
        public TacticalCallCT DefaultCallCT { get; set; } = TacticalCallCT.Standard212;
        public TacticalCallT PistolCallT { get; set; } = TacticalCallT.FastExecuteA;
        public TacticalCallCT PistolCallCT { get; set; } = TacticalCallCT.Standard212;
        public EconomyDirective EconomyStyle { get; set; } = EconomyDirective.Standard;
        public int Aggression { get; set; } = 50;      // 0..100
        public int UtilityPriority { get; set; } = 60; // 0..100
        public int AdaptAfterLosses { get; set; } = 3; // 2..5
    }

    public sealed class TacticPreset
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public MapTacticConfig Config { get; set; } = new MapTacticConfig();
    }

    public sealed class TeamTacticsProfile
    {
        public List<MapTacticConfig> MapConfigs { get; set; } = new List<MapTacticConfig>();
        public List<TacticPreset> SavedPresets { get; set; } = new List<TacticPreset>();

        public MapTacticConfig GetOrCreateForMap(string mapId)
        {
            for (int i = 0; i < MapConfigs.Count; i++)
            {
                if (MapConfigs[i].MapId == mapId) return MapConfigs[i];
            }

            var created = new MapTacticConfig { MapId = mapId };
            MapConfigs.Add(created);
            return created;
        }
    }
}
