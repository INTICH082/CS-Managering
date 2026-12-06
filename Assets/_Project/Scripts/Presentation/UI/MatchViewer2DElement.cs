using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.MatchEngine;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Smoothly interpolated 2D Counter-Strike Match Viewer rendered via UI Toolkit Painter2D + label overlays.
    /// Shows map corridors/optional radar texture, zone labels, interpolated player movement, nicknames,
    /// differentiated grenades (Smoke/Molotov/Flash/HE), kill tracers, C4 bomb, and POV ring.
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
        private readonly List<Label> _zoneLabels = new List<Label>();
        private readonly Dictionary<string, Label> _playerNameLabels = new Dictionary<string, Label>(StringComparer.Ordinal);
        private string _lastMapId;

        private sealed class PlayerMarker
        {
            public string PlayerId;
            public string Nickname;
            public bool IsT;
            public bool Alive;
            public float X;
            public float Y;
            public float PrevX;
            public float PrevY;
            public float MoveStartSec;
            public float MoveEndSec;
        }

        public MatchViewer2DElement()
        {
            style.minHeight = 330;
            style.flexGrow = 1;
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
            _radarBg.style.left = 14;
            _radarBg.style.right = 14;
            _radarBg.style.top = 14;
            _radarBg.style.bottom = 14;
            _radarBg.style.opacity = 0.35f;
            _radarBg.AddToClassList("csm-hidden");
            Add(_radarBg);

            _overlayLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            _overlayLayer.style.position = Position.Absolute;
            _overlayLayer.style.left = 0;
            _overlayLayer.style.right = 0;
            _overlayLayer.style.top = 0;
            _overlayLayer.style.bottom = 0;
            Add(_overlayLayer);

            generateVisualContent += OnGenerateVisualContent;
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

            Texture2D bg = UiArtRegistry.TryGetMapRadar(_map.MapId);
            if (bg != null)
            {
                _radarBg.image = bg;
                _radarBg.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _radarBg.AddToClassList("csm-hidden");
            }

            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;
                string shortText = isSite ? z.DisplayName.ToUpperInvariant() : z.DisplayName;
                var lbl = new Label(shortText) { pickingMode = PickingMode.Ignore };
                lbl.style.position = Position.Absolute;
                lbl.style.fontSize = isSite ? 11 : 10.5f;
                lbl.style.color = new StyleColor(isSite ? new Color(0.98f, 0.80f, 0.25f, 0.95f) : new Color(0.72f, 0.80f, 0.90f, 0.88f));
                lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
                lbl.style.width = 96;
                lbl.style.backgroundColor = new StyleColor(new Color(0.03f, 0.05f, 0.08f, 0.55f));
                lbl.style.borderTopLeftRadius = 3;
                lbl.style.borderTopRightRadius = 3;
                lbl.style.borderBottomLeftRadius = 3;
                lbl.style.borderBottomRightRadius = 3;
                UiFonts.ApplyMono(lbl, bold: isSite);
                _overlayLayer.Add(lbl);
                _zoneLabels.Add(lbl);
            }
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 20f || h <= 20f || _map == null) return;

            Painter2D p = ctx.painter2D;
            float pad = 30f;
            float drawW = w - pad * 2f;
            float drawH = h - pad * 2f;

            Vector2 ToPx(float nx, float ny) => new Vector2(pad + nx * drawW, pad + (1f - ny) * drawH);

            // Position zone labels
            for (int i = 0; i < _map.Zones.Count && i < _zoneLabels.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 pt = ToPx(z.X, z.Y);
                _zoneLabels[i].style.left = pt.x - 48f;
                _zoneLabels[i].style.top = pt.y + 13f;
            }

            // 1. Tactical grid
            p.strokeColor = new Color(1f, 1f, 1f, 0.04f);
            p.lineWidth = 1f;
            for (int g = 1; g < 8; g++)
            {
                float gx = pad + (drawW / 8f) * g;
                float gy = pad + (drawH / 8f) * g;
                p.BeginPath();
                p.MoveTo(new Vector2(gx, pad));
                p.LineTo(new Vector2(gx, pad + drawH));
                p.MoveTo(new Vector2(pad, gy));
                p.LineTo(new Vector2(pad + drawW, gy));
                p.Stroke();
            }

            // 2. Map lanes (casing + core)
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? new Color(0.14f, 0.20f, 0.28f, 0.65f) : new Color(0.24f, 0.33f, 0.44f, 0.55f);
                p.lineWidth = pass == 0 ? 11f : 2f;
                for (int i = 0; i < _map.Zones.Count; i++)
                {
                    MapZoneNode z = _map.Zones[i];
                    Vector2 a = ToPx(z.X, z.Y);
                    for (int c = 0; c < z.ConnectedZoneIds.Count; c++)
                    {
                        MapZoneNode target = _map.FindZone(z.ConnectedZoneIds[c]);
                        if (target == null) continue;
                        p.BeginPath();
                        p.MoveTo(a);
                        p.LineTo(ToPx(target.X, target.Y));
                        p.Stroke();
                    }
                }
            }

            // 3. Bombsites & Zone markers
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 pt = ToPx(z.X, z.Y);
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;

                p.fillColor = isSite ? new Color(0.96f, 0.62f, 0.04f, 0.20f) : new Color(0.14f, 0.19f, 0.26f, 0.88f);
                p.BeginPath();
                p.Arc(pt, isSite ? 18f : 9f, 0f, 360f);
                p.Fill();

                if (isSite)
                {
                    p.strokeColor = new Color(0.96f, 0.62f, 0.04f, 0.85f);
                    p.lineWidth = 2f;
                    p.BeginPath();
                    p.Arc(pt, 18f, 0f, 360f);
                    p.Stroke();
                }
            }

            if (_round == null || _allPlayers == null) return;

            // 4. Initialize markers at spawns
            var markers = new Dictionary<string, PlayerMarker>(StringComparer.Ordinal);
            MapZoneNode tSpawn = _map.FindByKind(MapZoneKind.TSpawn);
            MapZoneNode ctSpawn = _map.FindByKind(MapZoneKind.CTSpawn);

            for (int i = 0; i < _allPlayers.Count; i++)
            {
                PlayerMatchStats st = _allPlayers[i];
                bool isTeamA = string.Equals(st.TeamId, _teamAId, StringComparison.Ordinal);
                bool isT = isTeamA ? _round.TeamASide == MatchSide.T : _round.TeamASide == MatchSide.CT;
                MapZoneNode spawn = isT ? tSpawn : ctSpawn;
                float slotOffsetX = ((i % 5) - 2) * 0.024f;
                float slotOffsetY = ((i % 2) == 0 ? 1 : -1) * 0.018f;
                float sx = Mathf.Clamp01(spawn.X + slotOffsetX);
                float sy = Mathf.Clamp01(spawn.Y + slotOffsetY);

                markers[st.PlayerId] = new PlayerMarker
                {
                    PlayerId = st.PlayerId,
                    Nickname = st.PlayerNickname,
                    IsT = isT,
                    Alive = true,
                    X = sx,
                    Y = sy,
                    PrevX = sx,
                    PrevY = sy,
                    MoveStartSec = 0f,
                    MoveEndSec = 0f
                };
            }

            bool bombPlanted = false;
            Vector2 bombPos = Vector2.zero;

            // 5. Replay events with smooth interpolation & utility types
            for (int e = 0; e < _round.Events.Count; e++)
            {
                MatchEvent ev = _round.Events[e];
                if (ev.RoundSecondsElapsed > _playbackSeconds) break;

                if (ev.EventType == MatchEventType.ZoneMove && !string.IsNullOrEmpty(ev.ActorPlayerId) && markers.TryGetValue(ev.ActorPlayerId, out PlayerMarker mover))
                {
                    int hash = Math.Abs(ev.ActorPlayerId.GetHashCode());
                    float targetX = Mathf.Clamp01(ev.X + ((hash % 5) - 2) * 0.018f);
                    float targetY = Mathf.Clamp01(ev.Y + (((hash / 5) % 3) - 1) * 0.018f);

                    mover.PrevX = mover.X;
                    mover.PrevY = mover.Y;
                    mover.X = targetX;
                    mover.Y = targetY;
                    mover.MoveStartSec = ev.RoundSecondsElapsed;
                    mover.MoveEndSec = ev.RoundSecondsElapsed + 1.4f;
                }
                else if (ev.EventType == MatchEventType.UtilityThrown)
                {
                    float age = _playbackSeconds - ev.RoundSecondsElapsed;
                    string util = (ev.WeaponName ?? ev.Description ?? string.Empty).ToLowerInvariant();
                    Vector2 uPos = ToPx(ev.X, ev.Y);

                    if (util.Contains("smoke") && age <= 7.0f)
                    {
                        float alpha = Mathf.Clamp01(1f - age / 7.0f) * 0.38f;
                        p.fillColor = new Color(0.76f, 0.84f, 0.92f, alpha);
                        p.strokeColor = new Color(0.85f, 0.92f, 1f, alpha * 1.3f);
                        p.lineWidth = 1.5f;
                        p.BeginPath(); p.Arc(uPos, 18f, 0f, 360f); p.Fill(); p.Stroke();
                    }
                    else if ((util.Contains("molotov") || util.Contains("incendiary")) && age <= 5.0f)
                    {
                        float alpha = Mathf.Clamp01(1f - age / 5.0f) * 0.42f;
                        p.fillColor = new Color(0.98f, 0.42f, 0.08f, alpha);
                        p.strokeColor = new Color(0.99f, 0.65f, 0.15f, alpha * 1.4f);
                        p.lineWidth = 1.8f;
                        p.BeginPath(); p.Arc(uPos, 15f, 0f, 360f); p.Fill(); p.Stroke();
                    }
                    else if (age <= 2.2f)
                    {
                        float alpha = Mathf.Clamp01(1f - age / 2.2f) * 0.55f;
                        p.strokeColor = util.Contains("flash") ? new Color(1f, 0.96f, 0.65f, alpha) : new Color(0.95f, 0.35f, 0.35f, alpha);
                        p.lineWidth = 2f;
                        p.BeginPath(); p.Arc(uPos, 10f + age * 6f, 0f, 360f); p.Stroke();
                    }
                }
                else if (ev.EventType == MatchEventType.BombPlanted)
                {
                    bombPlanted = true;
                    bombPos = ToPx(ev.X, ev.Y);
                }
                else if (ev.EventType == MatchEventType.Kill)
                {
                    if (!string.IsNullOrEmpty(ev.TargetPlayerId) && markers.TryGetValue(ev.TargetPlayerId, out PlayerMarker dead))
                    {
                        dead.Alive = false;
                        dead.X = ev.X;
                        dead.Y = ev.Y;
                        dead.MoveEndSec = 0f;
                    }

                    if ((_playbackSeconds - ev.RoundSecondsElapsed) <= 2.4f &&
                        !string.IsNullOrEmpty(ev.ActorPlayerId) &&
                        markers.TryGetValue(ev.ActorPlayerId, out PlayerMarker killer))
                    {
                        Vector2 kPt = GetInterpolatedPos(killer, ToPx);
                        p.strokeColor = new Color(0.94f, 0.27f, 0.27f, 0.90f);
                        p.lineWidth = 2f;
                        p.BeginPath();
                        p.MoveTo(kPt);
                        p.LineTo(ToPx(ev.X, ev.Y));
                        p.Stroke();
                    }
                }
            }

            // 6. Bomb pulse ring
            if (bombPlanted)
            {
                float pulse = 11f + Mathf.PingPong(_playbackSeconds * 8f, 6f);
                p.fillColor = new Color(0.94f, 0.18f, 0.18f, 0.95f);
                p.BeginPath(); p.Arc(bombPos, 6.5f, 0f, 360f); p.Fill();

                p.strokeColor = new Color(0.96f, 0.25f, 0.25f, 0.65f);
                p.lineWidth = 2f;
                p.BeginPath(); p.Arc(bombPos, pulse, 0f, 360f); p.Stroke();
            }

            // 7. Player dots & nickname labels
            foreach (PlayerMarker m in markers.Values)
            {
                Vector2 pos = m.Alive ? GetInterpolatedPos(m, ToPx) : ToPx(m.X, m.Y);
                Label nameLbl = GetOrCreateNameLabel(m.PlayerId, m.Nickname);

                if (!m.Alive)
                {
                    nameLbl.AddToClassList("csm-hidden");
                    p.strokeColor = new Color(0.55f, 0.58f, 0.64f, 0.70f);
                    p.lineWidth = 2f;
                    p.BeginPath();
                    p.MoveTo(pos + new Vector2(-4f, -4f));
                    p.LineTo(pos + new Vector2(4f, 4f));
                    p.MoveTo(pos + new Vector2(4f, -4f));
                    p.LineTo(pos + new Vector2(-4f, 4f));
                    p.Stroke();
                    continue;
                }

                nameLbl.RemoveFromClassList("csm-hidden");
                nameLbl.style.left = pos.x - 41f;
                nameLbl.style.top = pos.y - 21f;
                nameLbl.style.color = new StyleColor(m.IsT ? new Color(1f, 0.80f, 0.60f) : new Color(0.75f, 0.90f, 1f));

                Color sideColor = m.IsT ? new Color(0.98f, 0.48f, 0.12f) : new Color(0.22f, 0.68f, 0.96f);
                p.fillColor = sideColor;
                p.BeginPath(); p.Arc(pos, 6.5f, 0f, 360f); p.Fill();

                p.strokeColor = Color.white;
                p.lineWidth = 1.4f;
                p.BeginPath(); p.Arc(pos, 6.5f, 0f, 360f); p.Stroke();

                if (!string.IsNullOrEmpty(_povPlayerId) && string.Equals(m.PlayerId, _povPlayerId, StringComparison.Ordinal))
                {
                    p.strokeColor = new Color(0.98f, 0.78f, 0.15f);
                    p.lineWidth = 2.5f;
                    p.BeginPath(); p.Arc(pos, 11f, 0f, 360f); p.Stroke();
                }
            }
        }

        private Vector2 GetInterpolatedPos(PlayerMarker m, Func<float, float, Vector2> toPx)
        {
            if (m.MoveEndSec <= m.MoveStartSec || _playbackSeconds >= m.MoveEndSec)
            {
                return toPx(m.X, m.Y);
            }

            float t = Mathf.Clamp01((_playbackSeconds - m.MoveStartSec) / (m.MoveEndSec - m.MoveStartSec));
            float smooth = t * t * (3f - 2f * t);
            return toPx(Mathf.Lerp(m.PrevX, m.X, smooth), Mathf.Lerp(m.PrevY, m.Y, smooth));
        }

        private Label GetOrCreateNameLabel(string playerId, string nickname)
        {
            if (_playerNameLabels.TryGetValue(playerId, out Label existing))
            {
                return existing;
            }

            var lbl = new Label(nickname) { pickingMode = PickingMode.Ignore };
            lbl.style.position = Position.Absolute;
            lbl.style.width = 82;
            lbl.style.fontSize = 11;
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            lbl.style.backgroundColor = new StyleColor(new Color(0.03f, 0.05f, 0.08f, 0.75f));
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
