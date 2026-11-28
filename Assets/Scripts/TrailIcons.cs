using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    internal enum TrailIcon
    {
        Home, Calendar, Collection, Activities, Settings, Back, Close, Edit,
        Next, Restart, Rotate, Help, Hint, Burst, Wind, Coins, Map, Check, Globe,
        Gift, Stamp, Quote, Trophy, Tent, Erase, Music, Speaker, Frame, Pin, Lock, NoAds, ShoppingCart, Flame, Wisdom, Medal
    }

    internal sealed class TrailIconButton : Button
    {
        private readonly TrailGlyph icon, currency;
        private readonly Label value, usesBadge;
        private readonly VisualElement priceRow;

        internal TrailIconButton(Action click, TrailIcon symbol, string description, bool inverse, bool boostLayout = false) : base(click)
        {
            AddToClassList("icon-action");
            tooltip = description;
            var tint = inverse ? Color.white : new Color(.17f, .31f, .24f);
            icon = new TrailGlyph(symbol, tint);
            Add(icon);
            currency = new TrailGlyph(TrailIcon.Coins, boostLayout ? new Color(1f, .82f, .34f) : tint);
            currency.AddToClassList("icon-currency");
            value = new Label { pickingMode = PickingMode.Ignore };
            value.AddToClassList("icon-value");
            if (boostLayout)
            {
                priceRow = new VisualElement { pickingMode = PickingMode.Ignore };
                priceRow.AddToClassList("boost-price");
                priceRow.Add(value);
                priceRow.Add(currency);
                Add(priceRow);
                usesBadge = new Label { pickingMode = PickingMode.Ignore };
                usesBadge.AddToClassList("boost-uses");
                Add(usesBadge);
            }
            else
            {
                Add(currency);
                Add(value);
            }
            SetValue("");
        }

        internal void SetValue(string text, bool hasPrice = false)
        {
            value.text = text;
            bool hasValue = !string.IsNullOrEmpty(text);
            value.style.display = hasValue ? DisplayStyle.Flex : DisplayStyle.None;
            currency.style.display = hasPrice ? DisplayStyle.Flex : DisplayStyle.None;
            if (priceRow == null) return;

            priceRow.style.display = hasPrice && hasValue ? DisplayStyle.Flex : DisplayStyle.None;
            usesBadge.text = hasPrice ? "" : text;
            usesBadge.style.display = !hasPrice && hasValue ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void SetIcon(TrailIcon symbol) => icon.Symbol = symbol;
    }

    internal sealed class TrailGlyph : VisualElement
    {
        private TrailIcon symbol;
        private readonly Color tint;

        internal TrailIcon Symbol
        {
            set
            {
                if (symbol == value) return;
                symbol = value;
                MarkDirtyRepaint();
            }
        }

        internal TrailGlyph(TrailIcon symbol, Color? tint = null)
        {
            this.symbol = symbol;
            this.tint = tint ?? new Color(.17f, .31f, .24f);
            AddToClassList("action-glyph");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        private void Paint(MeshGenerationContext context)
        {
            var canvas = new IconCanvas(context.painter2D, contentRect, tint);
            switch (symbol)
            {
                case TrailIcon.Home:
                    canvas.Line(false, 2, 11, 12, 3, 22, 11);
                    canvas.Line(false, 5, 9, 5, 21, 10, 21, 10, 15, 14, 15, 14, 21, 19, 21, 19, 9);
                    break;
                case TrailIcon.Calendar:
                    canvas.Box(3, 5, 21, 21);
                    canvas.Line(false, 3, 10, 21, 10);
                    canvas.Line(false, 8, 3, 8, 7);
                    canvas.Line(false, 16, 3, 16, 7);
                    canvas.Line(false, 8, 16, 10.5f, 18, 16.5f, 13.5f);
                    break;
                case TrailIcon.Collection:
                    canvas.Line(true, 4, 5, 19, 5, 19, 20, 4, 20);
                    canvas.Line(false, 8, 5, 8, 3, 22, 3, 22, 17, 19, 17);
                    canvas.Line(false, 6.5f, 16.5f, 10, 12, 13, 15, 15, 13, 17, 16);
                    canvas.Circle(14.5f, 9, 1);
                    break;
                case TrailIcon.Activities:
                    canvas.Line(true, 8, 7, 16, 7, 19, 10, 21, 16, 20, 18, 17.5f, 17.5f, 15, 15, 9, 15, 6.5f, 17.5f, 4, 18, 3, 16, 5, 10);
                    canvas.Line(false, 8, 9.5f, 8, 13);
                    canvas.Line(false, 6.3f, 11.3f, 9.7f, 11.3f);
                    canvas.Circle(15, 11, .65f, true);
                    canvas.Circle(18, 12.5f, .65f, true);
                    break;
                case TrailIcon.Settings:
                    canvas.Line(true, 10, 2.5f, 14, 2.5f, 15, 5.5f, 17, 6.5f, 20, 6, 22, 9.5f, 20, 12, 20, 13, 22, 15.5f, 20, 19, 17, 18.5f, 15, 19.5f, 14, 22, 10, 22, 9, 19.5f, 7, 18.5f, 4, 19, 2, 15.5f, 4, 13, 4, 12, 2, 9.5f, 4, 6, 7, 6.5f, 9, 5.5f);
                    canvas.Circle(12, 12.2f, 3.3f);
                    break;
                case TrailIcon.Back:
                    canvas.Line(false, 11, 5, 4, 12, 11, 19);
                    canvas.Line(false, 4, 12, 20, 12);
                    break;
                case TrailIcon.Close:
                    canvas.Line(false, 5.5f, 5.5f, 18.5f, 18.5f);
                    canvas.Line(false, 18.5f, 5.5f, 5.5f, 18.5f);
                    break;
                case TrailIcon.Edit:
                    canvas.Line(true, 4, 20, 5, 15, 16, 4, 20, 8, 9, 19);
                    canvas.Line(false, 13.5f, 6.5f, 17.5f, 10.5f);
                    break;
                case TrailIcon.Next:
                    canvas.Line(false, 4, 12, 19, 12);
                    canvas.Line(false, 13, 6, 19, 12, 13, 18);
                    break;
                case TrailIcon.Restart:
                    canvas.Arc(12, 12, 8, -144, 153);
                    canvas.Line(false, 5.5f, 3, 5.5f, 8, 10.5f, 8);
                    break;
                case TrailIcon.Rotate:
                    canvas.Box(8.5f, 8.5f, 15.5f, 15.5f);
                    canvas.Arc(12, 12, 9, 185, 315);
                    canvas.Arc(12, 12, 9, 5, 135);
                    canvas.Line(false, 18, 2.5f, 18.5f, 6, 15, 6.4f);
                    canvas.Line(false, 6, 21.5f, 5.5f, 18, 9, 17.6f);
                    break;
                case TrailIcon.Help:
                    canvas.Circle(12, 12, 9);
                    canvas.Arc(12, 9, 2.5f, 180, 415);
                    canvas.Line(false, 13.4f, 11.1f, 12, 13);
                    canvas.Circle(12, 16.5f, 1, true);
                    break;
                case TrailIcon.Hint:
                    canvas.Arc(12, 9, 5, 140, 402);
                    canvas.Line(false, 8.2f, 12, 10, 15.5f, 14, 15.5f, 15.8f, 12);
                    canvas.Line(false, 10, 18, 14, 18);
                    canvas.Line(false, 11, 20.5f, 13, 20.5f);
                    break;
                case TrailIcon.Burst:
                    canvas.Line(true, 10, 4, 11.5f, 9, 17, 10.5f, 11.5f, 12, 10, 17, 8.5f, 12, 3, 10.5f, 8.5f, 9);
                    canvas.Line(false, 18.5f, 3, 18.5f, 8);
                    canvas.Line(false, 16, 5.5f, 21, 5.5f);
                    canvas.Line(false, 18, 14, 18, 21);
                    canvas.Line(false, 14.5f, 17.5f, 21.5f, 17.5f);
                    break;
                case TrailIcon.Wind:
                    canvas.Line(false, 3, 8, 13, 8);
                    canvas.Arc(13, 5, 3, -170, 90);
                    canvas.Line(false, 2, 12, 19, 12);
                    canvas.Arc(19, 9, 3, -88, 90);
                    canvas.Line(false, 6, 16, 15, 16);
                    canvas.Arc(15, 18.5f, 2.5f, -90, 155);
                    break;
                case TrailIcon.Coins:
                    canvas.Circle(10.5f, 11.5f, 7);
                    canvas.Line(false, 10.5f, 8.5f, 10.5f, 14.5f);
                    canvas.Arc(14, 12.5f, 7, -58, 112);
                    break;
                case TrailIcon.Map:
                    canvas.Line(true, 3, 6, 9, 3, 15, 6, 21, 3, 21, 18, 15, 21, 9, 18, 3, 21);
                    canvas.Line(false, 9, 3, 9, 18);
                    canvas.Line(false, 15, 6, 15, 21);
                    break;
                case TrailIcon.Check:
                    canvas.Line(false, 4, 12.5f, 9, 17.5f, 20, 6.5f);
                    break;
                case TrailIcon.Pin:
                    canvas.Line(true, 12, 22, 6, 14, 5, 10, 6, 6, 9, 3.5f, 15, 3.5f, 18, 6, 19, 10, 18, 14);
                    canvas.Circle(12, 10, 2);
                    break;
                case TrailIcon.Lock:
                    canvas.Box(5, 11, 19, 21);
                    canvas.Line(false, 8, 11, 8, 7, 9, 4.5f, 12, 3, 15, 4.5f, 16, 7, 16, 11);
                    canvas.Circle(12, 16, 1, true);
                    break;
                case TrailIcon.NoAds:
                    canvas.Box(3, 5, 21, 17);
                    canvas.Line(false, 9, 21, 15, 21);
                    canvas.Line(false, 4, 2, 20, 21);
                    break;
                case TrailIcon.ShoppingCart:
                    canvas.Line(false, 2, 4, 5, 4, 8, 16, 19, 16);
                    canvas.Line(false, 6, 7, 22, 7, 20, 13, 7.5f, 13);
                    canvas.Circle(9, 20, 1.4f, true);
                    canvas.Circle(18, 20, 1.4f, true);
                    break;
                case TrailIcon.Flame:
                    canvas.Fill(12, 1, 16, 6, 16.5f, 10, 19, 7, 21, 13, 20, 18, 17, 21, 12, 23,
                        7, 21, 4, 18, 3, 14, 5, 9, 7, 12, 10, 7);
                    context.painter2D.fillColor = Color.Lerp(tint, new Color(1f, .92f, .57f), .70f);
                    canvas.Fill(12, 10, 15, 15, 16, 18, 14.5f, 20, 12, 21, 9.5f, 20, 8, 18, 9, 15);
                    break;
                case TrailIcon.Wisdom:
                    canvas.Line(true, 12, 13, 8, 10, 3, 10, 3, 20, 8, 20, 12, 22, 16, 20, 21, 20, 21, 10, 16, 10);
                    canvas.Line(false, 12, 13, 12, 22);
                    canvas.Line(true, 12, 1, 13.5f, 4.5f, 17, 6, 13.5f, 7.5f, 12, 11, 10.5f, 7.5f, 7, 6, 10.5f, 4.5f);
                    break;
                case TrailIcon.Medal:
                    canvas.Line(false, 5, 2, 10, 2, 15, 10);
                    canvas.Line(false, 19, 2, 14, 2, 9, 10);
                    canvas.Circle(12, 15, 6.5f);
                    canvas.Circle(12, 15, 2, true);
                    break;
                case TrailIcon.Globe:
                    canvas.Circle(12, 12, 9);
                    canvas.Line(false, 3, 12, 21, 12);
                    canvas.Line(false, 12, 3, 9, 6.5f, 8, 12, 9, 17.5f, 12, 21, 15, 17.5f, 16, 12, 15, 6.5f, 12, 3);
                    break;
                case TrailIcon.Gift:
                    canvas.Box(5, 10, 19, 21);
                    canvas.Box(3, 7, 21, 11);
                    canvas.Line(false, 12, 7, 12, 21);
                    canvas.Line(false, 12, 7, 7, 7, 5.8f, 5.3f, 7.3f, 3.5f, 9.3f, 4.5f, 12, 7, 14.7f, 4.5f, 16.7f, 3.5f, 18.2f, 5.3f, 17, 7, 12, 7);
                    break;
                case TrailIcon.Stamp:
                    canvas.Line(true, 3, 4, 5, 5, 7, 4, 9, 5, 11, 4, 13, 5, 15, 4, 17, 5, 19, 4, 20, 6, 19, 8, 20, 10, 19, 12, 20, 14, 19, 16, 20, 18, 19, 20, 17, 19, 15, 20, 13, 19, 11, 20, 9, 19, 7, 20, 5, 19, 3, 20, 4, 17, 3, 14, 4, 11, 3, 8);
                    canvas.Box(7, 8, 16, 16);
                    break;
                case TrailIcon.Quote:
                    canvas.Fill(4, 7, 10, 7, 10, 13, 7, 17, 4.5f, 17, 6.5f, 13, 4, 13);
                    canvas.Fill(13, 7, 19, 7, 19, 13, 16, 17, 13.5f, 17, 15.5f, 13, 13, 13);
                    break;
                case TrailIcon.Trophy:
                    canvas.Line(false, 7, 4, 17, 4, 17, 11, 15, 14, 12, 15, 9, 14, 7, 11, 7, 4);
                    canvas.Line(false, 7, 6, 3, 6, 3, 9, 5, 12, 7.5f, 12);
                    canvas.Line(false, 17, 6, 21, 6, 21, 9, 19, 12, 16.5f, 12);
                    canvas.Line(false, 12, 15, 12, 20);
                    canvas.Line(false, 8, 20, 16, 20);
                    break;
                case TrailIcon.Tent:
                    canvas.Line(false, 2, 20, 12, 5, 22, 20, 2, 20);
                    canvas.Line(false, 9, 20, 12, 13, 15, 20);
                    canvas.Line(false, 9.5f, 3, 14.5f, 8);
                    break;
                case TrailIcon.Erase:
                    canvas.Line(true, 2.5f, 12, 9, 5.5f, 21, 5.5f, 21, 18.5f, 9, 18.5f);
                    canvas.Line(false, 11, 9, 17, 15);
                    canvas.Line(false, 17, 9, 11, 15);
                    break;
                case TrailIcon.Music:
                    canvas.Line(false, 9, 17, 9, 6, 20, 4, 20, 15);
                    canvas.Circle(6.5f, 17, 2.5f, true);
                    canvas.Circle(17.5f, 15, 2.5f, true);
                    break;
                case TrailIcon.Speaker:
                    canvas.Line(true, 4, 9, 8, 9, 13, 5, 13, 19, 8, 15, 4, 15);
                    canvas.Arc(14, 12, 4, -50, 50);
                    canvas.Arc(14, 12, 7, -50, 50);
                    break;
                case TrailIcon.Frame:
                    canvas.Box(4, 4, 20, 20);
                    canvas.Circle(12, 10, 2);
                    canvas.Arc(12, 18, 4, 192, 348);
                    break;
            }
        }

        private readonly struct IconCanvas
        {
            private readonly Painter2D painter;
            private readonly Vector2 origin;
            private readonly float scale;

            internal IconCanvas(Painter2D painter, Rect rect, Color tint)
            {
                this.painter = painter;
                scale = Mathf.Min(rect.width, rect.height) / 24f;
                origin = rect.center - Vector2.one * (12 * scale);
                painter.strokeColor = tint;
                painter.fillColor = tint;
                painter.lineWidth = scale * 1.65f;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
            }

            private Vector2 Point(float x, float y) => origin + new Vector2(x, y) * scale;

            internal void Line(bool closed, params float[] points)
            {
                Path(closed, points);
                painter.Stroke();
            }

            internal void Fill(params float[] points)
            {
                Path(true, points);
                painter.Fill();
            }

            internal void Box(float x, float y, float right, float bottom) =>
                Line(true, x, y, right, y, right, bottom, x, bottom);

            private void Path(bool closed, float[] points)
            {
                painter.BeginPath();
                painter.MoveTo(Point(points[0], points[1]));
                for (int i = 2; i < points.Length; i += 2)
                    painter.LineTo(Point(points[i], points[i + 1]));
                if (closed) painter.ClosePath();
            }

            internal void Arc(float x, float y, float radius, float start, float end)
            {
                painter.BeginPath();
                painter.Arc(Point(x, y), radius * scale, start, end);
                painter.Stroke();
            }

            internal void Circle(float x, float y, float radius, bool fill = false)
            {
                painter.BeginPath();
                painter.Arc(Point(x, y), radius * scale, 0, 360);
                if (fill) painter.Fill();
                else painter.Stroke();
            }
        }
    }
}
