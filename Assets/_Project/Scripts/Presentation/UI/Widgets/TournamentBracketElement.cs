using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;
using CSManager.Domain.Competitions;
using CSManager.Domain.Organization;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// Visual Playoff Bracket Tree + Structured Group/Swiss Standings Table for Tournaments.
    /// </summary>
    public sealed class TournamentBracketElement : VisualElement
    {
        private readonly VisualElement _bracketCanvas;
        private readonly VisualElement _connectorsLayer;
        private readonly VisualElement _columnsHost;
        private readonly List<(VisualElement Node, int RoundIndex, int SlotIndex)> _placedNodes =
            new List<(VisualElement, int, int)>();

        public TournamentBracketElement()
        {
            style.flexDirection = FlexDirection.Column;

            _bracketCanvas = new VisualElement();
            _bracketCanvas.style.position = Position.Relative;
            _bracketCanvas.style.backgroundColor = new Color(0.04f, 0.06f, 0.09f);
            _bracketCanvas.style.borderTopLeftRadius = 6;
            _bracketCanvas.style.borderTopRightRadius = 6;
            _bracketCanvas.style.borderBottomLeftRadius = 6;
            _bracketCanvas.style.borderBottomRightRadius = 6;
            _bracketCanvas.style.borderLeftWidth = 1;
            _bracketCanvas.style.borderRightWidth = 1;
            _bracketCanvas.style.borderTopWidth = 1;
            _bracketCanvas.style.borderBottomWidth = 1;
            _bracketCanvas.style.borderLeftColor = new Color(0.16f, 0.21f, 0.29f);
            _bracketCanvas.style.borderRightColor = new Color(0.16f, 0.21f, 0.29f);
            _bracketCanvas.style.borderTopColor = new Color(0.16f, 0.21f, 0.29f);
            _bracketCanvas.style.borderBottomColor = new Color(0.16f, 0.21f, 0.29f);
            _bracketCanvas.style.paddingTop = 10;
            _bracketCanvas.style.paddingBottom = 10;
            _bracketCanvas.style.paddingLeft = 10;
            _bracketCanvas.style.paddingRight = 10;
            _bracketCanvas.style.marginBottom = 10;

            _connectorsLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            _connectorsLayer.style.position = Position.Absolute;
            _connectorsLayer.style.left = 0;
            _connectorsLayer.style.top = 0;
            _connectorsLayer.style.right = 0;
            _connectorsLayer.style.bottom = 0;
            _connectorsLayer.generateVisualContent += OnDrawConnectors;

            _columnsHost = new VisualElement();
            _columnsHost.style.flexDirection = FlexDirection.Row;
            _columnsHost.style.alignItems = Align.Stretch;

            _bracketCanvas.Add(_connectorsLayer);
            _bracketCanvas.Add(_columnsHost);
            Add(_bracketCanvas);

            RegisterCallback<GeometryChangedEvent>(_ => _connectorsLayer.MarkDirtyRepaint());
        }

        public void SetTournament(Tournament trn, List<Team> allTeams, string playerTeamId)
        {
            _columnsHost.Clear();
            _placedNodes.Clear();

            if (trn == null || trn.Fixtures == null || trn.Fixtures.Count == 0)
            {
                _bracketCanvas.AddToClassList("csm-hidden");
                return;
            }

            // Collect playoff / elimination fixtures
            var elimFixtures = new List<TournamentFixture>();
            for (int i = 0; i < trn.Fixtures.Count; i++)
            {
                TournamentFixture f = trn.Fixtures[i];
                if (f.Stage == TournamentStageKind.Playoffs ||
                    f.Stage == TournamentStageKind.UpperBracket ||
                    f.Stage == TournamentStageKind.LowerBracket ||
                    f.Stage == TournamentStageKind.GrandFinal)
                {
                    elimFixtures.Add(f);
                }
            }

            if (elimFixtures.Count == 0)
            {
                _bracketCanvas.AddToClassList("csm-hidden");
                return;
            }

            _bracketCanvas.RemoveFromClassList("csm-hidden");

            // Group by (Stage order + RoundIndex) into sorted columns
            var columns = new SortedDictionary<int, List<TournamentFixture>>();
            for (int i = 0; i < elimFixtures.Count; i++)
            {
                TournamentFixture f = elimFixtures[i];
                int colKey = f.Stage == TournamentStageKind.GrandFinal
                    ? 1000
                    : (f.Stage == TournamentStageKind.LowerBracket ? 500 + f.RoundIndex : f.RoundIndex);

                if (!columns.TryGetValue(colKey, out List<TournamentFixture> list))
                {
                    list = new List<TournamentFixture>();
                    columns[colKey] = list;
                }
                list.Add(f);
            }

            int colIdx = 0;
            foreach (KeyValuePair<int, List<TournamentFixture>> kv in columns)
            {
                kv.Value.Sort((a, b) => a.BracketSlot.CompareTo(b.BracketSlot));

                var col = new VisualElement();
                col.style.flexGrow = 1;
                col.style.flexBasis = 0;
                col.style.minWidth = 138;
                col.style.justifyContent = Justify.SpaceAround;
                col.style.marginRight = colIdx < columns.Count - 1 ? 16 : 0;

                string stageTitle = kv.Key >= 1000
                    ? "GRAND FINAL"
                    : (kv.Key >= 500 ? $"LOWER R{kv.Key - 500}" : $"ROUND {kv.Key}");
                var hdr = new Label(stageTitle);
                hdr.style.fontSize = 10;
                hdr.style.color = new StyleColor(new Color(0.55f, 0.63f, 0.73f));
                hdr.style.unityTextAlign = TextAnchor.MiddleCenter;
                hdr.style.marginBottom = 6;
                UiFonts.ApplyDisplay(hdr, bold: true);
                col.Add(hdr);

                var stack = new VisualElement();
                stack.style.flexGrow = 1;
                stack.style.justifyContent = Justify.SpaceAround;

                for (int m = 0; m < kv.Value.Count; m++)
                {
                    TournamentFixture f = kv.Value[m];
                    VisualElement node = BuildMatchNode(f, allTeams, playerTeamId);
                    stack.Add(node);
                    _placedNodes.Add((node, colIdx, m));
                }

                col.Add(stack);
                _columnsHost.Add(col);
                colIdx++;
            }

            schedule.Execute(() => _connectorsLayer.MarkDirtyRepaint()).StartingIn(20);
        }

        private static VisualElement BuildMatchNode(TournamentFixture f, List<Team> allTeams, string playerTeamId)
        {
            Team tA = allTeams.Find(t => t.Id == f.TeamAId);
            Team tB = allTeams.Find(t => t.Id == f.TeamBId);
            bool involvesPlayer = (f.TeamAId == playerTeamId || f.TeamBId == playerTeamId) && !string.IsNullOrEmpty(playerTeamId);

            var card = new VisualElement();
            card.style.backgroundColor = new Color(0.10f, 0.14f, 0.20f);
            card.style.borderTopLeftRadius = 5;
            card.style.borderTopRightRadius = 5;
            card.style.borderBottomLeftRadius = 5;
            card.style.borderBottomRightRadius = 5;
            card.style.borderLeftWidth = involvesPlayer ? 3 : 1;
            card.style.borderRightWidth = 1;
            card.style.borderTopWidth = 1;
            card.style.borderBottomWidth = 1;
            Color border = involvesPlayer ? new Color(0.96f, 0.62f, 0.04f) : new Color(0.20f, 0.27f, 0.37f);
            card.style.borderLeftColor = border;
            card.style.borderRightColor = border;
            card.style.borderTopColor = border;
            card.style.borderBottomColor = border;
            card.style.paddingTop = 4;
            card.style.paddingBottom = 4;
            card.style.paddingLeft = 7;
            card.style.paddingRight = 7;
            card.style.marginBottom = 6;

            bool aWon = f.IsCompleted && f.WinnerTeamId == f.TeamAId;
            bool bWon = f.IsCompleted && f.WinnerTeamId == f.TeamBId;

            card.Add(BuildTeamRow(tA?.Tag ?? "TBD", f.IsCompleted ? f.TeamAScore.ToString() : "-", aWon, f.TeamAId == playerTeamId));
            var sep = new VisualElement { style = { height = 1, backgroundColor = new Color(0.16f, 0.22f, 0.30f), marginTop = 2, marginBottom = 2 } };
            card.Add(sep);
            card.Add(BuildTeamRow(tB?.Tag ?? "TBD", f.IsCompleted ? f.TeamBScore.ToString() : "-", bWon, f.TeamBId == playerTeamId));

            return card;
        }

        private static VisualElement BuildTeamRow(string tag, string score, bool isWinner, bool isPlayer)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.alignItems = Align.Center;

            var nameLbl = new Label(tag);
            nameLbl.style.fontSize = 11;
            nameLbl.style.color = new StyleColor(isPlayer
                ? new Color(0.98f, 0.75f, 0.15f)
                : (isWinner ? new Color(0.95f, 0.97f, 1f) : new Color(0.62f, 0.69f, 0.78f)));
            if (isWinner || isPlayer) UiFonts.ApplyBodyBold(nameLbl);

            var scoreLbl = new Label(score);
            scoreLbl.style.fontSize = 11;
            scoreLbl.style.color = new StyleColor(isWinner ? new Color(0.13f, 0.77f, 0.37f) : new Color(0.62f, 0.69f, 0.78f));
            UiFonts.ApplyMono(scoreLbl, bold: isWinner);

            row.Add(nameLbl);
            row.Add(scoreLbl);
            return row;
        }

        private void OnDrawConnectors(MeshGenerationContext ctx)
        {
            if (_placedNodes.Count < 2) return;

            Painter2D p = ctx.painter2D;
            p.strokeColor = new Color(0.24f, 0.32f, 0.44f, 0.85f);
            p.lineWidth = 1.5f;

            // Connect adjacent columns where slot counts halve or match
            var byCol = new Dictionary<int, List<VisualElement>>();
            int maxCol = 0;
            for (int i = 0; i < _placedNodes.Count; i++)
            {
                (VisualElement node, int colIdx, int _) = _placedNodes[i];
                if (colIdx > maxCol) maxCol = colIdx;
                if (!byCol.TryGetValue(colIdx, out List<VisualElement> list))
                {
                    list = new List<VisualElement>();
                    byCol[colIdx] = list;
                }
                list.Add(node);
            }

            Rect canvasWorld = _connectorsLayer.worldBound;
            for (int c = 0; c < maxCol; c++)
            {
                if (!byCol.TryGetValue(c, out List<VisualElement> left) ||
                    !byCol.TryGetValue(c + 1, out List<VisualElement> right) ||
                    right.Count == 0)
                {
                    continue;
                }

                for (int i = 0; i < left.Count; i++)
                {
                    VisualElement src = left[i];
                    int targetIdx = left.Count == right.Count ? i : Mathf.Min(right.Count - 1, i / 2);
                    VisualElement dst = right[targetIdx];

                    Rect sr = src.worldBound;
                    Rect dr = dst.worldBound;
                    if (sr.width <= 0f || dr.width <= 0f) continue;

                    Vector2 start = new Vector2(sr.xMax - canvasWorld.x, sr.center.y - canvasWorld.y);
                    Vector2 end = new Vector2(dr.xMin - canvasWorld.x, dr.center.y - canvasWorld.y);
                    float midX = (start.x + end.x) * 0.5f;

                    p.BeginPath();
                    p.MoveTo(start);
                    p.LineTo(new Vector2(midX, start.y));
                    p.LineTo(new Vector2(midX, end.y));
                    p.LineTo(end);
                    p.Stroke();
                }
            }
        }
    }
}
