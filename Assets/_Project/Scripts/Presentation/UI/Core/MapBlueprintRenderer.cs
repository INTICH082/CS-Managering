using System;
using System.Collections.Generic;
using UnityEngine;
using CSManager.Domain.MatchEngine;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Generates crisp, cached 512x512 topographic 2D CS2 tactical radar textures from MapGraph geometry,
    /// rendering multi-level elevation shading (pits, underpasses, water canals, main ground, elevated
    /// balconies/heaven/bridges), drop shadows, staircases/ramps/drops/ladders, bombsite hatchings, and props.
    /// </summary>
    public static class MapBlueprintRenderer
    {
        private const int TexSize = 512;
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public static Texture2D GetOrBuild(MapGraph map)
        {
            if (map == null || string.IsNullOrEmpty(map.MapId)) return null;
            if (Cache.TryGetValue(map.MapId, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = BuildTexture(map);
            Cache[map.MapId] = tex;
            return tex;
        }

        private static Texture2D BuildTexture(MapGraph map)
        {
            var pixels = new Color32[TexSize * TexSize];
            var bg = new Color32(10, 14, 21, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // Subtle blueprint micro-grid in out-of-bounds canvas
            for (int y = 0; y < TexSize; y++)
            {
                bool yMajor = y % 64 == 0;
                bool yMinor = y % 32 == 0;
                for (int x = 0; x < TexSize; x++)
                {
                    if (yMajor || x % 64 == 0)
                        pixels[y * TexSize + x] = new Color32(19, 27, 40, 255);
                    else if (yMinor || x % 32 == 0)
                        pixels[y * TexSize + x] = new Color32(14, 20, 30, 255);
                }
            }

            // 1. Sort floor plates by elevation ascending so higher levels cleanly overdraw & cast shadows over lower levels
            var sortedFloors = new List<MapFloorShape>(map.Floors);
            sortedFloors.Sort((a, b) => a.Elevation.CompareTo(b.Elevation));

            for (int i = 0; i < sortedFloors.Count; i++)
            {
                DrawFloorPlate(pixels, sortedFloors[i]);
            }

            // 2. Draw vertical connectors (ramps, stairs, drops, ladders)
            for (int i = 0; i < map.Ramps.Count; i++)
            {
                DrawRamp(pixels, map.Ramps[i]);
            }

            // 3. Draw solid cover props (crates, pillars, silos, trains, vehicles) with cast relief shadows
            for (int i = 0; i < map.Props.Count; i++)
            {
                DrawProp(pixels, map.Props[i]);
            }

            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "MapRadar_" + map.MapId
            };
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        private static void DrawFloorPlate(Color32[] pixels, MapFloorShape f)
        {
            Color32 fill = GetElevationFloorColor(f);
            Color32 border = GetElevationBorderColor(f);
            bool isElevated = f.Elevation >= 0.30f;
            bool isDepressed = f.Elevation <= -0.30f;
            bool isUnderpass = f.Kind == MapFloorKind.Underpass;
            bool isSiteA = f.Kind == MapFloorKind.BombsiteA;
            bool isSiteB = f.Kind == MapFloorKind.BombsiteB;

            // Cast drop shadow onto lower floor for elevated catwalks/balconies/bridges
            if (isElevated)
            {
                float shadowOff = 0.008f + f.Elevation * 0.010f;
                FillOrientedRect(pixels, f.X + shadowOff, f.Y - shadowOff, f.W, f.H, f.AngleDeg, new Color32(4, 6, 10, 145), alphaBlend: true);
            }

            // Outer stone wall casing
            float wallPad = 0.0055f;
            Color32 casingCol = isUnderpass ? new Color32(46, 62, 86, 190) : new Color32(18, 24, 34, 255);
            FillOrientedRect(pixels, f.X - wallPad, f.Y - wallPad, f.W + wallPad * 2f, f.H + wallPad * 2f, f.AngleDeg, casingCol, alphaBlend: isUnderpass);

            // Core floor fill
            FillOrientedRect(pixels, f.X, f.Y, f.W, f.H, f.AngleDeg, fill, alphaBlend: isUnderpass);

            // Inner relief shading: recessed shadow at top-left for Depressed, bright rim for Elevated, water ripples for Water
            DrawFloorReliefDetail(pixels, f, border, isDepressed, isElevated, isSiteA || isSiteB, f.Kind == MapFloorKind.Water);
        }

        private static void DrawFloorReliefDetail(
            Color32[] pixels,
            MapFloorShape f,
            Color32 border,
            bool isDepressed,
            bool isElevated,
            bool isSite,
            bool isWater)
        {
            float cx = f.X + f.W * 0.5f;
            float cy = f.Y + f.H * 0.5f;
            float rad = f.AngleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            float boundR = Mathf.Sqrt(f.W * f.W + f.H * f.H) * 0.52f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((cx - boundR) * TexSize));
            int maxX = Mathf.Min(TexSize - 1, Mathf.CeilToInt((cx + boundR) * TexSize));
            int minY = Mathf.Max(0, Mathf.FloorToInt((cy - boundR) * TexSize));
            int maxY = Mathf.Min(TexSize - 1, Mathf.CeilToInt((cy + boundR) * TexSize));

            float halfW = f.W * 0.5f;
            float halfH = f.H * 0.5f;
            float borderThickness = 2.0f / TexSize;
            float innerShadowBand = 8.0f / TexSize;

            for (int py = minY; py <= maxY; py++)
            {
                float ny = (py + 0.5f) / TexSize;
                for (int px = minX; px <= maxX; px++)
                {
                    float nx = (px + 0.5f) / TexSize;
                    float dx = nx - cx;
                    float dy = ny - cy;
                    float lx = dx * cos + dy * sin;
                    float ly = -dx * sin + dy * cos;

                    if (Mathf.Abs(lx) > halfW || Mathf.Abs(ly) > halfH) continue;

                    float distEdgeX = halfW - Mathf.Abs(lx);
                    float distEdgeY = halfH - Mathf.Abs(ly);
                    float distEdge = Mathf.Min(distEdgeX, distEdgeY);

                    int idx = py * TexSize + px;
                    if (distEdge <= borderThickness)
                    {
                        bool dashSkip = f.Kind == MapFloorKind.Underpass && (((px + py) / 6) % 2 == 1);
                        if (!dashSkip)
                        {
                            pixels[idx] = Blend(pixels[idx], border);
                        }
                    }
                    else if (isDepressed && (ny > cy + halfH - innerShadowBand || nx < cx - halfW + innerShadowBand))
                    {
                        // Inner AO cliff shadow along top/left lip of pits & depressions
                        float shadowAlpha = Mathf.Clamp01(1f - distEdge / innerShadowBand) * 0.48f;
                        pixels[idx] = Blend(pixels[idx], new Color32(4, 6, 12, (byte)(shadowAlpha * 255)));
                    }
                    else if (isElevated && distEdge <= borderThickness * 2.2f)
                    {
                        // Crisp highlight bezel on upper catwalks/heaven
                        pixels[idx] = Blend(pixels[idx], new Color32(210, 228, 248, 70));
                    }
                    else if (isWater && ((px + py * 2) % 14 == 0))
                    {
                        pixels[idx] = Blend(pixels[idx], new Color32(95, 195, 235, 36));
                    }
                    else if (isSite && distEdge <= innerShadowBand * 1.4f && ((px + py) % 9 < 3))
                    {
                        // Caution plant-zone diagonal stripes along site perimeter
                        Color32 hatch = f.Kind == MapFloorKind.BombsiteA
                            ? new Color32(245, 158, 11, 80)
                            : new Color32(249, 115, 22, 80);
                        pixels[idx] = Blend(pixels[idx], hatch);
                    }
                }
            }
        }

        private static void DrawRamp(Color32[] pixels, MapRampShape r)
        {
            Vector2 p1 = new Vector2(r.X1, r.Y1);
            Vector2 p2 = new Vector2(r.X2, r.Y2);
            Vector2 dir = p2 - p1;
            float len = dir.magnitude;
            if (len < 0.005f) return;

            Vector2 fwd = dir / len;
            Vector2 right = new Vector2(-fwd.y, fwd.x);
            float halfW = Mathf.Max(0.014f, r.Width * 0.5f);

            int minX = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(p1.x, p2.x) - halfW - 0.01f) * TexSize));
            int maxX = Mathf.Min(TexSize - 1, Mathf.CeilToInt((Mathf.Max(p1.x, p2.x) + halfW + 0.01f) * TexSize));
            int minY = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(p1.y, p2.y) - halfW - 0.01f) * TexSize));
            int maxY = Mathf.Min(TexSize - 1, Mathf.CeilToInt((Mathf.Max(p1.y, p2.y) + halfW + 0.01f) * TexSize));

            bool ascending = r.ElevationEnd >= r.ElevationStart;

            for (int py = minY; py <= maxY; py++)
            {
                float ny = (py + 0.5f) / TexSize;
                for (int px = minX; px <= maxX; px++)
                {
                    float nx = (px + 0.5f) / TexSize;
                    Vector2 rel = new Vector2(nx - p1.x, ny - p1.y);
                    float along = Vector2.Dot(rel, fwd);
                    float across = Vector2.Dot(rel, right);

                    if (along < 0f || along > len || Mathf.Abs(across) > halfW) continue;

                    float t = along / len;
                    float elev = Mathf.Lerp(r.ElevationStart, r.ElevationEnd, t);
                    Color32 baseCol = ElevToGrayColor(elev);
                    int idx = py * TexSize + px;
                    pixels[idx] = Blend(pixels[idx], new Color32(baseCol.r, baseCol.g, baseCol.b, 225));

                    if (r.Kind == MapRampKind.Stairs)
                    {
                        float stepPhase = (along * TexSize) % 6f;
                        if (stepPhase < 1.6f)
                        {
                            pixels[idx] = Blend(pixels[idx], new Color32(220, 232, 248, 120));
                        }
                    }
                    else if (r.Kind == MapRampKind.Ladder)
                    {
                        float rungPhase = (along * TexSize) % 5f;
                        bool sideRail = Mathf.Abs(across) > halfW * 0.65f;
                        if (sideRail || rungPhase < 1.5f)
                        {
                            pixels[idx] = Blend(pixels[idx], new Color32(250, 204, 21, 185));
                        }
                    }
                    else if (r.Kind == MapRampKind.Drop)
                    {
                        // Directional chevron pattern pointing down into drop zone
                        float chevron = ((along * TexSize) - Mathf.Abs(across) * TexSize * 0.9f) % 10f;
                        if (chevron >= 0f && chevron < 2.2f)
                        {
                            pixels[idx] = Blend(pixels[idx], new Color32(248, 113, 113, 175));
                        }
                    }
                    else // Slope gradient chevrons
                    {
                        float dirSign = ascending ? -1f : 1f;
                        float chevron = ((along * TexSize) + dirSign * Mathf.Abs(across) * TexSize * 0.85f) % 11f;
                        if (chevron >= 0f && chevron < 2.0f)
                        {
                            pixels[idx] = Blend(pixels[idx], new Color32(125, 211, 252, 95));
                        }
                    }
                }
            }
        }

        private static void DrawProp(Color32[] pixels, MapPropShape prop)
        {
            float shadowOff = 0.005f + prop.Height * 0.007f;
            FillOrientedRect(pixels, prop.X + shadowOff - prop.W * 0.5f, prop.Y - shadowOff - prop.H * 0.5f, prop.W, prop.H, prop.AngleDeg, new Color32(4, 6, 10, 165), alphaBlend: true);

            Color32 mainCol;
            Color32 rimCol;
            switch (prop.Kind)
            {
                case MapPropKind.TrainCar:
                    mainCol = new Color32(78, 95, 118, 255);
                    rimCol = new Color32(150, 175, 205, 255);
                    break;
                case MapPropKind.Silo:
                    mainCol = new Color32(94, 112, 134, 255);
                    rimCol = new Color32(168, 192, 220, 255);
                    break;
                case MapPropKind.Vehicle:
                    mainCol = new Color32(82, 98, 112, 255);
                    rimCol = new Color32(145, 170, 190, 255);
                    break;
                case MapPropKind.Pillar:
                    mainCol = new Color32(102, 118, 138, 255);
                    rimCol = new Color32(178, 196, 218, 255);
                    break;
                case MapPropKind.Building:
                    mainCol = new Color32(44, 55, 72, 255);
                    rimCol = new Color32(100, 120, 146, 255);
                    break;
                default: // Crate / Box
                    mainCol = new Color32(124, 96, 58, 255);
                    rimCol = new Color32(198, 162, 108, 255);
                    break;
            }

            float bx = prop.X - prop.W * 0.5f;
            float by = prop.Y - prop.H * 0.5f;
            FillOrientedRect(pixels, bx, by, prop.W, prop.H, prop.AngleDeg, mainCol, alphaBlend: false);
            StrokeOrientedRect(pixels, bx, by, prop.W, prop.H, prop.AngleDeg, rimCol, thicknessPx: 1.5f);
        }

        private static Color32 GetElevationFloorColor(MapFloorShape f)
        {
            switch (f.Kind)
            {
                case MapFloorKind.Water:
                    return new Color32(20, 56, 78, 255);
                case MapFloorKind.Underpass:
                    return new Color32(19, 27, 42, 225);
                case MapFloorKind.Depressed:
                    return new Color32(24, 32, 46, 255);
                case MapFloorKind.BombsiteA:
                    return ElevToTintedColor(f.Elevation, new Color32(62, 54, 42, 255));
                case MapFloorKind.BombsiteB:
                    return ElevToTintedColor(f.Elevation, new Color32(62, 48, 42, 255));
                case MapFloorKind.SpawnT:
                    return ElevToTintedColor(f.Elevation, new Color32(64, 46, 36, 255));
                case MapFloorKind.SpawnCT:
                    return ElevToTintedColor(f.Elevation, new Color32(34, 52, 72, 255));
                default:
                    return ElevToGrayColor(f.Elevation);
            }
        }

        private static Color32 GetElevationBorderColor(MapFloorShape f)
        {
            switch (f.Kind)
            {
                case MapFloorKind.BombsiteA: return new Color32(245, 158, 11, 235);
                case MapFloorKind.BombsiteB: return new Color32(249, 115, 22, 235);
                case MapFloorKind.SpawnT: return new Color32(249, 115, 22, 200);
                case MapFloorKind.SpawnCT: return new Color32(56, 189, 248, 200);
                case MapFloorKind.Water: return new Color32(56, 189, 248, 175);
                case MapFloorKind.Underpass: return new Color32(94, 132, 186, 210);
                case MapFloorKind.Depressed: return new Color32(68, 86, 115, 220);
                case MapFloorKind.Elevated: return new Color32(148, 172, 205, 235);
                default: return new Color32(82, 98, 122, 220);
            }
        }

        private static Color32 ElevToGrayColor(float elev)
        {
            float t = Mathf.Clamp01((elev + 1f) * 0.5f); // 0 = -1 (deep), 0.5 = 0 (ground), 1 = +1 (high roof/heaven)
            byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(26f, 84f, t));
            byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(34f, 98f, t));
            byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(48f, 122f, t));
            return new Color32(r, g, b, 255);
        }

        private static Color32 ElevToTintedColor(float elev, Color32 tintBase)
        {
            Color32 g = ElevToGrayColor(elev);
            return new Color32(
                (byte)((g.r + tintBase.r) / 2),
                (byte)((g.g + tintBase.g) / 2),
                (byte)((g.b + tintBase.b) / 2),
                255);
        }

        private static void FillOrientedRect(Color32[] pixels, float x, float y, float w, float h, float angleDeg, Color32 col, bool alphaBlend)
        {
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            float boundR = Mathf.Sqrt(w * w + h * h) * 0.52f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((cx - boundR) * TexSize));
            int maxX = Mathf.Min(TexSize - 1, Mathf.CeilToInt((cx + boundR) * TexSize));
            int minY = Mathf.Max(0, Mathf.FloorToInt((cy - boundR) * TexSize));
            int maxY = Mathf.Min(TexSize - 1, Mathf.CeilToInt((cy + boundR) * TexSize));

            for (int py = minY; py <= maxY; py++)
            {
                float ny = (py + 0.5f) / TexSize;
                for (int px = minX; px <= maxX; px++)
                {
                    float nx = (px + 0.5f) / TexSize;
                    float dx = nx - cx;
                    float dy = ny - cy;
                    float lx = dx * cos + dy * sin;
                    float ly = -dx * sin + dy * cos;
                    if (Mathf.Abs(lx) <= halfW && Mathf.Abs(ly) <= halfH)
                    {
                        int idx = py * TexSize + px;
                        pixels[idx] = alphaBlend ? Blend(pixels[idx], col) : col;
                    }
                }
            }
        }

        private static void StrokeOrientedRect(Color32[] pixels, float x, float y, float w, float h, float angleDeg, Color32 col, float thicknessPx)
        {
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            float t = thicknessPx / TexSize;

            float boundR = Mathf.Sqrt(w * w + h * h) * 0.52f;
            int minX = Mathf.Max(0, Mathf.FloorToInt((cx - boundR) * TexSize));
            int maxX = Mathf.Min(TexSize - 1, Mathf.CeilToInt((cx + boundR) * TexSize));
            int minY = Mathf.Max(0, Mathf.FloorToInt((cy - boundR) * TexSize));
            int maxY = Mathf.Min(TexSize - 1, Mathf.CeilToInt((cy + boundR) * TexSize));

            for (int py = minY; py <= maxY; py++)
            {
                float ny = (py + 0.5f) / TexSize;
                for (int px = minX; px <= maxX; px++)
                {
                    float nx = (px + 0.5f) / TexSize;
                    float dx = nx - cx;
                    float dy = ny - cy;
                    float lx = Mathf.Abs(dx * cos + dy * sin);
                    float ly = Mathf.Abs(-dx * sin + dy * cos);
                    if (lx <= halfW && ly <= halfH && (halfW - lx <= t || halfH - ly <= t))
                    {
                        int idx = py * TexSize + px;
                        pixels[idx] = Blend(pixels[idx], col);
                    }
                }
            }
        }

        private static Color32 Blend(Color32 dst, Color32 src)
        {
            float a = src.a / 255f;
            float inv = 1f - a;
            return new Color32(
                (byte)Mathf.RoundToInt(dst.r * inv + src.r * a),
                (byte)Mathf.RoundToInt(dst.g * inv + src.g * a),
                (byte)Mathf.RoundToInt(dst.b * inv + src.b * a),
                255);
        }
    }
}
