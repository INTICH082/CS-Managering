using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.MatchEngine;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Broadcast-grade CS2 2D Match Viewer rendered via UI Toolkit Painter2D + topographic relief texture.
    /// Features 1:1 locked radar aspect ratio, multi-level relief elevation/depression shading,
    /// BFS corridor movement, player FOV cones, HP rings, weapon/C4 tags, flying &amp; bloomed grenades
    /// (Smoke/Molotov/Flash/HE), kill tracers, planted C4 countdown ring, and live CT/T side HUD cards.
    /// </summary>
    public sealed class MatchViewer2DElement : VisualElement
    {
        private MapGraph _map;
        private RoundRecord _round;
        private List<PlayerMatchStats> _allPlayers;
        private string _teamAId;
        private float _playbackSeconds;
        private string _povPlayerId;

        private readonly Image _radarBg;
        private readonly VisualElement _overlayLayer;
        private readonly VisualElement _hudLeftCol;
        private readonly VisualElement _hudRightCol;
        private readonly List<(Label Label, float X, float Y)> _zoneLabels = new List<(Label, float, float)>();
        private readonly Dictionary<string, Label> _playerNameLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private string _lastMapId;

        private sealed class PlayerMarker
        {
            public string PlayerId;
            public string Nickname;
            public bool IsT;
            public bool Alive;
            public int Hp;
            public bool HasBomb;
            public string WeaponName;
            public float X;
            public float Y;
            public float PrevX;
            public float PrevY;
            public float MoveStartSec;
            public float MoveEndSec;
            public float HeadingRad;
        }

        public MatchViewer2DElement()
        {
            style.minHeight = 360;
            style.flexGrow = 1;
            style.backgroundColor = new Color(0.035f, 0.05f, 0.085f);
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
            _radarBg.style.borderTopLeftRadius = 4;
            _radarBg.style.borderTopRightRadius = 4;
            _radarBg.style.borderBottomLeftRadius = 4;
            _radarBg.style.borderBottomRightRadius = 4;
            _radarBg.AddToClassList("csm-hidden");
            Add(_radarBg);

            _overlayLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            _overlayLayer.style.position = Position.Absolute;
            _overlayLayer.style.left = 0;
            _overlayLayer.style.right = 0;
            _overlayLayer.style.top = 0;
            _overlayLayer.style.bottom = 0;
            Add(_overlayLayer);

            _hudLeftCol = CreateSideHudColumn(isLeft: true);
            _hudRightCol = CreateSideHudColumn(isLeft: false);
            Add(_hudLeftCol);
            Add(_hudRightCol);

            generateVisualContent += OnGenerateVisualContent;
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        private static VisualElement CreateSideHudColumn(bool isLeft)
        {
            var col = new VisualElement { pickingMode = PickingMode.Ignore };
            col.style.position = Position.Absolute;
            if (isLeft) col.style.left = 8;
            else col.style.right = 8;
            col.style.top = 12;
            col.style.width = 124;
            return col;
        }

        public void SetFrame(
            MapGraph map,
            RoundRecord round,
            List<PlayerMatchStats> allPlayers,
            string teamAId,
            float playbackSeconds,
            string povPlayerId)
        {
            _map = map;
            _round = round;
            _allPlayers = allPlayers;
            _teamAId = teamAId;
            _playbackSeconds = playbackSeconds;
            _povPlayerId = povPlayerId;

            if (_map != null && _map.MapId != _lastMapId)
            {
                _lastMapId = _map.MapId;
                RebuildMapOverlays();
            }

            MarkDirtyRepaint();
        }

        private void RebuildMapOverlays()
        {
            _overlayLayer.Clear();
            _zoneLabels.Clear();
            _playerNameLabels.Clear();

            if (_map == null) return;

            Texture2D customBg = UiArtRegistry.TryGetMapRadar(_map.MapId);
            Texture2D radarTex = customBg != null ? customBg : MapBlueprintRenderer.GetOrBuild(_map);
            if (radarTex != null)
            {
                _radarBg.image = radarTex;
                _radarBg.style.opacity = customBg != null ? 0.70f : 0.96f;
                _radarBg.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _radarBg.AddToClassList("csm-hidden");
            }

            // Show clear landmark callouts + vertical relief indicators (+ / -) without clutter
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;
                bool isSpawn = z.Kind == MapZoneKind.TSpawn || z.Kind == MapZoneKind.CTSpawn;
                bool isHighOrLow = Mathf.Abs(z.Elevation) >= 0.40f;
                if (!isSite && !isSpawn && !isHighOrLow && z.Kind != MapZoneKind.Mid) continue;

                string elevTag = z.Elevation >= 0.45f ? " ▲" : (z.Elevation <= -0.45f ? " ▼" : string.Empty);
                string shortText = (isSite ? z.DisplayName.ToUpperInvariant() : z.DisplayName) + elevTag;

                var lbl = new Label(shortText) { pickingMode = PickingMode.Ignore };
                lbl.style.position = Position.Absolute;
                lbl.style.fontSize = isSite ? 10f : 8.5f;
                Color col = isSite
                    ? new Color(0.99f, 0.80f, 0.25f, 0.96f)
                    : (z.Elevation <= -0.45f
                        ? new Color(0.49f, 0.83f, 0.99f, 0.90f)
                        : (z.Elevation >= 0.45f ? new Color(0.99f, 0.78f, 0.48f, 0.90f) : new Color(0.75f, 0.83f, 0.92f, 0.85f)));
                lbl.style.color = new StyleColor(col);
                lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
                lbl.style.paddingLeft = 4;
                lbl.style.paddingRight = 4;
                lbl.style.paddingTop = 1;
                lbl.style.paddingBottom = 1;
                lbl.style.backgroundColor = new StyleColor(new Color(0.03f, 0.05f, 0.08f, 0.72f));
                lbl.style.borderTopLeftRadius = 3;
                lbl.style.borderTopRightRadius = 3;
                lbl.style.borderBottomLeftRadius = 3;
                lbl.style.borderBottomRightRadius = 3;
                UiFonts.ApplyMono(lbl, bold: isSite);

                _overlayLayer.Add(lbl);
                _zoneLabels.Add((lbl, z.X, z.Y));
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 20f || _map == null) return;

            Painter2D p = ctx.painter2D;

            // Strict 1:1 square centered radar viewport so CS2 floorplans never stretch
            float pad = 10f;
            float side = Mathf.Max(60f, Mathf.Min(w - pad * 2f, h - pad * 2f));
            float ox = (w - side) * 0.5f;
            float oy = (h - side) * 0.5f;

            _radarBg.style.left = ox;
            _radarBg.style.top = oy;
            _radarBg.style.width = side;
            _radarBg.style.height = side;

            Vector2 ToPx(float nx, float ny) => new Vector2(ox + nx * side, oy + (1f - ny) * side);

            // Position landmark & elevation labels aligned to the square radar
            for (int i = 0; i < _zoneLabels.Count; i++)
            {
                (Label lbl, float zx, float zy) = _zoneLabels[i];
                Vector2 pt = ToPx(zx, zy);
                lbl.style.left = pt.x - 44f;
                lbl.style.top = pt.y + 8f;
                lbl.style.width = 88f;
            }

            // 1. Subtle waypoint route lines overlay
            p.strokeColor = new Color(0.55f, 0.70f, 0.88f, 0.14f);
            p.lineWidth = 1.1f;
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 a = ToPx(z.X, z.Y);
                for (int c = 0; c < z.ConnectedZoneIds.Count; c++)
                {
                    MapZoneNode target = _map.FindZone(z.ConnectedZoneIds[c]);
                    if (target == null || string.CompareOrdinal(z.Id, target.Id) > 0) continue;
                    p.BeginPath();
                    p.MoveTo(a);
                    p.LineTo(ToPx(target.X, target.Y));
                    p.Stroke();
                }
            }

            // 2. Elevation contour node markers
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 pt = ToPx(z.X, z.Y);
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;
                if (isSite)
                {
                    p.strokeColor = new Color(0.96f, 0.62f, 0.04f, 0.78f);
                    p.lineWidth = 1.8f;
                    p.BeginPath();
                    p.Arc(pt, 14f, 0f, 360f);
                    p.Stroke();
                }
                else
                {
                    p.fillColor = z.Elevation >= 0.4f
                        ? new Color(0.98f, 0.72f, 0.25f, 0.45f)
                        : (z.Elevation <= -0.4f ? new Color(0.22f, 0.74f, 0.97f, 0.45f) : new Color(0.65f, 0.75f, 0.88f, 0.28f));
                    p.BeginPath();
                    p.Arc(pt, 3f, 0f, 360f);
                    p.Fill();
                }
            }

            if (_round == null || _allPlayers == null)
            {
                UpdateSideHud(null, ox, w - (ox + side));
                return;
            }

            // 3. Initialize markers at spawns
            var markers = new Dictionary<string, PlayerMarker>(StringComparer.Ordinal);
            MapZoneNode tSpawn = _map.FindByKind(MapZoneKind.TSpawn);
            MapZoneNode ctSpawn = _map.FindByKind(MapZoneKind.CTSpawn);
            MapZoneNode mid = _map.FindByKind(MapZoneKind.Mid);

            for (int i = 0; i < _allPlayers.Count; i++)
            {
                PlayerMatchStats st = _allPlayers[i];
                bool isTeamA = string.Equals(st.TeamId, _teamAId, StringComparison.Ordinal);
                bool isT = isTeamA ? _round.TeamASide == MatchSide.T : _round.TeamASide == MatchSide.CT;
                MapZoneNode spawn = isT ? tSpawn : ctSpawn;
                float slotOffsetX = ((i % 5) - 2) * 0.015f;
                float slotOffsetY = ((i % 2) == 0 ? 1 : -1) * 0.012f;
                float sx = Mathf.Clamp01(spawn.X + slotOffsetX);
                float sy = Mathf.Clamp01(spawn.Y + slotOffsetY);
                float initAngle = mid != null ? Mathf.Atan2(-(mid.Y - sy), mid.X - sx) : 0f;

                markers[st.PlayerId] = new PlayerMarker
                {
                    PlayerId = st.PlayerId,
                    Nickname = st.PlayerNickname,
                    IsT = isT,
                    Alive = true,
                    Hp = 100,
                    WeaponName = isT ? "Glock" : "USP-S",
                    X = sx,
                    Y = sy,
                    PrevX = sx,
                    PrevY = sy,
                    HeadingRad = initAngle
                };
            }

            bool bombPlanted = false;
            Vector2 bombPos = Vector2.zero;
            float bombPlantSec = 0f;

            // 4. Replay events with multi-hop path interpolation, flying projectiles, blooms, & kill tracers
            for (int e = 0; e < _round.Events.Count; e++)
            {
                MatchEvent ev = _round.Events[e];
                if (ev.RoundSecondsElapsed > _playbackSeconds) break;

                if (ev.EventType == MatchEventType.ZoneMove && !string.IsNullOrEmpty(ev.ActorPlayerId) && markers.TryGetValue(ev.ActorPlayerId, out PlayerMarker mover))
                {
                    int hash = Math.Abs(ev.ActorPlayerId.GetHashCode());
                    float targetX = Mathf.Clamp01(ev.X + ((hash % 5) - 2) * 0.011f);
                    float targetY = Mathf.Clamp01(ev.Y + (((hash / 5) % 3) - 1) * 0.011f);

                    Vector2 curAtEvent = GetInterpolatedNormPos(mover, ev.RoundSecondsElapsed);
                    mover.PrevX = curAtEvent.x;
                    mover.PrevY = curAtEvent.y;
                    mover.X = targetX;
                    mover.Y = targetY;
                    mover.MoveStartSec = ev.RoundSecondsElapsed;
                    mover.MoveEndSec = ev.RoundSecondsElapsed + 1.15f;
                    mover.HasBomb = ev.HasBomb;
                    if (ev.ActorHp > 0) mover.Hp = ev.ActorHp;
                    if (!string.IsNullOrEmpty(ev.WeaponName)) mover.WeaponName = ev.WeaponName;

                    float dx = targetX - mover.PrevX;
                    float dy = targetY - mover.PrevY;
                    if (dx * dx + dy * dy > 0.0001f)
                    {
                        mover.HeadingRad = Mathf.Atan2(-dy, dx);
                    }
                }
                else if (ev.EventType == MatchEventType.UtilityThrown)
                {
                    float age = _playbackSeconds - ev.RoundSecondsElapsed;
                    string util = (ev.WeaponName ?? ev.Description ?? string.Empty).ToLowerInvariant();
                    Vector2 uPos = ToPx(ev.X, ev.Y);

                    // Flying grenade arc (0.0 .. 0.85s)
                    if (ev.HasFrom && age >= 0f && age <= 0.85f)
                    {
                        Vector2 fPos = ToPx(ev.FromX, ev.FromY);
                        float t = Mathf.Clamp01(age / 0.85f);
                        Vector2 curNade = Vector2.Lerp(fPos, uPos, t) + Vector2.up * (-Mathf.Sin(t * Mathf.PI) * 14f);
                        p.strokeColor = new Color(0.85f, 0.92f, 1f, 0.45f);
                        p.lineWidth = 1.2f;
                        p.BeginPath(); p.MoveTo(fPos); p.LineTo(curNade); p.Stroke();
                        p.fillColor = Color.white;
                        p.BeginPath(); p.Arc(curNade, 3.2f, 0f, 360f); p.Fill();
                    }

                    if (age >= 0.45f)
                    {
                        float bloomAge = age - 0.45f;
                        if (util.Contains("smoke") && bloomAge <= 12.0f)
                        {
                            float alpha = Mathf.Clamp01(1f - bloomAge / 12.0f) * 0.46f;
                            p.fillColor = new Color(0.72f, 0.82f, 0.92f, alpha);
                            p.strokeColor = new Color(0.86f, 0.93f, 1f, alpha * 1.4f);
                            p.lineWidth = 1.8f;
                            p.BeginPath(); p.Arc(uPos, 21f, 0f, 360f); p.Fill(); p.Stroke();
                            p.fillColor = new Color(0.85f, 0.91f, 0.98f, alpha * 0.55f);
                            p.BeginPath(); p.Arc(uPos + new Vector2(-4f, -3f), 13f, 0f, 360f); p.Fill();
                        }
                        else if ((util.Contains("molotov") || util.Contains("incendiary")) && bloomAge <= 6.5f)
                        {
                            float alpha = Mathf.Clamp01(1f - bloomAge / 6.5f) * 0.50f;
                            float pulseR = 16f + Mathf.PingPong(_playbackSeconds * 6f, 3.5f);
                            p.fillColor = new Color(0.98f, 0.36f, 0.08f, alpha);
                            p.strokeColor = new Color(1f, 0.72f, 0.16f, alpha * 1.45f);
                            p.lineWidth = 2f;
                            p.BeginPath(); p.Arc(uPos, pulseR, 0f, 360f); p.Fill(); p.Stroke();
                        }
                        else if (util.Contains("flash") && bloomAge <= 2.2f)
                        {
                            float alpha = Mathf.Clamp01(1f - bloomAge / 2.2f) * 0.75f;
                            p.fillColor = new Color(1f, 0.98f, 0.78f, alpha * 0.35f);
                            p.strokeColor = new Color(1f, 0.96f, 0.58f, alpha);
                            p.lineWidth = 2.2f;
                            p.BeginPath(); p.Arc(uPos, 8f + bloomAge * 10f, 0f, 360f); p.Fill(); p.Stroke();
                        }
                        else if (bloomAge <= 2.4f) // HE Grenade
                        {
                            float alpha = Mathf.Clamp01(1f - bloomAge / 2.4f) * 0.68f;
                            p.strokeColor = new Color(0.96f, 0.32f, 0.25f, alpha);
                            p.lineWidth = 2.4f;
                            p.BeginPath(); p.Arc(uPos, 10f + bloomAge * 9f, 0f, 360f); p.Stroke();
                        }
                    }
                }
                else if (ev.EventType == MatchEventType.BombPlanted)
                {
                    bombPlanted = true;
                    bombPlantSec = ev.RoundSecondsElapsed;
                    bombPos = ToPx(ev.X, ev.Y);
                    foreach (PlayerMarker pm in markers.Values) pm.HasBomb = false;
                }
                else if (ev.EventType == MatchEventType.BombDefused)
                {
                    bombPlanted = false;
                }
                else if (ev.EventType == MatchEventType.Kill)
                {
                    if (!string.IsNullOrEmpty(ev.TargetPlayerId) && markers.TryGetValue(ev.TargetPlayerId, out PlayerMarker dead))
                    {
                        dead.Alive = false;
                        dead.Hp = 0;
                        dead.HasBomb = false;
                        dead.X = ev.X;
                        dead.Y = ev.Y;
                        dead.MoveEndSec = 0f;
                    }

                    if (!string.IsNullOrEmpty(ev.ActorPlayerId) && markers.TryGetValue(ev.ActorPlayerId, out PlayerMarker killer))
                    {
                        if (ev.ActorHp > 0) killer.Hp = ev.ActorHp;
                        if (!string.IsNullOrEmpty(ev.WeaponName)) killer.WeaponName = ev.WeaponName;

                        Vector2 kPt = GetInterpolatedPx(killer, ToPx);
                        Vector2 vPt = ToPx(ev.X, ev.Y);
                        Vector2 aimDelta = vPt - kPt;
                        if (aimDelta.sqrMagnitude > 4f)
                        {
                            killer.HeadingRad = Mathf.Atan2(aimDelta.y, aimDelta.x);
                        }

                        if ((_playbackSeconds - ev.RoundSecondsElapsed) <= 2.6f)
                        {
                            Color tracerCol = ev.IsHeadshot
                                ? new Color(0.98f, 0.80f, 0.22f, 0.95f)
                                : new Color(0.95f, 0.28f, 0.28f, 0.88f);
                            p.strokeColor = tracerCol;
                            p.lineWidth = ev.IsHeadshot ? 2.4f : 1.8f;
                            p.BeginPath();
                            p.MoveTo(kPt);
                            p.LineTo(vPt);
                            p.Stroke();
                        }
                    }
                }
            }

            // 5. Planted C4 timer ring
            if (bombPlanted)
            {
                float c4Elapsed = Mathf.Max(0f, _playbackSeconds - bombPlantSec);
                float c4Frac = Mathf.Clamp01(1f - c4Elapsed / 40f);
                float pulse = 11f + Mathf.PingPong(_playbackSeconds * 8f, 6f);

                p.fillColor = new Color(0.94f, 0.16f, 0.16f, 0.95f);
                p.BeginPath(); p.Arc(bombPos, 6.5f, 0f, 360f); p.Fill();

                p.strokeColor = new Color(0.98f, 0.28f, 0.22f, 0.72f);
                p.lineWidth = 2f;
                p.BeginPath(); p.Arc(bombPos, pulse, 0f, 360f); p.Stroke();

                // C4 countdown progress arc
                p.strokeColor = new Color(0.98f, 0.75f, 0.14f, 0.92f);
                p.lineWidth = 2.4f;
                p.BeginPath(); p.Arc(bombPos, 15f, -90f, -90f + 360f * c4Frac); p.Stroke();
            }

            // 6. Player FOV cones, HP rings, dots, C4 badge, & name/weapon tags
            foreach (PlayerMarker m in markers.Values)
            {
                Vector2 pos = m.Alive ? GetInterpolatedPx(m, ToPx) : ToPx(m.X, m.Y);
                Label nameLbl = GetOrCreateNameLabel(m.PlayerId);

                if (!m.Alive)
                {
                    nameLbl.AddToClassList("csm-hidden");
                    p.strokeColor = new Color(0.50f, 0.54f, 0.62f, 0.72f);
                    p.lineWidth = 2f;
                    p.BeginPath();
                    p.MoveTo(pos + new Vector2(-4f, -4f));
                    p.LineTo(pos + new Vector2(4f, 4f));
                    p.MoveTo(pos + new Vector2(4f, -4f));
                    p.LineTo(pos + new Vector2(-4f, 4f));
                    p.Stroke();
                    continue;
                }

                // Sight FOV Cone
                float deg = m.HeadingRad * Mathf.Rad2Deg;
                Color sideColor = m.IsT ? new Color(0.98f, 0.48f, 0.12f) : new Color(0.22f, 0.68f, 0.96f);
                p.fillColor = new Color(sideColor.r, sideColor.g, sideColor.b, 0.17f);
                p.BeginPath();
                p.MoveTo(pos);
                p.Arc(pos, 26f, deg - 22f, deg + 22f);
                p.ClosePath();
                p.Fill();

                // HP arc around player dot
                float hpFrac = Mathf.Clamp01(m.Hp / 100f);
                Color hpCol = m.Hp > 60 ? new Color(0.13f, 0.77f, 0.37f) : (m.Hp > 25 ? new Color(0.96f, 0.68f, 0.10f) : new Color(0.94f, 0.25f, 0.25f));
                p.strokeColor = hpCol;
                p.lineWidth = 2.0f;
                p.BeginPath();
                p.Arc(pos, 8.2f, -90f, -90f + 360f * hpFrac);
                p.Stroke();

                // Player core dot
                p.fillColor = sideColor;
                p.BeginPath(); p.Arc(pos, 6.2f, 0f, 360f); p.Fill();
                p.strokeColor = Color.white;
                p.lineWidth = 1.2f;
                p.BeginPath(); p.Arc(pos, 6.2f, 0f, 360f); p.Stroke();

                // Bomb carrier indicator
                if (m.HasBomb)
                {
                    p.fillColor = new Color(0.98f, 0.78f, 0.12f);
                    p.BeginPath(); p.Arc(pos + new Vector2(6f, -6f), 3.2f, 0f, 360f); p.Fill();
                }

                if (!string.IsNullOrEmpty(_povPlayerId) && string.Equals(m.PlayerId, _povPlayerId, StringComparison.Ordinal))
                {
                    p.strokeColor = new Color(0.98f, 0.78f, 0.15f);
                    p.lineWidth = 2.2f;
                    p.BeginPath(); p.Arc(pos, 11.5f, 0f, 360f); p.Stroke();
                }

                string shortWpn = AbbrevWeapon(m.WeaponName);
                nameLbl.text = string.IsNullOrEmpty(shortWpn) ? m.Nickname : $"{m.Nickname} [{shortWpn}]";
                nameLbl.RemoveFromClassList("csm-hidden");
                nameLbl.style.left = pos.x - 48f;
                nameLbl.style.top = pos.y - 22f;
                nameLbl.style.color = new StyleColor(m.IsT ? new Color(1f, 0.82f, 0.62f) : new Color(0.76f, 0.91f, 1f));
            }

            UpdateSideHud(markers, ox, w - (ox + side));
        }

        private void UpdateSideHud(Dictionary<string, PlayerMarker> markers, float leftGutter, float rightGutter)
        {
            _hudLeftCol.Clear();
            _hudRightCol.Clear();

            if (markers == null || leftGutter < 126f || rightGutter < 126f) return;

            _hudLeftCol.style.width = Mathf.Min(142f, leftGutter - 12f);
            _hudRightCol.style.width = Mathf.Min(142f, rightGutter - 12f);

            foreach (PlayerMarker m in markers.Values)
            {
                VisualElement targetCol = m.IsT ? _hudRightCol : _hudLeftCol;
                var card = new VisualElement { pickingMode = PickingMode.Ignore };
                card.style.backgroundColor = new StyleColor(m.Alive ? new Color(0.06f, 0.09f, 0.14f, 0.88f) : new Color(0.04f, 0.06f, 0.09f, 0.45f));
                card.style.borderLeftWidth = 2.5f;
                card.style.borderLeftColor = new StyleColor(m.Alive
                    ? (m.IsT ? new Color(0.98f, 0.50f, 0.14f) : new Color(0.22f, 0.72f, 0.96f))
                    : new Color(0.32f, 0.36f, 0.44f));
                card.style.borderTopLeftRadius = 4;
                card.style.borderTopRightRadius = 4;
                card.style.borderBottomLeftRadius = 4;
                card.style.borderBottomRightRadius = 4;
                card.style.paddingLeft = 5;
                card.style.paddingRight = 5;
                card.style.paddingTop = 3;
                card.style.paddingBottom = 3;
                card.style.marginBottom = 4;

                var topRow = new VisualElement { pickingMode = PickingMode.Ignore };
                topRow.style.flexDirection = FlexDirection.Row;
                topRow.style.justifyContent = Justify.SpaceBetween;

                string c4 = m.HasBomb && m.Alive ? " [C4]" : string.Empty;
                var nLbl = new Label(m.Nickname + c4) { pickingMode = PickingMode.Ignore };
                nLbl.style.fontSize = 10;
                nLbl.style.color = new StyleColor(m.Alive ? new Color(0.92f, 0.95f, 0.99f) : new Color(0.50f, 0.55f, 0.62f));
                UiFonts.ApplyBodyBold(nLbl);

                var hpLbl = new Label(m.Alive ? $"{m.Hp}" : "DEAD") { pickingMode = PickingMode.Ignore };
                hpLbl.style.fontSize = 9.5f;
                hpLbl.style.color = new StyleColor(m.Alive
                    ? (m.Hp > 60 ? new Color(0.35f, 0.88f, 0.52f) : (m.Hp > 25 ? new Color(0.98f, 0.74f, 0.22f) : new Color(0.95f, 0.35f, 0.35f)))
                    : new Color(0.55f, 0.40f, 0.40f));
                UiFonts.ApplyMono(hpLbl, bold: true);

                topRow.Add(nLbl);
                topRow.Add(hpLbl);

                var wLbl = new Label(m.Alive ? m.WeaponName : "—") { pickingMode = PickingMode.Ignore };
                wLbl.style.fontSize = 8.5f;
                wLbl.style.color = new StyleColor(new Color(0.62f, 0.70f, 0.80f));
                UiFonts.ApplyMono(wLbl);

                var hpBarBg = new VisualElement { pickingMode = PickingMode.Ignore };
                hpBarBg.style.height = 2.5f;
                hpBarBg.style.backgroundColor = new StyleColor(new Color(0.12f, 0.16f, 0.22f));
                hpBarBg.style.marginTop = 2;
                var hpBarFill = new VisualElement { pickingMode = PickingMode.Ignore };
                hpBarFill.style.height = Length.Percent(100);
                hpBarFill.style.width = Length.Percent(m.Alive ? Mathf.Clamp(m.Hp, 0, 100) : 0);
                hpBarFill.style.backgroundColor = new StyleColor(m.IsT ? new Color(0.98f, 0.50f, 0.14f) : new Color(0.22f, 0.72f, 0.96f));
                hpBarBg.Add(hpBarFill);

                card.Add(topRow);
                card.Add(wLbl);
                card.Add(hpBarBg);
                targetCol.Add(card);
            }
        }

        private Vector2 GetInterpolatedNormPos(PlayerMarker m, float sec)
        {
            if (m.MoveEndSec <= m.MoveStartSec || sec >= m.MoveEndSec)
            {
                return new Vector2(m.X, m.Y);
            }

            float t = Mathf.Clamp01((sec - m.MoveStartSec) / (m.MoveEndSec - m.MoveStartSec));
            float smooth = t * t * (3f - 2f * t);
            return new Vector2(Mathf.Lerp(m.PrevX, m.X, smooth), Mathf.Lerp(m.PrevY, m.Y, smooth));
        }

        private Vector2 GetInterpolatedPx(PlayerMarker m, Func<float, float, Vector2> toPx)
        {
            Vector2 norm = GetInterpolatedNormPos(m, _playbackSeconds);
            return toPx(norm.x, norm.y);
        }

        private static string AbbrevWeapon(string weapon)
        {
            if (string.IsNullOrEmpty(weapon)) return string.Empty;
            if (weapon.Contains("AWP")) return "AWP";
            if (weapon.Contains("AK")) return "AK";
            if (weapon.Contains("M4")) return "M4";
            if (weapon.Contains("FAMAS")) return "FAMAS";
            if (weapon.Contains("Galil")) return "GAL";
            if (weapon.Contains("MP9")) return "MP9";
            if (weapon.Contains("MAC")) return "MAC";
            if (weapon.Contains("USP")) return "USP";
            if (weapon.Contains("Glock")) return "GLK";
            if (weapon.Contains("Deagle")) return "DE";
            return weapon.Length <= 4 ? weapon : weapon.Substring(0, 4);
        }

        private Label GetOrCreateNameLabel(string playerId)
        {
            if (_playerNameLabels.TryGetValue(playerId, out Label existing))
            {
                return existing;
            }

            var lbl = new Label { pickingMode = PickingMode.Ignore };
            lbl.style.position = Position.Absolute;
            lbl.style.width = 96;
            lbl.style.fontSize = 9.5f;
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            lbl.style.backgroundColor = new StyleColor(new Color(0.03f, 0.05f, 0.08f, 0.78f));
            lbl.style.borderTopLeftRadius = 2;
            lbl.style.borderTopRightRadius = 2;
            lbl.style.borderBottomLeftRadius = 2;
            lbl.style.borderBottomRightRadius = 2;
            UiFonts.ApplyMono(lbl, bold: true);
            _overlayLayer.Add(lbl);
            _playerNameLabels[playerId] = lbl;
            return lbl;
        }
    }
}
