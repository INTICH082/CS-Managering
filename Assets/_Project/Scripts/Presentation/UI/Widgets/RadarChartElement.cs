using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Players;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// 6-axis Painter2D spider radar chart for player profiles and head-to-head comparison.
    /// </summary>
    public sealed class RadarChartElement : VisualElement
    {
        private readonly List<Label> _axisLabels = new List<Label>();
        private float[] _valuesA;
        private float[] _valuesB;
        private string[] _axes = { "Aim", "Tactics", "Utility", "Clutch", "Entry", "Team" };

        public RadarChartElement(float height = 188f)
        {
            style.height = height;
            style.minHeight = height;
            style.flexShrink = 0;
            style.marginBottom = 8;

            for (int i = 0; i < 6; i++)
            {
                var lbl = new Label(_axes[i]) { pickingMode = PickingMode.Ignore };
                lbl.style.position = Position.Absolute;
                lbl.style.fontSize = 10;
                lbl.style.color = new StyleColor(new Color(0.70f, 0.77f, 0.85f));
                lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
                lbl.style.width = 64;
                UiFonts.ApplyMono(lbl, bold: true);
                _axisLabels.Add(lbl);
                Add(lbl);
            }

            generateVisualContent += OnGenerateVisualContent;
            RegisterCallback<GeometryChangedEvent>(_ => PositionLabels());
        }

        public void SetPlayer(Player player)
        {
            if (player == null)
            {
                _valuesA = null;
                _valuesB = null;
                MarkDirtyRepaint();
                return;
            }

            _valuesA = ExtractAxes(player);
            _valuesB = null;
            MarkDirtyRepaint();
        }

        public void SetComparison(Player a, Player b)
        {
            _valuesA = a != null ? ExtractAxes(a) : null;
            _valuesB = b != null ? ExtractAxes(b) : null;
            MarkDirtyRepaint();
        }

        private static float[] ExtractAxes(Player p)
        {
            var g = p.Gameplay;
            var m = p.Mental;
            return new[]
            {
                (g.Aim + g.Reflexes + g.CrosshairPlacement) / 3f,
                (g.GameSense + g.Positioning + g.Adaptability) / 3f,
                g.UtilityUsage,
                (g.Clutch + m.StressResistance) * 0.5f,
                (g.EntryFragging + g.Movement) * 0.5f,
                (g.Communication + g.Trading + m.Teamwork) / 3f
            };
        }

        private void PositionLabels()
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 20f) return;

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float r = Mathf.Min(w, h) * 0.34f;

            for (int i = 0; i < 6; i++)
            {
                float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
                float lx = cx + Mathf.Cos(rad) * (r + 22f) - 32f;
                float ly = cy + Mathf.Sin(rad) * (r + 16f) - 8f;
                _axisLabels[i].style.left = lx;
                _axisLabels[i].style.top = ly;
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 20f) return;

            PositionLabels();

            Painter2D p = ctx.painter2D;
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float maxR = Mathf.Min(w, h) * 0.34f;

            // Concentric spider rings (25%, 50%, 75%, 100%)
            for (int ring = 1; ring <= 4; ring++)
            {
                float rr = maxR * (ring / 4f);
                p.strokeColor = ring == 4 ? new Color(0.28f, 0.36f, 0.48f, 0.7f) : new Color(0.20f, 0.27f, 0.37f, 0.45f);
                p.lineWidth = 1f;
                p.BeginPath();
                for (int i = 0; i < 6; i++)
                {
                    float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
                    Vector2 pt = new Vector2(cx + Mathf.Cos(rad) * rr, cy + Mathf.Sin(rad) * rr);
                    if (i == 0) p.MoveTo(pt);
                    else p.LineTo(pt);
                }
                p.ClosePath();
                p.Stroke();
            }

            // Spokes
            p.strokeColor = new Color(0.22f, 0.30f, 0.40f, 0.45f);
            p.lineWidth = 1f;
            for (int i = 0; i < 6; i++)
            {
                float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
                p.BeginPath();
                p.MoveTo(new Vector2(cx, cy));
                p.LineTo(new Vector2(cx + Mathf.Cos(rad) * maxR, cy + Mathf.Sin(rad) * maxR));
                p.Stroke();
            }

            if (_valuesB != null)
            {
                DrawPolygonValues(p, cx, cy, maxR, _valuesB,
                    new Color(0.98f, 0.57f, 0.24f, 0.22f),
                    new Color(0.98f, 0.57f, 0.24f, 0.95f));
            }

            if (_valuesA != null)
            {
                Color fill = _valuesB != null
                    ? new Color(0.22f, 0.74f, 0.97f, 0.25f)
                    : new Color(0.96f, 0.62f, 0.04f, 0.26f);
                Color stroke = _valuesB != null
                    ? new Color(0.22f, 0.74f, 0.97f, 0.98f)
                    : new Color(0.96f, 0.62f, 0.04f, 0.98f);
                DrawPolygonValues(p, cx, cy, maxR, _valuesA, fill, stroke);
            }
        }

        private static void DrawPolygonValues(Painter2D p, float cx, float cy, float maxR, float[] vals, Color fill, Color stroke)
        {
            p.fillColor = fill;
            p.strokeColor = stroke;
            p.lineWidth = 2f;
            p.BeginPath();
            for (int i = 0; i < 6; i++)
            {
                float norm = Mathf.Clamp01(vals[i] / 100f);
                float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
                Vector2 pt = new Vector2(cx + Mathf.Cos(rad) * maxR * norm, cy + Mathf.Sin(rad) * maxR * norm);
                if (i == 0) p.MoveTo(pt);
                else p.LineTo(pt);
            }
            p.ClosePath();
            p.Fill();
            p.Stroke();

            // Vertex dots
            p.fillColor = stroke;
            for (int i = 0; i < 6; i++)
            {
                float norm = Mathf.Clamp01(vals[i] / 100f);
                float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
                Vector2 pt = new Vector2(cx + Mathf.Cos(rad) * maxR * norm, cy + Mathf.Sin(rad) * maxR * norm);
                p.BeginPath();
                p.Arc(pt, 3f, 0f, 360f);
                p.Fill();
            }
        }
    }
}
