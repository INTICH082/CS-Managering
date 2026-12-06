using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Common;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// Displays an organization's emblem. Uses custom artwork from Resources/Art/Logos/ if provided,
    /// otherwise renders a crisp styled shield frame with club brand colors and tag monogram.
    /// </summary>
    public sealed class ClubBadgeElement : VisualElement
    {
        public static readonly string[] LogoPresetIds =
        {
            "logo_shield_01",
            "logo_hex_02",
            "logo_crest_03",
            "logo_chevron_04",
            "logo_diamond_05",
            "logo_crown_06"
        };

        private readonly Image _customImage;
        private readonly Label _tagLabel;

        private string _tag = "CS2";
        private string _logoPresetId = "logo_shield_01";
        private Color _primaryColor = new Color(0.96f, 0.62f, 0.04f);
        private Color _secondaryColor = new Color(0.09f, 0.13f, 0.19f);
        private Color _accentColor = new Color(0.95f, 0.96f, 0.98f);
        private bool _hasCustomTexture;

        public ClubBadgeElement(float size = 38f)
        {
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            _customImage = new Image
            {
                scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore
            };
            _customImage.style.width = Length.Percent(100);
            _customImage.style.height = Length.Percent(100);
            _customImage.AddToClassList("csm-hidden");
            Add(_customImage);

            _tagLabel = new Label(_tag) { pickingMode = PickingMode.Ignore };
            _tagLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _tagLabel.style.fontSize = Mathf.Clamp(Mathf.RoundToInt(size * 0.28f), 9, 18);
            UiFonts.ApplyDisplay(_tagLabel, bold: true);
            Add(_tagLabel);

            generateVisualContent += OnGenerateVisualContent;
        }

        public void SetClub(string orgId, string logoPresetId, string tag, BrandColors colors)
        {
            _tag = string.IsNullOrWhiteSpace(tag) ? "CS" : tag.Trim().ToUpperInvariant();
            if (_tag.Length > 4) _tag = _tag.Substring(0, 4);
            _logoPresetId = string.IsNullOrEmpty(logoPresetId) ? "logo_shield_01" : logoPresetId;

            if (colors != null)
            {
                if (!ColorUtility.TryParseHtmlString(colors.PrimaryHex, out _primaryColor))
                    _primaryColor = new Color(0.96f, 0.62f, 0.04f);
                if (!ColorUtility.TryParseHtmlString(colors.SecondaryHex, out _secondaryColor))
                    _secondaryColor = new Color(0.09f, 0.13f, 0.19f);
                if (!ColorUtility.TryParseHtmlString(colors.AccentHex, out _accentColor))
                    _accentColor = new Color(0.95f, 0.96f, 0.98f);
            }

            Texture2D tex = UiArtRegistry.TryGetLogo(orgId, _logoPresetId);
            _hasCustomTexture = tex != null;
            if (_hasCustomTexture)
            {
                _customImage.image = tex;
                _customImage.RemoveFromClassList("csm-hidden");
                _tagLabel.AddToClassList("csm-hidden");
            }
            else
            {
                _customImage.AddToClassList("csm-hidden");
                _tagLabel.RemoveFromClassList("csm-hidden");
                _tagLabel.text = _tag;
                _tagLabel.style.color = new StyleColor(_accentColor);
                float baseSize = resolvedStyle.width > 5f ? resolvedStyle.width : 38f;
                int fSize = _tag.Length >= 4
                    ? Mathf.Clamp(Mathf.RoundToInt(baseSize * 0.23f), 8, 15)
                    : Mathf.Clamp(Mathf.RoundToInt(baseSize * 0.29f), 9, 18);
                _tagLabel.style.fontSize = fSize;
            }

            MarkDirtyRepaint();
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            if (_hasCustomTexture) return;

            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 4f || h <= 4f) return;

            Painter2D p = ctx.painter2D;
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float r = Mathf.Min(w, h) * 0.46f;

            p.fillColor = _secondaryColor;
            p.strokeColor = _primaryColor;
            p.lineWidth = Mathf.Max(1.6f, r * 0.12f);

            p.BeginPath();
            if (_logoPresetId.Contains("hex"))
            {
                DrawPolygon(p, cx, cy, r, 6, -90f);
            }
            else if (_logoPresetId.Contains("diamond"))
            {
                p.MoveTo(new Vector2(cx, cy - r));
                p.LineTo(new Vector2(cx + r * 0.92f, cy));
                p.LineTo(new Vector2(cx, cy + r));
                p.LineTo(new Vector2(cx - r * 0.92f, cy));
                p.ClosePath();
            }
            else if (_logoPresetId.Contains("crest") || _logoPresetId.Contains("crown"))
            {
                p.MoveTo(new Vector2(cx - r * 0.85f, cy - r * 0.72f));
                p.LineTo(new Vector2(cx, cy - r * 0.98f));
                p.LineTo(new Vector2(cx + r * 0.85f, cy - r * 0.72f));
                p.LineTo(new Vector2(cx + r * 0.80f, cy + r * 0.25f));
                p.LineTo(new Vector2(cx, cy + r));
                p.LineTo(new Vector2(cx - r * 0.80f, cy + r * 0.25f));
                p.ClosePath();
            }
            else
            {
                // Tactical Shield
                p.MoveTo(new Vector2(cx - r * 0.82f, cy - r * 0.86f));
                p.LineTo(new Vector2(cx + r * 0.82f, cy - r * 0.86f));
                p.LineTo(new Vector2(cx + r * 0.82f, cy + r * 0.12f));
                p.LineTo(new Vector2(cx, cy + r));
                p.LineTo(new Vector2(cx - r * 0.82f, cy + r * 0.12f));
                p.ClosePath();
            }

            p.Fill();
            p.Stroke();

            // Inner accent stripe
            p.strokeColor = new Color(_primaryColor.r, _primaryColor.g, _primaryColor.b, 0.32f);
            p.lineWidth = Mathf.Max(1f, r * 0.06f);
            p.BeginPath();
            p.MoveTo(new Vector2(cx - r * 0.55f, cy - r * 0.58f));
            p.LineTo(new Vector2(cx + r * 0.55f, cy - r * 0.58f));
            p.Stroke();
        }

        private static void DrawPolygon(Painter2D p, float cx, float cy, float r, int sides, float startDeg)
        {
            for (int i = 0; i < sides; i++)
            {
                float rad = (startDeg + (360f / sides) * i) * Mathf.Deg2Rad;
                Vector2 pt = new Vector2(cx + Mathf.Cos(rad) * r, cy + Mathf.Sin(rad) * r);
                if (i == 0) p.MoveTo(pt);
                else p.LineTo(pt);
            }
            p.ClosePath();
        }
    }
}
