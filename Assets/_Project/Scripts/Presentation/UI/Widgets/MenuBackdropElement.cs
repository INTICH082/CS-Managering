using UnityEngine;
using UnityEngine.UIElements;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// Crisp vector tactical radar & broadcast grid backdrop for the Main Menu.
    /// </summary>
    public sealed class MenuBackdropElement : VisualElement
    {
        public MenuBackdropElement()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.right = 0;
            style.top = 0;
            style.bottom = 0;
            generateVisualContent += OnGenerateVisualContent;
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w < 10f || h < 10f) return;

            Painter2D p = ctx.painter2D;

            // Subtle tactical grid
            p.lineWidth = 1f;
            p.strokeColor = new Color(0.14f, 0.20f, 0.29f, 0.22f);
            const float step = 48f;
            for (float x = 0f; x < w; x += step)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x, 0f));
                p.LineTo(new Vector2(x, h));
                p.Stroke();
            }
            for (float y = 0f; y < h; y += step)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(0f, y));
                p.LineTo(new Vector2(w, y));
                p.Stroke();
            }

            // Concentric radar rings centered on the right half
            var center = new Vector2(w * 0.68f, h * 0.50f);
            float maxR = Mathf.Min(w, h) * 0.46f;
            for (int i = 1; i <= 4; i++)
            {
                float r = maxR * (i / 4f);
                p.strokeColor = i == 4
                    ? new Color(0.96f, 0.62f, 0.04f, 0.14f)
                    : new Color(0.22f, 0.74f, 0.97f, 0.10f);
                p.lineWidth = i == 4 ? 1.5f : 1f;
                p.BeginPath();
                p.Arc(center, r, 0f, 360f);
                p.Stroke();
            }

            // Crosshair axes
            p.strokeColor = new Color(0.22f, 0.74f, 0.97f, 0.09f);
            p.lineWidth = 1f;
            p.BeginPath();
            p.MoveTo(new Vector2(center.x - maxR * 1.15f, center.y));
            p.LineTo(new Vector2(center.x + maxR * 1.15f, center.y));
            p.MoveTo(new Vector2(center.x, center.y - maxR * 1.15f));
            p.LineTo(new Vector2(center.x, center.y + maxR * 1.15f));
            p.Stroke();

            // Tactical sector arc highlight
            p.strokeColor = new Color(0.96f, 0.62f, 0.04f, 0.24f);
            p.lineWidth = 2.5f;
            p.BeginPath();
            p.Arc(center, maxR * 0.75f, -55f, 15f);
            p.Stroke();

            p.strokeColor = new Color(0.22f, 0.74f, 0.97f, 0.24f);
            p.BeginPath();
            p.Arc(center, maxR * 0.50f, 120f, 200f);
            p.Stroke();
        }
    }
}
