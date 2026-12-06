using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.MatchEngine;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// 2D top-down Counter-Strike Match Viewer rendered via UI Toolkit Painter2D.
    /// Replays RoundRecord events (positions, utility, kills, bomb plant/defuse) and supports POV player focus.
    /// </summary>
    public sealed class MatchViewer2DElement : VisualElement
    {
        private MapGraph _map;
        private RoundRecord _round;
        private List<PlayerMatchStats> _allPlayers;
        private string _teamAId;
        private float _playbackSeconds;
        private string _povPlayerId;

        private sealed class PlayerMarker
        {
            public string PlayerId;
            public string Nickname;
            public bool IsT;
            public bool Alive;
            public float X;
            public float Y;
        }

        public MatchViewer2DElement()
        {
            style.minHeight = 290;
            style.flexGrow = 1;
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
            MarkDirtyRepaint();
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w <= 10f || h <= 10f || _map == null) return;

            Painter2D p = ctx.painter2D;
            float pad = 26f;
            float drawW = w - pad * 2f;
            float drawH = h - pad * 2f;

            Vector2 ToPx(float nx, float ny) => new Vector2(pad + nx * drawW, pad + (1f - ny) * drawH);

            // 1. Tactical grid lines
            p.strokeColor = new Color(1f, 1f, 1f, 0.05f);
            p.lineWidth = 1f;
            for (int g = 1; g < 6; g++)
            {
                float gx = pad + (drawW / 6f) * g;
                float gy = pad + (drawH / 6f) * g;
                p.BeginPath();
                p.MoveTo(new Vector2(gx, pad));
                p.LineTo(new Vector2(gx, pad + drawH));
                p.MoveTo(new Vector2(pad, gy));
                p.LineTo(new Vector2(pad + drawW, gy));
                p.Stroke();
            }

            // 2. Map zone connections
            p.strokeColor = new Color(0.27f, 0.35f, 0.45f, 0.7f);
            p.lineWidth = 3f;
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 a = ToPx(z.X, z.Y);
                for (int c = 0; c < z.ConnectedZoneIds.Count; c++)
                {
                    MapZoneNode target = _map.FindZone(z.ConnectedZoneIds[c]);
                    if (target == null) continue;
                    Vector2 b = ToPx(target.X, target.Y);
                    p.BeginPath();
                    p.MoveTo(a);
                    p.LineTo(b);
                    p.Stroke();
                }
            }

            // 3. Zone circles & bombsite highlights
            for (int i = 0; i < _map.Zones.Count; i++)
            {
                MapZoneNode z = _map.Zones[i];
                Vector2 pt = ToPx(z.X, z.Y);
                bool isSite = z.Kind == MapZoneKind.SiteA || z.Kind == MapZoneKind.SiteB;

                p.fillColor = isSite ? new Color(0.96f, 0.62f, 0.04f, 0.22f) : new Color(0.14f, 0.19f, 0.26f, 0.9f);
                p.BeginPath();
                p.Arc(pt, isSite ? 18f : 11f, 0f, 360f);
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

            // 4. Compute player positions & round state up to _playbackSeconds
            var markers = new Dictionary<string, PlayerMarker>(StringComparer.Ordinal);
            MapZoneNode tSpawn = _map.FindByKind(MapZoneKind.TSpawn);
            MapZoneNode ctSpawn = _map.FindByKind(MapZoneKind.CTSpawn);

            for (int i = 0; i < _allPlayers.Count; i++)
            {
                PlayerMatchStats st = _allPlayers[i];
                bool isTeamA = string.Equals(st.TeamId, _teamAId, StringComparison.Ordinal);
                bool isT = isTeamA ? _round.TeamASide == MatchSide.T : _round.TeamASide == MatchSide.CT;
                MapZoneNode spawn = isT ? tSpawn : ctSpawn;
                float slotOffsetX = ((i % 5) - 2) * 0.022f;
                float slotOffsetY = ((i % 2) == 0 ? 1 : -1) * 0.018f;

                markers[st.PlayerId] = new PlayerMarker
                {
                    PlayerId = st.PlayerId,
                    Nickname = st.PlayerNickname,
                    IsT = isT,
                    Alive = true,
                    X = Mathf.Clamp01(spawn.X + slotOffsetX),
                    Y = Mathf.Clamp01(spawn.Y + slotOffsetY)
                };
            }

            bool bombPlanted = false;
            Vector2 bombPos = Vector2.zero;

            for (int e = 0; e < _round.Events.Count; e++)
            {
                MatchEvent ev = _round.Events[e];
                if (ev.RoundSecondsElapsed > _playbackSeconds) break;

                if (ev.EventType == MatchEventType.ZoneMove && !string.IsNullOrEmpty(ev.ActorPlayerId) && markers.TryGetValue(ev.ActorPlayerId, out PlayerMarker mover))
                {
                    int hash = Math.Abs(ev.ActorPlayerId.GetHashCode());
                    mover.X = Mathf.Clamp01(ev.X + ((hash % 5) - 2) * 0.018f);
                    mover.Y = Mathf.Clamp01(ev.Y + (((hash / 5) % 3) - 1) * 0.018f);
                }
                else if (ev.EventType == MatchEventType.UtilityThrown && (_playbackSeconds - ev.RoundSecondsElapsed) <= 4.5f)
                {
                    Vector2 uPos = ToPx(ev.X, ev.Y);
                    p.fillColor = new Color(0.85f, 0.90f, 0.96f, 0.25f);
                    p.BeginPath();
                    p.Arc(uPos, 15f, 0f, 360f);
                    p.Fill();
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
                    }

                    if ((_playbackSeconds - ev.RoundSecondsElapsed) <= 2.5f &&
                        !string.IsNullOrEmpty(ev.ActorPlayerId) &&
                        markers.TryGetValue(ev.ActorPlayerId, out PlayerMarker killer))
                    {
                        p.strokeColor = new Color(0.94f, 0.27f, 0.27f, 0.9f);
                        p.lineWidth = 2f;
                        p.BeginPath();
                        p.MoveTo(ToPx(killer.X, killer.Y));
                        p.LineTo(ToPx(ev.X, ev.Y));
                        p.Stroke();
                    }
                }
            }

            // 5. Draw Bomb if planted
            if (bombPlanted)
            {
                p.fillColor = new Color(0.94f, 0.20f, 0.20f, 0.95f);
                p.BeginPath();
                p.Arc(bombPos, 7f, 0f, 360f);
                p.Fill();

                p.strokeColor = new Color(0.94f, 0.20f, 0.20f, 0.5f);
                p.lineWidth = 2.5f;
                p.BeginPath();
                p.Arc(bombPos, 14f, 0f, 360f);
                p.Stroke();
            }

            // 6. Draw 10 player dots (dead first, then alive, then POV ring)
            foreach (PlayerMarker m in markers.Values)
            {
                Vector2 pos = ToPx(m.X, m.Y);
                if (!m.Alive)
                {
                    p.strokeColor = new Color(0.5f, 0.5f, 0.55f, 0.7f);
                    p.lineWidth = 2f;
                    p.BeginPath();
                    p.MoveTo(pos + new Vector2(-4f, -4f));
                    p.LineTo(pos + new Vector2(4f, 4f));
                    p.MoveTo(pos + new Vector2(4f, -4f));
                    p.LineTo(pos + new Vector2(-4f, 4f));
                    p.Stroke();
                    continue;
                }

                Color sideColor = m.IsT ? new Color(0.98f, 0.45f, 0.09f) : new Color(0.23f, 0.51f, 0.96f);
                p.fillColor = sideColor;
                p.BeginPath();
                p.Arc(pos, 6.5f, 0f, 360f);
                p.Fill();

                p.strokeColor = Color.white;
                p.lineWidth = 1.5f;
                p.BeginPath();
                p.Arc(pos, 6.5f, 0f, 360f);
                p.Stroke();

                if (!string.IsNullOrEmpty(_povPlayerId) && string.Equals(m.PlayerId, _povPlayerId, StringComparison.Ordinal))
                {
                    p.strokeColor = new Color(0.98f, 0.75f, 0.15f);
                    p.lineWidth = 2.5f;
                    p.BeginPath();
                    p.Arc(pos, 11f, 0f, 360f);
                    p.Stroke();
                }
            }
        }
    }
}
