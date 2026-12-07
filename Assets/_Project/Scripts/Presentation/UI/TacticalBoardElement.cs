using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Tactics;

namespace CSManager.Presentation.UI
{
    public enum TacticalBoardLayer
    {
        Both = 0,
        TOnly = 1,
        CTOnly = 2
    }

    /// <summary>
    /// Interactive 2D Tactical Whiteboard with zone labels, hover highlights, directional execute arrows,
    /// utility indicators, CT setups, and optional custom radar texture background.
    /// </summary>
    public sealed class TacticalBoardElement : VisualElement
    {
        private MapGraph _map;
        private MapTacticConfig _tactic;
        private TacticalBoardLayer _layer = TacticalBoardLayer.Both;
        private string _hoveredZoneId;

        private readonly Image _radarBg;
        private readonly VisualElement _labelsOverlay;
        private readonly List<(string ZoneId, Label Label, float X, float Y)> _zoneLabels =
            new List<(string, Label, float, float)>();

        public event Action<MapZoneKind> ZoneClicked;

        public TacticalBoardElement()
        {
            style.minHeight = 290;
            style.flexGrow = 1;
            style.marginTop = 8;
            style.backgroundColor = new Color(0.04f, 0.06f, 0.10f);
            style.borderTopLeftRadius = 8;
            style.borderTopRightRadius = 8;
            style.borderBottomLeftRadius = 8;
            style.borderBottomRightRadius = 8;
            style.borderLeftWidth = 1;
            style.borderRightWidth = 1;
            style.borderTopWidth = 1;
            style.borderBottomWidth = 1;
            Color bCol = new Color(0.16f, 0.22f, 0.30f);
            style.borderLeftColor = bCol;
            style.borderRightColor = bCol;
            style.borderTopColor = bCol;
            style.borderBottomColor = bCol;
            style.overflow = Overflow.Hidden;

            _radarBg = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            _radarBg.style.position = Position.Absolute;
            _radarBg.style.left = 12;
            _radarBg.style.right = 12;
            _radarBg.style.top = 12;
            _radarBg.style.bottom = 12;
            _radarBg.style.opacity = 0.35f;
            _radarBg.AddToClassList("csm-hidden");
            Add(_radarBg);

            _labelsOverlay = new VisualElement { pickingMode = PickingMode.Ignore };
            _labelsOverlay.style.position = Position.Absolute;
            _labelsOverlay.style.left = 0;
            _labelsOverlay.style.right = 0;
            _labelsOverlay.style.top = 0;
            _labelsOverlay.style.bottom = 0;
            Add(_labelsOverlay);

            generateVisualContent += OnGenerateVisualContent;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (_hoveredZoneId != null)
                {
                    _hoveredZoneId = null;
                    MarkDirtyRepaint();
                }
            });
            RegisterCallback<GeometryChangedEvent>(_ => PositionZoneLabels());
        }

        public void SetLayer(TacticalBoardLayer layer)
        {
            _layer = layer;
            MarkDirtyRepaint();
        }

        public void SetData(MapGraph map, MapTacticConfig tactic)
        {
            bool mapChanged = _map == null || map == null || _map.MapId != map.MapId;
            _map = map;
            _tactic = tactic;

            if (mapChanged)
            {
                RebuildZoneLabels();
                Texture2D customBg = map != null ? UiArtRegistry.TryGetMapRadar(map.MapId) : null;
                Texture2D bg = customBg != null ? customBg : (map != null ? MapBlueprintRenderer.GetOrBuild(map) : null);
                if (bg != null)
                {
                    _radarBg.image = bg;
                    _radarBg.style.opacity = customBg != null ? 0.65f : 0.92f;
                    _radarBg.RemoveFromClassList("csm-hidden");
                }
                else
                {
                    _radarBg.AddToClassList("csm-hidden");
                }
            }

            MarkDirtyRepaint();
        }

        private void RebuildZoneLabels()
        {
            _labelsOverlay.Clear();
            _zoneLabels.Clear();
            if (_map == null) return;

            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;
                bool isSpawn = z.Kind == MapZoneKind.TSpawn || z.Kind == MapZoneKind.CTSpawn;
                bool isMid = z.Kind == MapZoneKind.Mid;
                bool hasStrongRelief = Mathf.Abs(z.Elevation) >= 0.45f;
                if (!isSite && !isSpawn && !isMid && !hasStrongRelief && z.Kind != MapZoneKind.ApproachA && z.Kind != MapZoneKind.ApproachB)
                    continue;

                string elevTag = z.Elevation >= 0.45f ? " ▲" : (z.Elevation <= -0.45f ? " ▼" : string.Empty);
                var lbl = new Label(z.DisplayName + elevTag) { pickingMode = PickingMode.Ignore };
                lbl.style.position = Position.Absolute;
                lbl.style.fontSize = isSite ? 10 : 8.5f;
                lbl.style.color = new StyleColor(isSite
                    ? new Color(0.99f, 0.80f, 0.25f)
                    : (z.Elevation <= -0.45f ? new Color(0.49f, 0.83f, 0.99f) : new Color(0.75f, 0.82f, 0.90f)));
                lbl.style.backgroundColor = new StyleColor(new Color(0.04f, 0.06f, 0.09f, 0.78f));
                lbl.style.paddingLeft = 4;
                lbl.style.paddingRight = 4;
                lbl.style.paddingTop = 1;
                lbl.style.paddingBottom = 1;
                lbl.style.borderTopLeftRadius = 3;
                lbl.style.borderTopRightRadius = 3;
                lbl.style.borderBottomLeftRadius = 3;
                lbl.style.borderBottomRightRadius = 3;
                lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
                UiFonts.ApplyMono(lbl, bold: isSite);

                _labelsOverlay.Add(lbl);
                _zoneLabels.Add((z.Id, lbl, z.X, z.Y));
            }

            PositionZoneLabels();
        }

        private void GetSquareViewport(out float ox, out float oy, out float side)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            float pad = 12f;
            side = Mathf.Max(40f, Mathf.Min(w - pad * 2f, h - pad * 2f));
            ox = (w - side) * 0.5f;
            oy = (h - side) * 0.5f;
        }

        private void PositionZoneLabels()
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 20f) return;

            GetSquareViewport(out float ox, out float oy, out float side);
            _radarBg.style.left = ox;
            _radarBg.style.top = oy;
            _radarBg.style.width = side;
            _radarBg.style.height = side;

            for (int i = 0; i < _zoneLabels.Count; i++)
            {
                (_, Label lbl, float nx, float ny) = _zoneLabels[i];
                float px = ox + nx * side;
                float py = oy + (1f - ny) * side;
                lbl.style.left = px - 42f;
                lbl.style.top = py + 11f;
                lbl.style.width = 84f;
            }
        }

        private MapZoneNode FindClosestZone(Vector2 localPos)
        {
            if (_map == null || contentRect.width <= 20f || contentRect.height <= 20f) return null;
            GetSquareViewport(out float ox, out float oy, out float side);

            MapZoneNode closest = null;
            float bestDist = 42f;
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                var px = new Vector2(ox + z.X * side, oy + (1f - z.Y) * side);
                float d = Vector2.Distance(localPos, px);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = z;
                }
            }
            return closest;
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            MapZoneNode closest = FindClosestZone(evt.localPosition);
            string nextId = closest?.Id;
            if (nextId != _hoveredZoneId)
            {
                _hoveredZoneId = nextId;
                MarkDirtyRepaint();
            }
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            MapZoneNode closest = FindClosestZone(evt.localPosition);
            if (closest != null)
            {
                ZoneClicked?.Invoke(closest.Kind);
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 20f || _map == null) return;

            PositionZoneLabels();

            Painter2D p = ctx.painter2D;
            GetSquareViewport(out float ox, out float oy, out float side);

            Vector2 ToPx(float nx, float ny) => new Vector2(ox + nx * side, oy + (1f - ny) * side);

            // Subtle waypoint lanes overlay
            p.strokeColor = new Color(0.50f, 0.65f, 0.85f, 0.16f);
            p.lineWidth = 1.4f;
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 a = ToPx(z.X, z.Y);
                for (int c = 0; c < z.ConnectedZoneIds.Count; c++)
                {
                    MapZoneNode t = _map.FindZone(z.ConnectedZoneIds[c]);
                    if (t == null || string.CompareOrdinal(z.Id, t.Id) > 0) continue;
                    p.BeginPath();
                    p.MoveTo(a);
                    p.LineTo(ToPx(t.X, t.Y));
                    p.Stroke();
                }
            }

            if (_tactic != null)
            {
                MapZoneNode tSpawn = _map.FindByKind(MapZoneKind.TSpawn);
                MapZoneNode mid = _map.FindByKind(MapZoneKind.Mid);
                MapZoneNode appA = _map.FindByKind(MapZoneKind.ApproachA);
                MapZoneNode appB = _map.FindByKind(MapZoneKind.ApproachB);
                MapZoneNode siteA = _map.FindByKind(MapZoneKind.SiteA);
                MapZoneNode siteB = _map.FindByKind(MapZoneKind.SiteB);
                MapZoneNode conn = _map.FindByKind(MapZoneKind.Connector);

                if (_layer == TacticalBoardLayer.Both || _layer == TacticalBoardLayer.TOnly)
                {
                    Color tColor = new Color(0.98f, 0.50f, 0.14f, 0.92f);
                    switch (_tactic.DefaultCallT)
                    {
                        case TacticalCallT.FastExecuteA:
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(appA.X, appA.Y), tColor, 3.2f);
                            DrawArrow(p, ToPx(appA.X, appA.Y), ToPx(siteA.X, siteA.Y), tColor, 3.2f);
                            break;
                        case TacticalCallT.FastExecuteB:
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(appB.X, appB.Y), tColor, 3.2f);
                            DrawArrow(p, ToPx(appB.X, appB.Y), ToPx(siteB.X, siteB.Y), tColor, 3.2f);
                            break;
                        case TacticalCallT.MidSplitA:
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(mid.X, mid.Y), tColor, 3.2f);
                            DrawArrow(p, ToPx(mid.X, mid.Y), ToPx(conn.X, conn.Y), tColor, 3.2f);
                            DrawArrow(p, ToPx(conn.X, conn.Y), ToPx(siteA.X, siteA.Y), tColor, 3.2f);
                            break;
                        case TacticalCallT.MidSplitB:
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(mid.X, mid.Y), tColor, 3.2f);
                            DrawArrow(p, ToPx(mid.X, mid.Y), ToPx(siteB.X, siteB.Y), tColor, 3.2f);
                            break;
                        case TacticalCallT.FakeAThenB:
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(appA.X, appA.Y), new Color(0.98f, 0.50f, 0.14f, 0.45f), 2.4f);
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(appB.X, appB.Y), tColor, 3.2f);
                            DrawArrow(p, ToPx(appB.X, appB.Y), ToPx(siteB.X, siteB.Y), tColor, 3.2f);
                            break;
                        default:
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(mid.X, mid.Y), tColor, 2.5f);
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(appA.X, appA.Y), tColor, 2.5f);
                            DrawArrow(p, ToPx(tSpawn.X, tSpawn.Y), ToPx(appB.X, appB.Y), tColor, 2.5f);
                            break;
                    }

                    if (_tactic.UtilityPriority >= 40)
                    {
                        float utilR = Mathf.Lerp(10f, 18f, (_tactic.UtilityPriority - 40f) / 60f);
                        p.fillColor = new Color(0.75f, 0.88f, 1f, 0.22f);
                        p.strokeColor = new Color(0.75f, 0.88f, 1f, 0.55f);
                        p.lineWidth = 1.2f;

                        Vector2 cPt = ToPx(conn.X, conn.Y);
                        Vector2 mPt = ToPx(mid.X, mid.Y);
                        p.BeginPath(); p.Arc(cPt, utilR, 0f, 360f); p.Fill(); p.Stroke();
                        p.BeginPath(); p.Arc(mPt, utilR, 0f, 360f); p.Fill(); p.Stroke();
                    }
                }

                if (_layer == TacticalBoardLayer.Both || _layer == TacticalBoardLayer.CTOnly)
                {
                    p.strokeColor = new Color(0.22f, 0.74f, 0.97f, 0.95f);
                    p.lineWidth = 3f;
                    if (_tactic.DefaultCallCT == TacticalCallCT.StackASite)
                    {
                        p.BeginPath(); p.Arc(ToPx(siteA.X, siteA.Y), 24f, 0f, 360f); p.Stroke();
                    }
                    else if (_tactic.DefaultCallCT == TacticalCallCT.StackBSite)
                    {
                        p.BeginPath(); p.Arc(ToPx(siteB.X, siteB.Y), 24f, 0f, 360f); p.Stroke();
                    }
                    else if (_tactic.DefaultCallCT == TacticalCallCT.AggressiveMid)
                    {
                        p.BeginPath(); p.Arc(ToPx(mid.X, mid.Y), 22f, 0f, 360f); p.Stroke();
                    }
                    else
                    {
                        p.BeginPath(); p.Arc(ToPx(siteA.X, siteA.Y), 22f, 0f, 360f); p.Stroke();
                        p.BeginPath(); p.Arc(ToPx(siteB.X, siteB.Y), 22f, 0f, 360f); p.Stroke();
                    }
                }
            }

            // Zone nodes
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 pt = ToPx(z.X, z.Y);
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;
                bool isHovered = z.Id == _hoveredZoneId;

                if (isHovered)
                {
                    p.strokeColor = new Color(1f, 1f, 1f, 0.85f);
                    p.lineWidth = 2f;
                    p.BeginPath();
                    p.Arc(pt, isSite ? 18f : 14f, 0f, 360f);
                    p.Stroke();
                }

                p.fillColor = isSite
                    ? new Color(0.96f, 0.62f, 0.04f, 0.85f)
                    : (z.Kind == MapZoneKind.TSpawn
                        ? new Color(0.98f, 0.45f, 0.09f, 0.90f)
                        : (z.Kind == MapZoneKind.CTSpawn ? new Color(0.22f, 0.74f, 0.97f, 0.90f) : new Color(0.20f, 0.28f, 0.38f, 0.95f)));

                p.BeginPath();
                p.Arc(pt, isSite ? 11f : 8f, 0f, 360f);
                p.Fill();
            }
        }

        private static void DrawArrow(Painter2D p, Vector2 from, Vector2 to, Color color, float width)
        {
            Vector2 dir = to - from;
            float len = dir.magnitude;
            if (len < 12f) return;
            dir /= len;

            Vector2 end = to - dir * 13f;
            Vector2 start = from + dir * 10f;

            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(start);
            p.LineTo(end);
            p.Stroke();

            Vector2 perp = new Vector2(-dir.y, dir.x);
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(end);
            p.LineTo(end - dir * 9f + perp * 5f);
            p.LineTo(end - dir * 9f - perp * 5f);
            p.ClosePath();
            p.Fill();
        }
    }
}
