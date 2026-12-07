using System;
using System.Collections.Generic;
using UnityEngine;
using CSManager.Domain.Common;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Generates deterministic, studio-lit 128x128 esports player headshot textures when no custom PNG
    /// portrait is present in Resources/Art/Portraits/. Incorporates club jersey colors, skin/hair diversity,
    /// facial shading, and pro gaming headset + boom mic.
    /// </summary>
    public static class PlayerPortraitRenderer
    {
        private const int Size = 128;
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        private static readonly Color32[] SkinTones =
        {
            new Color32(236, 198, 174, 255),
            new Color32(224, 180, 152, 255),
            new Color32(206, 160, 128, 255),
            new Color32(184, 134, 98, 255),
            new Color32(142, 98, 70, 255),
            new Color32(242, 210, 192, 255)
        };

        private static readonly Color32[] HairColors =
        {
            new Color32(28, 24, 22, 255),
            new Color32(58, 42, 30, 255),
            new Color32(96, 68, 42, 255),
            new Color32(168, 132, 78, 255),
            new Color32(142, 64, 38, 255),
            new Color32(42, 46, 54, 255)
        };

        public static Texture2D GetOrBuild(string playerId, string nationality, BrandColors clubColors)
        {
            string priHex = clubColors != null && !string.IsNullOrEmpty(clubColors.PrimaryHex) ? clubColors.PrimaryHex : "#F59E0B";
            string secHex = clubColors != null && !string.IsNullOrEmpty(clubColors.SecondaryHex) ? clubColors.SecondaryHex : "#1E293B";
            string key = $"{playerId}_{priHex}_{secHex}";

            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            if (!ColorUtility.TryParseHtmlString(priHex, out Color cPri)) cPri = new Color(0.96f, 0.62f, 0.04f);
            if (!ColorUtility.TryParseHtmlString(secHex, out Color cSec)) cSec = new Color(0.14f, 0.22f, 0.34f);

            int seed = StableHash(playerId ?? "player");
            Texture2D tex = BuildPortrait(seed, nationality, cPri, cSec);
            Cache[key] = tex;
            return tex;
        }

        private static Texture2D BuildPortrait(int seed, string nationality, Color jerseyPri, Color jerseySec)
        {
            var pixels = new Color32[Size * Size];

            int skinIdx = PickSkinIndex(seed, nationality);
            Color skin = SkinTones[skinIdx];
            Color skinShadow = Color.Lerp(skin, new Color(0.28f, 0.16f, 0.12f), 0.30f);
            Color hairCol = HairColors[(seed >> 4) % HairColors.Length];
            int hairStyle = (seed >> 8) % 5; // 0: parted, 1: fade/short, 2: curly/full, 3: cap, 4: buzz
            bool hasBeard = ((seed >> 11) % 3) == 0;

            // 1. Studio Spotlight Background
            Color bgDark = new Color(0.05f, 0.075f, 0.12f);
            Color bgGlow = Color.Lerp(bgDark, jerseyPri, 0.28f);

            for (int y = 0; y < Size; y++)
            {
                float ny = (y + 0.5f) / Size;
                for (int x = 0; x < Size; x++)
                {
                    float nx = (x + 0.5f) / Size;
                    float dx = nx - 0.50f;
                    float dy = ny - 0.54f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Clamp01(1f - dist * 1.45f);
                    Color c = Color.Lerp(bgDark, bgGlow, glow * glow);
                    pixels[y * Size + x] = c;
                }
            }

            // 2. Pro Jersey Torso + Shoulders + Collar
            Color jDark = Color.Lerp(jerseyPri, Color.black, 0.25f);
            Color jTrim = jerseySec;
            for (int y = 0; y < 52; y++)
            {
                float ny = (y + 0.5f) / Size;
                float shoulderHalfW = 0.16f + (0.42f - ny) * 0.92f;
                shoulderHalfW = Mathf.Min(0.45f, shoulderHalfW);
                for (int x = 0; x < Size; x++)
                {
                    float nx = (x + 0.5f) / Size;
                    float dx = Mathf.Abs(nx - 0.50f);
                    if (dx > shoulderHalfW) continue;

                    Color jc = Color.Lerp(jDark, jerseyPri, Mathf.Clamp01(ny * 2.2f));
                    // Diagonal shoulder stripes
                    if (dx > shoulderHalfW - 0.05f && dx < shoulderHalfW - 0.015f)
                        jc = jTrim;
                    // V-neck collar near top of jersey
                    if (ny > 0.27f && dx < 0.085f && (ny - 0.27f) > dx * 0.9f)
                        jc = new Color(0.10f, 0.13f, 0.18f);

                    pixels[y * Size + x] = jc;
                }
            }

            // 3. Neck + Clavicle Shadow
            FillEllipse(pixels, 0.50f, 0.34f, 0.085f, 0.095f, skinShadow);

            // 4. Head Silhouette + Facial Modeling + Headset
            FillEllipse(pixels, 0.50f, 0.58f, 0.175f, 0.225f, skin);
            // Jaw & cheekbone subtle shading
            for (int y = 36; y < 105; y++)
            {
                float ny = (y + 0.5f) / Size;
                for (int x = 36; x < 92; x++)
                {
                    float nx = (x + 0.5f) / Size;
                    float ex = (nx - 0.50f) / 0.175f;
                    float ey = (ny - 0.58f) / 0.225f;
                    if (ex * ex + ey * ey > 1f) continue;

                    Color baseCol = pixels[y * Size + x];
                    // Rim light on right edge + slight shadow below chin
                    float shade = Mathf.Clamp01((-ex * 0.22f) + (ey * -0.15f));
                    Color lit = Color.Lerp(baseCol, skinShadow, shade * 0.45f);
                    if (hasBeard && ny < 0.51f && ny > 0.37f && Mathf.Abs(nx - 0.50f) < 0.135f)
                    {
                        lit = Color.Lerp(lit, hairCol, 0.52f);
                    }
                    pixels[y * Size + x] = lit;
                }
            }

            // Eyes & Brows
            FillEllipse(pixels, 0.435f, 0.605f, 0.022f, 0.014f, new Color(0.14f, 0.16f, 0.20f));
            FillEllipse(pixels, 0.565f, 0.605f, 0.022f, 0.014f, new Color(0.14f, 0.16f, 0.20f));
            FillRect(pixels, 0.405f, 0.635f, 0.060f, 0.014f, hairCol);
            FillRect(pixels, 0.535f, 0.635f, 0.060f, 0.014f, hairCol);
            // Nose & mouth subtle lines
            FillRect(pixels, 0.494f, 0.53f, 0.012f, 0.045f, skinShadow);
            FillRect(pixels, 0.465f, 0.465f, 0.070f, 0.010f, Color.Lerp(skinShadow, new Color(0.55f, 0.24f, 0.24f), 0.45f));

            // 5. Hair / Esports Cap
            if (hairStyle == 3) // Snapback Cap in club color
            {
                FillEllipse(pixels, 0.50f, 0.76f, 0.185f, 0.105f, Color.Lerp(jerseyPri, Color.black, 0.18f));
                FillRect(pixels, 0.33f, 0.695f, 0.34f, 0.032f, Color.Lerp(jerseySec, Color.black, 0.1f));
            }
            else if (hairStyle != 4)
            {
                float hRadiusY = hairStyle == 2 ? 0.125f : (hairStyle == 0 ? 0.105f : 0.085f);
                FillEllipse(pixels, 0.50f, 0.775f, 0.178f, hRadiusY, hairCol);
                if (hairStyle == 0)
                {
                    FillEllipse(pixels, 0.43f, 0.73f, 0.09f, 0.055f, hairCol);
                }
            }
            else
            {
                // Buzz cut subtle tint on crown
                FillEllipse(pixels, 0.50f, 0.77f, 0.162f, 0.07f, Color.Lerp(skinShadow, hairCol, 0.55f));
            }

            // 6. Pro Gaming Headset (Band + Earcups + Boom Mic)
            Color headsetBody = new Color(0.11f, 0.14f, 0.19f);
            Color headsetTrim = Color.Lerp(jerseyPri, new Color(0.22f, 0.74f, 0.97f), 0.35f);
            // Headband arc
            for (int deg = 18; deg <= 162; deg += 2)
            {
                float r = deg * Mathf.Deg2Rad;
                float hx = 0.50f + Mathf.Cos(r) * 0.205f;
                float hy = 0.61f + Mathf.Sin(r) * 0.245f;
                FillEllipse(pixels, hx, hy, 0.022f, 0.022f, headsetBody);
            }
            // Earcups
            FillEllipse(pixels, 0.305f, 0.56f, 0.044f, 0.082f, headsetBody);
            FillEllipse(pixels, 0.302f, 0.56f, 0.022f, 0.048f, headsetTrim);
            FillEllipse(pixels, 0.695f, 0.56f, 0.044f, 0.082f, headsetBody);
            FillEllipse(pixels, 0.698f, 0.56f, 0.022f, 0.048f, headsetTrim);
            // Mic boom curving from left earcup toward chin
            DrawLine(pixels, 0.31f, 0.51f, 0.43f, 0.435f, 2, new Color(0.16f, 0.20f, 0.27f));
            FillEllipse(pixels, 0.438f, 0.432f, 0.016f, 0.012f, headsetBody);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Portrait_" + seed
            };
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        private static int PickSkinIndex(int seed, string nat)
        {
            string n = (nat ?? string.Empty).ToUpperInvariant();
            if (n == "BR" || n == "AR" || n == "CL" || n == "TR" || n == "IL" || n == "JO" || n == "PT" || n == "ES")
            {
                return 1 + (seed % 3);
            }
            return seed % 3 == 0 ? 0 : (seed % 2 == 0 ? 1 : 5);
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < s.Length; i++) hash = hash * 31 + s[i];
                return hash & 0x7FFFFFFF;
            }
        }

        private static void FillEllipse(Color32[] pixels, float cx, float cy, float rx, float ry, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt((cx - rx) * Size));
            int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt((cx + rx) * Size));
            int minY = Mathf.Max(0, Mathf.FloorToInt((cy - ry) * Size));
            int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt((cy + ry) * Size));

            Color32 c32 = col;
            for (int y = minY; y <= maxY; y++)
            {
                float ny = (y + 0.5f) / Size;
                float dy = (ny - cy) / ry;
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x + 0.5f) / Size;
                    float dx = (nx - cx) / rx;
                    if (dx * dx + dy * dy <= 1f) pixels[y * Size + x] = c32;
                }
            }
        }

        private static void FillRect(Color32[] pixels, float x, float y, float w, float h, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(x * Size));
            int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt((x + w) * Size));
            int minY = Mathf.Max(0, Mathf.FloorToInt(y * Size));
            int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt((y + h) * Size));

            Color32 c32 = col;
            for (int py = minY; py <= maxY; py++)
            {
                for (int px = minX; px <= maxX; px++)
                {
                    pixels[py * Size + px] = c32;
                }
            }
        }

        private static void DrawLine(Color32[] pixels, float x0, float y0, float x1, float y1, int radiusPx, Color col)
        {
            Color32 c32 = col;
            int steps = 28;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t) * Size);
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t) * Size);
                for (int dy = -radiusPx; dy <= radiusPx; dy++)
                {
                    int yy = py + dy;
                    if (yy < 0 || yy >= Size) continue;
                    for (int dx = -radiusPx; dx <= radiusPx; dx++)
                    {
                        int xx = px + dx;
                        if (xx < 0 || xx >= Size) continue;
                        if (dx * dx + dy * dy <= radiusPx * radiusPx) pixels[yy * Size + xx] = c32;
                    }
                }
            }
        }
    }
}
