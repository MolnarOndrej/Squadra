using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// A small vector sign at the base of operations: a place's emblem, or the mark of a building site. Drawn in the element's
    /// text color, on a 24 by 24 grid scaled to fit its box, with the round strokes of the menus' icons
    /// (<see cref="MenuIcon"/>). Each emblem is a filled shape with a few strokes at most, so that it still reads at 15 pixels.
    /// </summary>
    [UxmlElement]
    public sealed partial class PlaceSign : VisualElement
    {
        const float Grid = 24f;
        const float Stroke = 2f;

        PlaceSignKind kind;

        // Where the grid's origin is on the element and how large one grid unit is, for this drawing.
        Vector2 origin;
        float unit;

        [UxmlAttribute]
        public PlaceSignKind Kind
        {
            get => kind;
            set
            {
                if (value == kind) return;

                kind = value;
                MarkDirtyRepaint();
            }
        }

        public PlaceSign()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        Vector2 At(float x, float y) => origin + new Vector2(x, y) * unit;

        void Draw(MeshGenerationContext context)
        {
            Rect box = contentRect;
            unit = Mathf.Min(box.width, box.height) / Grid;
            if (unit <= 0f || kind == PlaceSignKind.None) return;

            origin = box.center - new Vector2(Grid, Grid) * (0.5f * unit);
            Painter2D painter = context.painter2D;
            painter.strokeColor = resolvedStyle.color;
            painter.fillColor = resolvedStyle.color;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.lineWidth = Stroke * unit;

            switch (kind)
            {
                case PlaceSignKind.Works: DrawWorks(painter); break;
                case PlaceSignKind.CrownedStar: DrawCrownedStar(painter); break;
                case PlaceSignKind.Slip: DrawSlip(painter); break;
                case PlaceSignKind.Hangar: DrawHangar(painter); break;
                case PlaceSignKind.Gates: DrawGates(painter); break;
                case PlaceSignKind.Target: DrawTarget(painter); break;
                case PlaceSignKind.Dome: DrawDome(painter); break;
                case PlaceSignKind.Drop: DrawDrop(painter); break;
                case PlaceSignKind.Wrench: DrawWrench(painter); break;
            }
        }

        void DrawWorks(Painter2D painter)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = 1f + 7.6f * i;
                painter.BeginPath();
                painter.MoveTo(At(x + 3.4f, 5f));
                painter.LineTo(At(x + 7.4f, 5f));
                painter.LineTo(At(x + 4f, 19f));
                painter.LineTo(At(x, 19f));
                painter.ClosePath();
                painter.Fill();
            }
        }

        void DrawCrownedStar(Painter2D painter)
        {
            painter.lineWidth = 1f * unit;
            painter.BeginPath();
            for (int i = 0; i < 10; i++)
            {
                float angle = (-90f + 36f * i) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 7.6f : 3.5f;
                Vector2 point = At(12f + Mathf.Cos(angle) * radius, 16f + Mathf.Sin(angle) * radius);
                if (i == 0) painter.MoveTo(point);
                else painter.LineTo(point);
            }

            painter.ClosePath();
            painter.Fill();
            painter.Stroke();

            // The crown stands clear of the star, or the two run together at the size of a title.
            painter.BeginPath();
            painter.MoveTo(At(6.6f, 5.6f));
            painter.LineTo(At(5f, 1.2f));
            painter.LineTo(At(9.2f, 3.2f));
            painter.LineTo(At(12f, 0.6f));
            painter.LineTo(At(14.8f, 3.2f));
            painter.LineTo(At(19f, 1.2f));
            painter.LineTo(At(17.4f, 5.6f));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }

        void DrawSlip(Painter2D painter)
        {
            painter.BeginPath();
            painter.MoveTo(At(8.6f, 14.8f));
            painter.LineTo(At(12.4f, 12.4f));
            painter.LineTo(At(17f, 13.4f));
            painter.LineTo(At(19.2f, 17f));
            painter.LineTo(At(17f, 21.4f));
            painter.LineTo(At(11.8f, 22.4f));
            painter.LineTo(At(8f, 19.4f));
            painter.ClosePath();
            painter.Fill();

            painter.BeginPath();
            painter.MoveTo(At(1.8f, 18.6f));
            painter.BezierCurveTo(At(2f, 11.6f), At(5f, 7.8f), At(10.6f, 6.6f));
            painter.Stroke();
            FillDart(painter, 16.8f, 5.6f, -6f, 1.15f);
        }

        void DrawHangar(Painter2D painter)
        {
            painter.BeginPath();
            painter.MoveTo(At(1.8f, 10.4f));
            painter.LineTo(At(12f, 2.6f));
            painter.LineTo(At(22.2f, 10.4f));
            painter.MoveTo(At(4.4f, 9.2f));
            painter.LineTo(At(4.4f, 21.4f));
            painter.MoveTo(At(19.6f, 9.2f));
            painter.LineTo(At(19.6f, 21.4f));
            painter.Stroke();
            FillDart(painter, 12f, 15.4f, -90f, 1.12f);
        }

        void DrawGates(Painter2D painter)
        {
            painter.lineWidth = 2.2f * unit;
            Ring(painter, 6.8f, 15.4f, 5f, 7.2f);
            painter.lineWidth = 1.9f * unit;
            Ring(painter, 15.6f, 8.6f, 3.2f, 4.6f);
            painter.lineWidth = 1.6f * unit;
            Ring(painter, 21.2f, 4f, 1.7f, 2.6f);
        }

        void DrawTarget(Painter2D painter)
        {
            painter.BeginPath();
            painter.Arc(At(12f, 12f), 7.6f * unit, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Stroke();
            painter.BeginPath();
            painter.Arc(At(12f, 12f), 2.9f * unit, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
            painter.BeginPath();
            painter.MoveTo(At(12f, 1.2f));
            painter.LineTo(At(12f, 6.4f));
            painter.MoveTo(At(12f, 17.6f));
            painter.LineTo(At(12f, 22.8f));
            painter.MoveTo(At(1.2f, 12f));
            painter.LineTo(At(6.4f, 12f));
            painter.MoveTo(At(17.6f, 12f));
            painter.LineTo(At(22.8f, 12f));
            painter.Stroke();
        }

        void DrawDome(Painter2D painter)
        {
            painter.BeginPath();
            painter.MoveTo(At(2.8f, 18.6f));
            painter.Arc(At(12f, 14.6f), 9.2f * unit, Angle.Degrees(180f), Angle.Degrees(360f));
            painter.LineTo(At(21.2f, 18.6f));
            painter.MoveTo(At(1.4f, 19.6f));
            painter.LineTo(At(22.6f, 19.6f));
            painter.Stroke();
            painter.BeginPath();
            painter.MoveTo(At(7.6f, 16.2f));
            painter.Arc(At(12f, 14.6f), 4.4f * unit, Angle.Degrees(180f), Angle.Degrees(360f));
            painter.LineTo(At(16.4f, 16.2f));
            painter.ClosePath();
            painter.Fill();
        }

        void DrawDrop(Painter2D painter)
        {
            painter.lineWidth = 0.8f * unit;
            painter.BeginPath();
            painter.MoveTo(At(12f, 1.6f));
            painter.BezierCurveTo(At(15f, 6.4f), At(19.6f, 10.2f), At(19.6f, 15f));
            painter.Arc(At(12f, 15f), 7.6f * unit, Angle.Degrees(0f), Angle.Degrees(180f));
            painter.BezierCurveTo(At(4.4f, 10.2f), At(9f, 6.4f), At(12f, 1.6f));
            painter.ClosePath();
            // A light on its side, left open.
            painter.MoveTo(At(7f, 14.8f));
            painter.BezierCurveTo(At(7f, 17.8f), At(9f, 20f), At(12f, 20.2f));
            painter.LineTo(At(12f, 18.4f));
            painter.BezierCurveTo(At(10.2f, 18.2f), At(8.8f, 16.8f), At(8.8f, 14.8f));
            painter.ClosePath();
            painter.Fill(FillRule.OddEven);
        }

        void DrawWrench(Painter2D painter)
        {
            // The jaws open to the upper right, in line with the handle.
            painter.lineCap = LineCap.Butt;
            painter.lineWidth = 3.6f * unit;
            painter.BeginPath();
            painter.Arc(At(16f, 8f), 5f * unit, Angle.Degrees(-8f), Angle.Degrees(278f));
            painter.Stroke();
            painter.lineCap = LineCap.Round;
            painter.lineWidth = 4.2f * unit;
            painter.BeginPath();
            painter.MoveTo(At(11.8f, 12.2f));
            painter.LineTo(At(4.4f, 19.6f));
            painter.Stroke();
        }

        void Ring(Painter2D painter, float x, float y, float wide, float tall)
        {
            // Four curves come as close to an ellipse as the eye can tell.
            const float Round = 0.5523f;
            float w = wide * Round;
            float t = tall * Round;
            painter.BeginPath();
            painter.MoveTo(At(x, y - tall));
            painter.BezierCurveTo(At(x + w, y - tall), At(x + wide, y - t), At(x + wide, y));
            painter.BezierCurveTo(At(x + wide, y + t), At(x + w, y + tall), At(x, y + tall));
            painter.BezierCurveTo(At(x - w, y + tall), At(x - wide, y + t), At(x - wide, y));
            painter.BezierCurveTo(At(x - wide, y - t), At(x - w, y - tall), At(x, y - tall));
            painter.ClosePath();
            painter.Stroke();
        }

        // A Dart from above with its notched tail, its nose toward the heading, in degrees clockwise from the right.
        void FillDart(Painter2D painter, float x, float y, float heading, float scale)
        {
            float turn = heading * Mathf.Deg2Rad;
            var ahead = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * scale;
            var aside = new Vector2(-ahead.y, ahead.x);
            Vector2 Point(float along, float across) =>
                At(x + ahead.x * along + aside.x * across, y + ahead.y * along + aside.y * across);

            painter.BeginPath();
            painter.MoveTo(Point(5.6f, 0f));
            painter.LineTo(Point(-3.8f, 4.4f));
            painter.LineTo(Point(-1.8f, 0f));
            painter.LineTo(Point(-3.8f, -4.4f));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
