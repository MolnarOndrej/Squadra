using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The model's named points drawn over the Showcase's view: a ring at each point with its name beside it,
    /// and an arrow for a point that has a direction, such as the way a gun fires. They are drawn on the
    /// interface, over the model, so none hides inside it, and follow the model as it moves and banks.
    /// </summary>
    public sealed class ShowcaseMarkers : VisualElement
    {
        const float RingRadius = 5f;
        const float ArrowLength = 46f;
        const float HeadSize = 9f;

        // How far along a point's direction, in world units, is projected to find which way its arrow points
        // on screen.
        const float DirectionProbe = 0.05f;

        static readonly Color RingColor = Palette.Accent;
        static readonly Color ArrowColor = Palette.Accent;

        readonly List<Label> labels = new List<Label>();
        readonly List<Vector2> places = new List<Vector2>();
        readonly List<Vector2> arrows = new List<Vector2>(); // on screen and one long, or zero for none
        INamedPoints points;

        public ShowcaseMarkers()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("showcase-markers");
            generateVisualContent += Draw;
        }

        /// <summary>Shows the points of another model, or none.</summary>
        public void ShowPointsOf(INamedPoints named)
        {
            points = named;
            int count = named != null ? named.PointCount : 0;
            while (labels.Count < count)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("showcase-marker");
                Add(label);
                labels.Add(label);
                places.Add(Vector2.zero);
                arrows.Add(Vector2.zero);
            }

            for (int i = 0; i < labels.Count; i++)
            {
                bool used = i < count;
                labels[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (used) labels[i].text = named.PointName(i);
            }

            MarkDirtyRepaint();
        }

        /// <summary>Puts the markers where the points are now, as <paramref name="camera"/> sees them. Called every frame they show.</summary>
        public void Place(Camera camera)
        {
            if (points == null || panel == null || camera == null) return;

            int count = Mathf.Min(points.PointCount, labels.Count);
            for (int i = 0; i < count; i++)
            {
                Vector3 at = points.PointPosition(i);
                Vector2 place = ToPanel(camera, at, out bool inFront);
                places[i] = place;
                arrows[i] = Vector2.zero;
                if (points.TryPointDirection(i, out Vector3 direction))
                {
                    Vector2 ahead = ToPanel(camera, at + direction * DirectionProbe, out bool aheadInFront);
                    Vector2 along = ahead - place;
                    if (inFront && aheadInFront && along.sqrMagnitude > 0.0001f) arrows[i] = along.normalized;
                }

                Label label = labels[i];
                label.style.visibility = inFront ? Visibility.Visible : Visibility.Hidden;
                label.style.left = place.x + RingRadius + 4f;
                label.style.top = place.y - 10f;
            }

            MarkDirtyRepaint();
        }

        Vector2 ToPanel(Camera camera, Vector3 world, out bool inFront)
        {
            Vector3 screen = camera.WorldToScreenPoint(world);
            inFront = screen.z > 0f;
            return RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
        }

        void Draw(MeshGenerationContext context)
        {
            if (points == null) return;

            Painter2D painter = context.painter2D;
            painter.lineWidth = 2f;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            int count = Mathf.Min(points.PointCount, labels.Count);
            for (int i = 0; i < count; i++)
            {
                if (labels[i].resolvedStyle.visibility == Visibility.Hidden) continue;

                Vector2 place = places[i];
                painter.strokeColor = RingColor;
                painter.BeginPath();
                painter.Arc(place, RingRadius, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();

                Vector2 along = arrows[i];
                if (along == Vector2.zero) continue;

                Vector2 tip = place + along * ArrowLength;
                var across = new Vector2(-along.y, along.x);
                painter.strokeColor = ArrowColor;
                painter.BeginPath();
                painter.MoveTo(place + along * RingRadius);
                painter.LineTo(tip);
                painter.Stroke();

                painter.fillColor = ArrowColor;
                painter.BeginPath();
                painter.MoveTo(tip + along * 2f);
                painter.LineTo(tip - along * HeadSize + across * (HeadSize * 0.5f));
                painter.LineTo(tip - along * HeadSize - across * (HeadSize * 0.5f));
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
