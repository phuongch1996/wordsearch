using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    internal sealed class TrailPostageStamp : VisualElement
    {
        private static readonly Color[] Papers =
        {
            new(.99f, .93f, .76f), new(.92f, .95f, .80f), new(.86f, .92f, .95f),
            new(.97f, .87f, .81f), new(.92f, .89f, .96f)
        };

        private readonly Color paper;

        internal TrailPostageStamp(int region, bool earned)
        {
            paper = earned ? Papers[region % Papers.Length] : new Color(.84f, .86f, .80f);
            AddToClassList("postage-stamp");
            EnableInClassList("postage-stamp-locked", !earned);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += DrawPaper;

            var photo = new TrailArt(region);
            photo.AddToClassList("postage-stamp-photo");
            Add(photo);
        }

        private void DrawPaper(MeshGenerationContext context)
        {
            var bounds = contentRect;
            if (bounds.width < 12f || bounds.height < 12f) return;

            var topLeft = new Vector2(bounds.xMin + 2, bounds.yMin + 2);
            var topRight = new Vector2(bounds.xMax - 2, bounds.yMin + 2);
            var bottomRight = new Vector2(bounds.xMax - 2, bounds.yMax - 2);
            var bottomLeft = new Vector2(bounds.xMin + 2, bounds.yMax - 2);
            var painter = context.painter2D;
            painter.fillColor = paper;
            painter.strokeColor = new Color(.53f, .49f, .36f);
            painter.lineWidth = .8f;
            painter.BeginPath();
            painter.MoveTo(topLeft);
            DrawEdge(painter, topLeft, topRight, Vector2.up);
            DrawEdge(painter, topRight, bottomRight, Vector2.left);
            DrawEdge(painter, bottomRight, bottomLeft, Vector2.down);
            DrawEdge(painter, bottomLeft, topLeft, Vector2.right);
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }

        private static void DrawEdge(Painter2D painter, Vector2 start, Vector2 end, Vector2 inset)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(start, end) / 6f));
            for (int i = 0; i < count; i++)
            {
                Vector2 middle = Vector2.Lerp(start, end, (i + .5f) / count);
                Vector2 next = Vector2.Lerp(start, end, (i + 1f) / count);
                painter.QuadraticCurveTo(middle + inset * 4f, next);
            }
        }
    }
}
