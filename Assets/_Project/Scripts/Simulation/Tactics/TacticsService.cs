using System;
using CSManager.Domain.Organization;
using CSManager.Domain.Tactics;

namespace CSManager.Simulation.Tactics
{
    public static class TacticsService
    {
        public static MapTacticConfig GetMapTactic(Team team, string mapId)
        {
            if (team == null) return new MapTacticConfig { MapId = mapId };
            if (team.Tactics == null) team.Tactics = new TeamTacticsProfile();
            return team.Tactics.GetOrCreateForMap(mapId);
        }

        public static TacticPreset SavePreset(Team team, string presetName, MapTacticConfig source)
        {
            if (team == null || source == null) return null;
            if (team.Tactics == null) team.Tactics = new TeamTacticsProfile();

            string cleanName = string.IsNullOrWhiteSpace(presetName) ? "Custom Strategy" : presetName.Trim();
            var preset = new TacticPreset
            {
                Id = "tac_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                Name = cleanName,
                Config = new MapTacticConfig
                {
                    MapId = source.MapId,
                    DefaultCallT = source.DefaultCallT,
                    DefaultCallCT = source.DefaultCallCT,
                    PistolCallT = source.PistolCallT,
                    PistolCallCT = source.PistolCallCT,
                    EconomyStyle = source.EconomyStyle,
                    Aggression = source.Aggression,
                    UtilityPriority = source.UtilityPriority,
                    AdaptAfterLosses = source.AdaptAfterLosses
                }
            };

            team.Tactics.SavedPresets.Add(preset);
            return preset;
        }

        public static bool ApplyPresetToMap(Team team, string presetId, string targetMapId)
        {
            if (team?.Tactics == null) return false;
            TacticPreset preset = team.Tactics.SavedPresets.Find(p => string.Equals(p.Id, presetId, StringComparison.Ordinal));
            if (preset == null) return false;

            MapTacticConfig dst = team.Tactics.GetOrCreateForMap(targetMapId);
            dst.DefaultCallT = preset.Config.DefaultCallT;
            dst.DefaultCallCT = preset.Config.DefaultCallCT;
            dst.PistolCallT = preset.Config.PistolCallT;
            dst.PistolCallCT = preset.Config.PistolCallCT;
            dst.EconomyStyle = preset.Config.EconomyStyle;
            dst.Aggression = preset.Config.Aggression;
            dst.UtilityPriority = preset.Config.UtilityPriority;
            dst.AdaptAfterLosses = preset.Config.AdaptAfterLosses;
            return true;
        }
    }
}
