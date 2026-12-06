using System;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Tactics;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Interactive 2D Tactical Whiteboard showing map zones, T-side execute arrows, CT defensive setups,
    /// and click-to-target site selection.
    /// </summary>
    public sealed class TacticalBoardElement : VisualElement
    {
        private MapGraph _map;
        private MapTacticConfig _tactic;

        public event Action<MapZoneKind> ZoneClicked;

        public TacticalBoardElement()
        {
            style.minHeight = 250;
            style.flexGrow = 1;
            style.marginTop = 10;
            style.backgroundColor = new Color(0.05f, 0.08f, 0.12f);
            style.borderTopLeftRadius = 8;
            style.borderTopRightRadius = 8;
            style.borderBottomLeftRadius = 8;
            style.borderBottomRightRadius = 8;
            style.borderLeftWidth = 1;
            style.borderRightWidth = 1;
            style.borderTopWidth = 1;
            style.borderBottomWidth = 1;
            style.borderLeftColor = new Color(0.17f, 0.21f, 0.27f);
            style.borderRightColor = new Color(0.17f, 0.21f, 0.27f);
            style.borderTopColor = new Color(0.17f, 0.21f, 0.27f);
            style.borderBottomColor = new Color(0.17f, 0.21f, 0.27f);

            generateVisualContent += OnGenerateVisualContent;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
        }

        public void SetData(MapGraph map, MapTacticConfig tactic)
        {
            _map = map;
            _tactic = tactic;
            MarkDirtyRepaint();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (_map == null || contentRect.width <= 10f || contentRect.height <= 10f) return;

            float pad = 24f;
            float drawW = contentRect.width - pad * 2f;
            float drawH = contentRect.height - pad * 2f;

            MapZoneNode closest = null;
            float bestDist = 40f;
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                var px = new Vector2(pad + z.X * drawW, pad + (1f - z.Y) * drawH);
                float d = Vector2.Distance(evt.localPosition, px);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = z;
                }
            }

            if (closest != null)
            {
                ZoneClicked?.Invoke(closest.Kind);
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 10f || h <= 10f || _map == null) return;

            Painter2D p = ctx.painter2D;
            float pad = 24f;
            float drawW = w - pad * 2f;
            float drawH = h - pad * 2f;

            Vector2 ToPx(float nx, float ny) => new Vector2(pad + nx * drawW, pad + (1f - ny) * drawH);

            // Base edges
            p.strokeColor = new Color(0.25f, 0.32f, 0.42f, 0.65f);
            p.lineWidth = 2.5f;
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 a = ToPx(z.X, z.Y);
                for (int c = 0; c < z.ConnectedZoneIds.Count; c++)
                {
                    MapZoneNode t = _map.FindZone(z.ConnectedZoneIds[c]);
                    if (t == null) continue;
                    p.BeginPath();
                    p.MoveTo(a);
                    p.LineTo(ToPx(t.X, t.Y));
                    p.Stroke();
                }
            }

            // Tactical execute paths (T-side orange, CT-side blue)
            if (_tactic != null)
            {
                MapZoneNode tSpawn = _map.FindByKind(MapZoneKind.TSpawn);
                MapZoneNode mid = _map.FindByKind(MapZoneKind.Mid);
                MapZoneNode appA = _map.FindByKind(MapZoneKind.ApproachA);
                MapZoneNode appB = _map.FindByKind(MapZoneKind.ApproachB);
                MapZoneNode siteA = _map.FindByKind(MapZoneKind.SiteA);
                MapZoneNode siteB = _map.FindByKind(MapZoneKind.SiteB);
                MapZoneNode conn = _map.FindByKind(MapZoneKind.Connector);

                p.strokeColor = new Color(0.98f, 0.45f, 0.09f, 0.9f);
                p.lineWidth = 3.5f;
                p.BeginPath();
                switch (_tactic.DefaultCallT)
                {
                    case TacticalCallT.FastExecuteA:
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(appA.X, appA.Y));
                        p.LineTo(ToPx(siteA.X, siteA.Y));
                        break;
                    case TacticalCallT.FastExecuteB:
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(appB.X, appB.Y));
                        p.LineTo(ToPx(siteB.X, siteB.Y));
                        break;
                    case TacticalCallT.MidSplitA:
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(mid.X, mid.Y));
                        p.LineTo(ToPx(conn.X, conn.Y));
                        p.LineTo(ToPx(siteA.X, siteA.Y));
                        break;
                    case TacticalCallT.MidSplitB:
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(mid.X, mid.Y));
                        p.LineTo(ToPx(siteB.X, siteB.Y));
                        break;
                    default:
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(mid.X, mid.Y));
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(appA.X, appA.Y));
                        p.MoveTo(ToPx(tSpawn.X, tSpawn.Y));
                        p.LineTo(ToPx(appB.X, appB.Y));
                        break;
                }
                p.Stroke();

                // Utility circles scaled by UtilityPriority
                if (_tactic.UtilityPriority >= 40)
                {
                    p.fillColor = new Color(0.85f, 0.92f, 1f, 0.22f);
                    p.BeginPath();
                    p.Arc(ToPx(conn.X, conn.Y), 14f, 0f, 360f);
                    p.Arc(ToPx(mid.X, mid.Y), 14f, 0f, 360f);
                    p.Fill();
                }

                // CT setup ring highlights
                p.strokeColor = new Color(0.23f, 0.51f, 0.96f, 0.95f);
                p.lineWidth = 3f;
                p.BeginPath();
                if (_tactic.DefaultCallCT == TacticalCallCT.StackASite)
                {
                    p.Arc(ToPx(siteA.X, siteA.Y), 22f, 0f, 360f);
                }
                else if (_tactic.DefaultCallCT == TacticalCallCT.StackBSite)
                {
                    p.Arc(ToPx(siteB.X, siteB.Y), 22f, 0f, 360f);
                }
                else if (_tactic.DefaultCallCT == TacticalCallCT.AggressiveMid)
                {
                    p.Arc(ToPx(mid.X, mid.Y), 20f, 0f, 360f);
                }
                else
                {
                    p.Arc(ToPx(siteA.X, siteA.Y), 20f, 0f, 360f);
                    p.Arc(ToPx(siteB.X, siteB.Y), 20f, 0f, 360f);
                }
                p.Stroke();
            }

            // Zone nodes
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;
                p.fillColor = isSite ? new Color(0.96f, 0.62f, 0.04f, 0.45f) : new Color(0.18f, 0.25f, 0.34f, 0.95f);
                p.BeginPath();
                p.Arc(ToPx(z.X, z.Y), isSite ? 12f : 8f, 0f, 360f);
                p.Fill();
            }
        }
    }
}
