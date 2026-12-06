using System;
using System.Collections.Generic;
using System.Text;
using CSManager.Domain.MatchEngine;

namespace CSManager.Simulation.MatchEngine
{
    public sealed class CommentaryLine
    {
        public int RoundNumber { get; set; }
        public string TimestampLabel { get; set; }
        public string Text { get; set; }
        public bool IsHighlight { get; set; }
    }

    /// <summary>
    /// Formats deterministic MatchSimulationResult records into chronological play-by-play commentary.
    /// Consumes the exact same simulation data used by Instant Simulation and 2D Match Viewer.
    /// </summary>
    public static class LiveCommentaryGenerator
    {
        public static List<CommentaryLine> BuildMapCommentary(MapMatchResult mapResult)
        {
            var lines = new List<CommentaryLine>();
            if (mapResult == null) return lines;

            lines.Add(new CommentaryLine
            {
                RoundNumber = 0,
                TimestampLabel = "PRE-MATCH",
                Text = $"Map loaded: {mapResult.MapDisplayName}. Final score: {mapResult.TeamAScore} - {mapResult.TeamBScore}.",
                IsHighlight = true
            });

            int lastHalf = 1;
            for (int r = 0; r < mapResult.Rounds.Count; r++)
            {
                RoundRecord round = mapResult.Rounds[r];
                if (round.HalfNumber != lastHalf)
                {
                    lastHalf = round.HalfNumber;
                    string label = round.IsOvertime ? $"OVERTIME #{round.HalfNumber - 2}" : "HALFTIME SIDE SWAP";
                    lines.Add(new CommentaryLine
                    {
                        RoundNumber = round.RoundNumber,
                        TimestampLabel = label,
                        Text = $"--- {label} ---",
                        IsHighlight = true
                    });
                }

                for (int e = 0; e < round.Events.Count; e++)
                {
                    MatchEvent ev = round.Events[e];
                    if (ev.EventType == MatchEventType.ZoneMove || ev.EventType == MatchEventType.BuySummary)
                    {
                        continue; // Keep play-by-play commentary crisp and readable
                    }

                    bool highlight = ev.EventType == MatchEventType.Kill ||
                                     ev.EventType == MatchEventType.BombPlanted ||
                                     ev.EventType == MatchEventType.BombDefused ||
                                     ev.EventType == MatchEventType.BombExploded ||
                                     ev.EventType == MatchEventType.RoundEnd;

                    lines.Add(new CommentaryLine
                    {
                        RoundNumber = round.RoundNumber,
                        TimestampLabel = FormatRoundClock(ev.RoundSecondsElapsed),
                        Text = $"[R{round.RoundNumber}] {ev.Description}",
                        IsHighlight = highlight
                    });
                }
            }

            return lines;
        }

        public static MatchSummaryRecord CreateSummaryRecord(MatchSimulationResult result)
        {
            var sb = new StringBuilder();
            PlayerMatchStats mvp = null;

            for (int i = 0; i < result.Maps.Count; i++)
            {
                MapMatchResult map = result.Maps[i];
                if (i > 0) sb.Append("  |  ");
                sb.Append($"{map.MapDisplayName} {map.TeamAScore}:{map.TeamBScore}");

                for (int p = 0; p < map.PlayerStats.Count; p++)
                {
                    PlayerMatchStats st = map.PlayerStats[p];
                    if (mvp == null || st.Rating > mvp.Rating)
                    {
                        mvp = st;
                    }
                }
            }

            return new MatchSummaryRecord
            {
                MatchId = result.MatchId,
                DateIso = result.DateIso,
                Format = result.Format,
                TeamAId = result.TeamAId,
                TeamAName = result.TeamAName,
                TeamBId = result.TeamBId,
                TeamBName = result.TeamBName,
                TeamAMapsWon = result.TeamAMapsWon,
                TeamBMapsWon = result.TeamBMapsWon,
                WinnerTeamId = result.WinnerTeamId,
                MapScoresSummary = sb.ToString(),
                MvpPlayerNickname = mvp != null ? mvp.PlayerNickname : "-",
                MvpRating = mvp != null ? mvp.Rating : 1.00f
            };
        }

        private static string FormatRoundClock(float elapsedSeconds)
        {
            int remaining = Math.Max(0, 115 - (int)Math.Round(elapsedSeconds));
            int mins = remaining / 60;
            int secs = remaining % 60;
            return $"{mins}:{secs:D2}";
        }
    }
}
