using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Players;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// Reusable UI widget factory methods for badges, KPI tiles, stat bars, mirror comparison bars, and level pips.
    /// Keeps CS2 terminology consistently in English across all locales.
    /// </summary>
    public static class UiWidgets
    {
        public static Label CreateRoleBadge(PlayerRole role)
        {
            string shortLabel;
            string cls;
            switch (role)
            {
                case PlayerRole.IGL:
                    shortLabel = "IGL";
                    cls = "csm-role--igl";
                    break;
                case PlayerRole.AWPer:
                    shortLabel = "AWPer";
                    cls = "csm-role--awper";
                    break;
                case PlayerRole.EntryFragger:
                    shortLabel = "Entry";
                    cls = "csm-role--entry";
                    break;
                case PlayerRole.Lurker:
                    shortLabel = "Lurker";
                    cls = "csm-role--lurker";
                    break;
                case PlayerRole.Support:
                    shortLabel = "Support";
                    cls = "csm-role--support";
                    break;
                default:
                    shortLabel = "Rifler";
                    cls = "csm-role--rifler";
                    break;
            }

            var lbl = new Label(shortLabel);
            lbl.AddToClassList("csm-role-badge");
            lbl.AddToClassList(cls);
            UiFonts.ApplyMono(lbl, bold: true);
            return lbl;
        }

        public static VisualElement CreateKpiTile(string title, string value, string subText = null, bool isLast = false, Color? accentOverride = null)
        {
            var tile = new VisualElement();
            tile.AddToClassList("csm-kpi-tile");
            if (isLast) tile.AddToClassList("csm-kpi-tile--last");
            if (accentOverride.HasValue)
            {
                tile.style.borderTopWidth = 2;
                tile.style.borderTopColor = new StyleColor(accentOverride.Value);
            }

            var lbl = new Label(title);
            lbl.AddToClassList("csm-kpi-label");
            tile.Add(lbl);

            var valLbl = new Label(value);
            valLbl.AddToClassList("csm-kpi-value");
            UiFonts.ApplyMono(valLbl, bold: true);
            tile.Add(valLbl);

            if (!string.IsNullOrEmpty(subText))
            {
                var sub = new Label(subText);
                sub.AddToClassList("csm-kpi-sub");
                tile.Add(sub);
            }

            return tile;
        }

        public static VisualElement CreateStatBar(string labelText, float value, UiOverlayService overlay = null, string tooltipKey = null)
        {
            float clamped = Mathf.Clamp(value, 0f, 100f);
            var row = new VisualElement();
            row.AddToClassList("csm-stat-row");

            var lbl = new Label(labelText);
            lbl.AddToClassList("csm-stat-label");
            if (overlay != null && !string.IsNullOrEmpty(tooltipKey))
            {
                overlay.BindTooltip(row, tooltipKey, isLocKey: true);
            }

            var barBg = new VisualElement();
            barBg.AddToClassList("csm-stat-bar-bg");

            var barFill = new VisualElement();
            barFill.AddToClassList("csm-stat-bar-fill");
            barFill.style.width = Length.Percent(clamped);

            Color fillColor = clamped >= 80f
                ? new Color(0.13f, 0.77f, 0.37f)
                : (clamped >= 64f ? new Color(0.96f, 0.62f, 0.04f) : (clamped >= 48f ? new Color(0.22f, 0.74f, 0.97f) : new Color(0.42f, 0.48f, 0.57f)));
            barFill.style.backgroundColor = new StyleColor(fillColor);
            barBg.Add(barFill);

            var valLbl = new Label($"{clamped:F0}");
            valLbl.AddToClassList("csm-stat-value");
            UiFonts.ApplyMono(valLbl, bold: true);

            row.Add(lbl);
            row.Add(barBg);
            row.Add(valLbl);
            return row;
        }

        public static VisualElement CreateDualComparisonBar(string statName, float valA, float valB)
        {
            float a = Mathf.Clamp(valA, 0f, 100f);
            float b = Mathf.Clamp(valB, 0f, 100f);

            var row = new VisualElement();
            row.AddToClassList("csm-stat-row");
            row.style.marginBottom = 6;

            var lblA = new Label($"{a:F0}") { style = { width = 30, fontSize = 11, unityTextAlign = TextAnchor.MiddleLeft } };
            UiFonts.ApplyMono(lblA, bold: a >= b);
            lblA.style.color = new StyleColor(a > b ? new Color(0.22f, 0.74f, 0.97f) : new Color(0.58f, 0.64f, 0.72f));

            // Left track (grows right-to-left)
            var trackA = new VisualElement();
            trackA.AddToClassList("csm-stat-bar-bg");
            trackA.style.flexDirection = FlexDirection.RowReverse;
            trackA.style.marginRight = 6;
            var fillA = new VisualElement();
            fillA.style.height = Length.Percent(100);
            fillA.style.width = Length.Percent(a);
            fillA.style.backgroundColor = new StyleColor(new Color(0.22f, 0.74f, 0.97f));
            trackA.Add(fillA);

            var centerLbl = new Label(statName)
            {
                style =
                {
                    width = 104,
                    fontSize = 11,
                    unityTextAlign = TextAnchor.MiddleCenter,
                    color = new StyleColor(new Color(0.82f, 0.87f, 0.93f))
                }
            };

            // Right track (grows left-to-right)
            var trackB = new VisualElement();
            trackB.AddToClassList("csm-stat-bar-bg");
            trackB.style.marginLeft = 6;
            trackB.style.marginRight = 6;
            var fillB = new VisualElement();
            fillB.style.height = Length.Percent(100);
            fillB.style.width = Length.Percent(b);
            fillB.style.backgroundColor = new StyleColor(new Color(0.98f, 0.57f, 0.24f));
            trackB.Add(fillB);

            var lblB = new Label($"{b:F0}") { style = { width = 30, fontSize = 11, unityTextAlign = TextAnchor.MiddleRight } };
            UiFonts.ApplyMono(lblB, bold: b >= a);
            lblB.style.color = new StyleColor(b > a ? new Color(0.98f, 0.57f, 0.24f) : new Color(0.58f, 0.64f, 0.72f));

            row.Add(lblA);
            row.Add(trackA);
            row.Add(centerLbl);
            row.Add(trackB);
            row.Add(lblB);
            return row;
        }

        public static VisualElement CreateLevelPips(int level, int maxLevel = 5)
        {
            var row = new VisualElement();
            row.AddToClassList("csm-pip-row");
            for (int i = 0; i < maxLevel; i++)
            {
                var pip = new VisualElement();
                pip.AddToClassList("csm-pip");
                if (i < level) pip.AddToClassList("csm-pip--filled");
                row.Add(pip);
            }
            return row;
        }

        public static Label CreateSectionHeader(string title)
        {
            var lbl = new Label(title);
            lbl.AddToClassList("csm-section-label");
            UiFonts.ApplyDisplay(lbl, bold: true);
            return lbl;
        }
    }
}
