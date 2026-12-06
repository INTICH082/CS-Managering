using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CSManager.Presentation.UI.Widgets
{
    public struct TrendBarPoint
    {
        public string Label;
        public float PositiveValue;
        public float NegativeValue;
        public float NetValue;
    }

    /// <summary>
    /// Painter2D financial / metric trend chart displaying income vs expense bars and a net line.
    /// </summary>
    public sealed class TrendChartElement : VisualElement
    {
        private readonly List<TrendBarPoint> _points = new List<TrendBarPoint>();
        private readonly VisualElement _labelsRow;

        public TrendChartElement(float height = 150f)
        {
            style.height = height;
            style.minHeight = height;
            style.backgroundColor = new Color(0.04f, 0.06f, 0.09f);
            style.borderTopLeftRadius = 6;
            style.borderTopRightRadius = 6;
            style.borderBottomLeftRadius = 6;
            style.borderBottomRightRadius = 6;
            style.borderLeftWidth = 1;
            style.borderRightWidth = 1;
            style.borderTopWidth = 1;
            style.borderBottomWidth = 1;
            style.borderLeftColor = new Color(0.15f, 0.20f, 0.28f);
            style.borderRightColor = new Color(0.15f, 0.20f, 0.28f);
            style.borderTopColor = new Color(0.15f, 0.20f, 0.28f);
            style.borderBottomColor = new Color(0.15f, 0.20f, 0.28f);
            style.justifyContent = Justify.FlexEnd;
            style.marginBottom = 8;

            _labelsRow = new VisualElement { pickingMode = PickingMode.Ignore };
            _labelsRow.style.flexDirection = FlexDirection.Row;
            _labelsRow.style.justifyContent = Justify.SpaceAround;
            _labelsRow.style.paddingLeft = 10;
            _labelsRow.style.paddingRight = 10;
            _labelsRow.style.paddingBottom = 4;
            Add(_labelsRow);

            generateVisualContent += OnGenerateVisualContent;
        }

        public void SetPoints(IReadOnlyList<TrendBarPoint> points)
        {
            _points.Clear();
            _labelsRow.Clear();

            if (points != null)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    _points.Add(points[i]);
                    var lbl = new Label(points[i].Label) { pickingMode = PickingMode.Ignore };
                    lbl.style.fontSize = 9;
                    lbl.style.color = new StyleColor(new Color(0.55f, 0.62f, 0.72f));
                    UiFonts.ApplyMono(lbl);
                    _labelsRow.Add(lbl);
                }
            }

            MarkDirtyRepaint();
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 30f || _points.Count == 0) return;

            Painter2D p = ctx.painter2D;
            float padX = 14f;
            float topPad = 12f;
            float bottomPad = 22f;
            float drawW = w - padX * 2f;
            float drawH = h - topPad - bottomPad;

            float maxAbs = 1f;
            for (int i = 0; i < _points.Count; i++)
            {
                maxAbs = Mathf.Max(maxAbs, Mathf.Abs(_points[i].PositiveValue));
                maxAbs = Mathf.Max(maxAbs, Mathf.Abs(_points[i].NegativeValue));
                maxAbs = Mathf.Max(maxAbs, Mathf.Abs(_points[i].NetValue));
            }

            // Grid lines
            p.strokeColor = new Color(1f, 1f, 1f, 0.05f);
            p.lineWidth = 1f;
            for (int g = 0; g <= 3; g++)
            {
                float gy = topPad + (drawH / 3f) * g;
                p.BeginPath();
                p.MoveTo(new Vector2(padX, gy));
                p.LineTo(new Vector2(w - padX, gy));
                p.Stroke();
            }

            float step = drawW / _points.Count;
            float barW = Mathf.Clamp(step * 0.28f, 6f, 18f);

            // Bars: Income (green) and Expense (coral)
            for (int i = 0; i < _points.Count; i++)
            {
                TrendBarPoint pt = _points[i];
                float cx = padX + step * (i + 0.5f);
                float baseY = topPad + drawH;

                float hIn = (Mathf.Max(0f, pt.PositiveValue) / maxAbs) * drawH;
                float hOut = (Mathf.Max(0f, pt.NegativeValue) / maxAbs) * drawH;

                p.fillColor = new Color(0.13f, 0.77f, 0.37f, 0.65f);
                p.BeginPath();
                p.MoveTo(new Vector2(cx - barW - 1f, baseY));
                p.LineTo(new Vector2(cx - 1f, baseY));
                p.LineTo(new Vector2(cx - 1f, baseY - hIn));
                p.LineTo(new Vector2(cx - barW - 1f, baseY - hIn));
                p.ClosePath();
                p.Fill();

                p.fillColor = new Color(0.94f, 0.27f, 0.27f, 0.60f);
                p.BeginPath();
                p.MoveTo(new Vector2(cx + 1f, baseY));
                p.LineTo(new Vector2(cx + barW + 1f, baseY));
                p.LineTo(new Vector2(cx + barW + 1f, baseY - hOut));
                p.LineTo(new Vector2(cx + 1f, baseY - hOut));
                p.ClosePath();
                p.Fill();
            }

            // Net cashflow amber line
            if (_points.Count >= 2)
            {
                p.strokeColor = new Color(0.96f, 0.62f, 0.04f, 0.95f);
                p.lineWidth = 2f;
                p.BeginPath();
                for (int i = 0; i < _points.Count; i++)
                {
                    float cx = padX + step * (i + 0.5f);
                    float normNet = Mathf.Clamp((_points[i].NetValue + maxAbs) / (2f * maxAbs), 0f, 1f);
                    float y = topPad + drawH * (1f - normNet);
                    if (i == 0) p.MoveTo(new Vector2(cx, y));
                    else p.LineTo(new Vector2(cx, y));
                }
                p.Stroke();
            }
        }
    }
}
