using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// A small vector icon for the menu, drawn to fit the element's box. Its color comes from the
    /// <c>--icon-color</c> style variable, so a parent's state class can recolor it.
    /// </summary>
    [UxmlElement]
    public sealed partial class MenuIcon : VisualElement
    {
        static readonly CustomStyleProperty<Color> ColorProperty = new CustomStyleProperty<Color>("--icon-color");

        MenuIconKind kind;
        Color color = Color.white;

        [UxmlAttribute]
        public MenuIconKind Kind
        {
            get => kind;
            set
            {
                kind = value;
                MarkDirtyRepaint();
            }
        }

        public MenuIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
        }

        void OnStyleResolved(CustomStyleResolvedEvent resolved)
        {
            if (!resolved.customStyle.TryGetValue(ColorProperty, out Color value) || value == color) return;

            color = value;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Rect box = contentRect;
            float size = Mathf.Min(box.width, box.height);
            if (size < 1f) return;

            // Every shape below is laid out in a unit square centered in the box.
            var origin = new Vector2(box.x + (box.width - size) * 0.5f, box.y + (box.height - size) * 0.5f);
            Vector2 At(float x, float y) => origin + new Vector2(x, y) * size;

            Painter2D painter = context.painter2D;
            painter.strokeColor = color;
            painter.fillColor = color;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;

            switch (kind)
            {
                case MenuIconKind.Lock:
                    painter.lineWidth = size * 0.1f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.32f, 0.48f));
                    painter.LineTo(At(0.32f, 0.33f));
                    painter.Arc(At(0.5f, 0.33f), size * 0.18f, Angle.Degrees(180f), Angle.Degrees(360f));
                    painter.LineTo(At(0.68f, 0.48f));
                    painter.Stroke();

                    float corner = size * 0.07f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.2f, 0.46f) + new Vector2(corner, 0f));
                    painter.ArcTo(At(0.8f, 0.46f), At(0.8f, 0.9f), corner);
                    painter.ArcTo(At(0.8f, 0.9f), At(0.2f, 0.9f), corner);
                    painter.ArcTo(At(0.2f, 0.9f), At(0.2f, 0.46f), corner);
                    painter.ArcTo(At(0.2f, 0.46f), At(0.8f, 0.46f), corner);
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case MenuIconKind.Check:
                    painter.lineWidth = size * 0.13f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.2f, 0.53f));
                    painter.LineTo(At(0.42f, 0.74f));
                    painter.LineTo(At(0.8f, 0.28f));
                    painter.Stroke();
                    break;

                case MenuIconKind.Dart:
                    painter.BeginPath();
                    TraceDart(painter, At(0.5f, 0.5f), size * 0.84f);
                    painter.Fill();
                    break;

                case MenuIconKind.Sandbox:
                    painter.lineWidth = size * 0.085f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.5f, 0.12f));
                    painter.LineTo(At(0.85f, 0.31f));
                    painter.LineTo(At(0.85f, 0.69f));
                    painter.LineTo(At(0.5f, 0.88f));
                    painter.LineTo(At(0.15f, 0.69f));
                    painter.LineTo(At(0.15f, 0.31f));
                    painter.ClosePath();
                    painter.MoveTo(At(0.15f, 0.31f));
                    painter.LineTo(At(0.5f, 0.5f));
                    painter.LineTo(At(0.85f, 0.31f));
                    painter.MoveTo(At(0.5f, 0.5f));
                    painter.LineTo(At(0.5f, 0.88f));
                    painter.Stroke();
                    break;

                case MenuIconKind.Players:
                    painter.lineWidth = size * 0.085f;
                    painter.BeginPath();
                    painter.Arc(At(0.38f, 0.34f), size * 0.14f, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.Arc(At(0.38f, 0.86f), size * 0.25f, Angle.Degrees(180f), Angle.Degrees(360f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.Arc(At(0.7f, 0.3f), size * 0.11f, Angle.Degrees(-120f), Angle.Degrees(120f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.Arc(At(0.7f, 0.82f), size * 0.2f, Angle.Degrees(255f), Angle.Degrees(360f));
                    painter.Stroke();
                    break;

                case MenuIconKind.Settings:
                    painter.lineWidth = size * 0.085f;
                    painter.BeginPath();
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 0.24f + 0.26f * i;
                        painter.MoveTo(At(0.14f, y));
                        painter.LineTo(At(0.86f, y));
                    }

                    painter.Stroke();
                    painter.BeginPath();
                    painter.Arc(At(0.66f, 0.24f), size * 0.1f, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.Fill();
                    painter.BeginPath();
                    painter.Arc(At(0.34f, 0.5f), size * 0.1f, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.Fill();
                    painter.BeginPath();
                    painter.Arc(At(0.58f, 0.76f), size * 0.1f, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.Fill();
                    break;

                case MenuIconKind.Power:
                    painter.lineWidth = size * 0.1f;
                    painter.BeginPath();
                    painter.Arc(At(0.5f, 0.55f), size * 0.32f, Angle.Degrees(-55f), Angle.Degrees(235f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.MoveTo(At(0.5f, 0.12f));
                    painter.LineTo(At(0.5f, 0.48f));
                    painter.Stroke();
                    break;

                case MenuIconKind.Restart:
                    // Clockwise from the upper right round to the top, leaving a gap the arrowhead points into.
                    painter.lineWidth = size * 0.1f;
                    painter.BeginPath();
                    painter.Arc(At(0.5f, 0.5f), size * 0.3f, Angle.Degrees(-30f), Angle.Degrees(245f));
                    painter.Stroke();
                    float end = 250f * Mathf.Deg2Rad;
                    Vector2 point = At(0.5f, 0.5f) + new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * (size * 0.3f);
                    var along = new Vector2(-Mathf.Sin(end), Mathf.Cos(end));
                    var across = new Vector2(along.y, -along.x);
                    painter.BeginPath();
                    painter.MoveTo(point + along * (size * 0.2f));
                    painter.LineTo(point - along * (size * 0.04f) + across * (size * 0.17f));
                    painter.LineTo(point - along * (size * 0.04f) - across * (size * 0.17f));
                    painter.ClosePath();
                    painter.Fill();
                    break;

                case MenuIconKind.Exit:
                    painter.lineWidth = size * 0.085f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.56f, 0.32f));
                    painter.LineTo(At(0.56f, 0.14f));
                    painter.LineTo(At(0.16f, 0.14f));
                    painter.LineTo(At(0.16f, 0.86f));
                    painter.LineTo(At(0.56f, 0.86f));
                    painter.LineTo(At(0.56f, 0.68f));
                    painter.MoveTo(At(0.4f, 0.5f));
                    painter.LineTo(At(0.88f, 0.5f));
                    painter.MoveTo(At(0.73f, 0.35f));
                    painter.LineTo(At(0.88f, 0.5f));
                    painter.LineTo(At(0.73f, 0.65f));
                    painter.Stroke();
                    break;

                case MenuIconKind.Launch:
                    // The plane's nose at the right, its folded tail notched in at the left.
                    painter.lineWidth = size * 0.085f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.21f, 0.17f));
                    painter.LineTo(At(0.83f, 0.5f));
                    painter.LineTo(At(0.21f, 0.83f));
                    painter.LineTo(At(0.37f, 0.5f));
                    painter.ClosePath();
                    painter.Stroke();
                    break;

                case MenuIconKind.Play:
                    // Filled, and stroked thinly as well to round its corners.
                    painter.lineWidth = size * 0.06f;
                    painter.BeginPath();
                    painter.MoveTo(At(0.29f, 0.19f));
                    painter.LineTo(At(0.79f, 0.5f));
                    painter.LineTo(At(0.29f, 0.81f));
                    painter.ClosePath();
                    painter.Fill();
                    painter.Stroke();
                    break;

                default:
                    float tip = kind == MenuIconKind.Previous ? 0.36f : 0.64f;
                    float tail = kind == MenuIconKind.Previous ? 0.6f : 0.4f;
                    painter.lineWidth = size * 0.12f;
                    painter.BeginPath();
                    painter.MoveTo(At(tail, 0.2f));
                    painter.LineTo(At(tip, 0.5f));
                    painter.LineTo(At(tail, 0.8f));
                    painter.Stroke();
                    break;
            }
        }

        /// <summary>
        /// Traces the outline of a Dart seen from above, pointing up, centered on <paramref name="center"/> and
        /// <paramref name="height"/> tall: a narrow arrowhead with the tail notch at its foot. The caller fills it.
        /// </summary>
        public static void TraceDart(Painter2D painter, Vector2 center, float height)
        {
            Vector2 At(float x, float y) => center + new Vector2(x, y) * height;

            painter.MoveTo(At(0f, -0.5f));
            painter.LineTo(At(0.34f, 0.5f));
            painter.LineTo(At(0f, 0.3f));
            painter.LineTo(At(-0.34f, 0.5f));
            painter.ClosePath();
        }
    }
}
