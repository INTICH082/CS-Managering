using System.Collections.Generic;
using UnityEngine;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Optional asset resolver for custom art placed under Resources/Art/:
    /// - Art/Logos/{orgId} or Art/Logos/{logoPresetId}
    /// - Art/Portraits/{playerId} or Art/Portraits/{portraitId}
    /// - Art/Maps/{mapId}
    /// - Art/Icons/{iconId}
    /// When custom assets are absent, widgets gracefully render clean styled UI frames.
    /// </summary>
    public static class UiArtRegistry
    {
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();

        public static Texture2D TryGetLogo(string orgId, string logoPresetId)
        {
            if (!string.IsNullOrEmpty(orgId))
            {
                Texture2D byOrg = LoadTexture($"Art/Logos/{orgId}");
                if (byOrg != null) return byOrg;
            }

            if (!string.IsNullOrEmpty(logoPresetId))
            {
                return LoadTexture($"Art/Logos/{logoPresetId}");
            }

            return null;
        }

        public static Texture2D TryGetPortrait(string playerId, string portraitId)
        {
            if (!string.IsNullOrEmpty(playerId))
            {
                Texture2D byPlayer = LoadTexture($"Art/Portraits/{playerId}");
                if (byPlayer != null) return byPlayer;
            }

            if (!string.IsNullOrEmpty(portraitId))
            {
                return LoadTexture($"Art/Portraits/{portraitId}");
            }

            return null;
        }

        public static Texture2D TryGetMapRadar(string mapId)
        {
            return string.IsNullOrEmpty(mapId) ? null : LoadTexture($"Art/Maps/{mapId}");
        }

        public static Texture2D TryGetIcon(string iconId)
        {
            return string.IsNullOrEmpty(iconId) ? null : LoadTexture($"Art/Icons/{iconId}");
        }

        public static void ClearCache()
        {
            TextureCache.Clear();
        }

        private static Texture2D LoadTexture(string path)
        {
            if (TextureCache.TryGetValue(path, out Texture2D cached))
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(path);
            TextureCache[path] = tex;
            return tex;
        }
    }
}
