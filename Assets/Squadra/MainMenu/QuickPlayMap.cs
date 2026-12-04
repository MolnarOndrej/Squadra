using System.Collections.Generic;
using Squadra.Preparation;
using Squadra.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The quick-play card's small map of a mission: each world a circle sized by its body, ringed in its
    /// owner's color (grey for neutral), with its starting Dart count. The mission's worlds are fitted into the
    /// element's box, keeping their layout's proportions.
    /// </summary>
    [UxmlElement]
    public sealed partial class QuickPlayMap : VisualElement
    {
        // Small bodies would vanish at the map's scale: a world is never drawn smaller than this, in pixels.
        const float SmallestRadius = 14f;
        const float RingGap = 5f;
        const float RingWidth = 3f;
        const float Margin = 18f;

        // The night side of a world: dark, with a little of its owner's color.
        static readonly Color Night = new Color(0.07f, 0.09f, 0.2f);
        const float OwnerShare = 0.3f;

        readonly List<Vector2> positions = new List<Vector2>();
        readonly List<float> radii = new List<float>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Label> counts = new List<Label>();
        Rect bounds;

        public QuickPlayMap()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => PlaceCounts());
        }

        /// <summary>Shows the worlds of <paramref name="mission"/>.</summary>
        public void Show(PreparedMission mission)
        {
            positions.Clear();
            radii.Clear();
            colors.Clear();
            foreach (Label count in counts)
                count.RemoveFromHierarchy();
            counts.Clear();

            bool first = true;
            foreach (PreparedWorld world in mission.Worlds)
            {
                var center = new Vector2(world.Position.X, world.Position.Y);
                positions.Add(center);
                radii.Add(world.Radius);
                colors.Add(Palette.OwnColor(world.Owner));

                var reach = new Rect(center.x - world.Radius, center.y - world.Radius, world.Radius * 2f, world.Radius * 2f);
                bounds = first ? reach : Rect.MinMaxRect(Mathf.Min(bounds.xMin, reach.xMin), Mathf.Min(bounds.yMin, reach.yMin),
                    Mathf.Max(bounds.xMax, reach.xMax), Mathf.Max(bounds.yMax, reach.yMax));
                first = false;

                var count = new Label(world.Darts.ToString()) { pickingMode = PickingMode.Ignore };
                count.AddToClassList("quick-map__count");
                if (world.Owner == Faction.Neutral) count.AddToClassList("quick-map__count--neutral");
                counts.Add(count);
                Add(count);
            }

            PlaceCounts();
            MarkDirtyRepaint();
        }

        // The scale from the mission's units to the box's pixels, and where its center lands.
        bool Fit(out float scale, out Vector2 offset)
        {
            Rect box = contentRect;
            scale = 0f;
            offset = Vector2.zero;
            if (positions.Count == 0 || box.width < 1f || box.height < 1f) return false;

            float width = Mathf.Max(bounds.width, 0.001f);
            float height = Mathf.Max(bounds.height, 0.001f);
            scale = Mathf.Min((box.width - Margin * 2f) / width, (box.height - Margin * 2f) / height);
            offset = box.center - bounds.center * scale;
            return scale > 0f;
        }

        // The game's map runs up the screen; the interface runs down.
        Vector2 ToBox(Vector2 point, float scale, Vector2 offset)
        {
            Vector2 flipped = new Vector2(point.x, bounds.yMin + bounds.yMax - point.y);
            return flipped * scale + offset;
        }

        void PlaceCounts()
        {
            if (!Fit(out float scale, out Vector2 offset)) return;

            for (int i = 0; i < counts.Count; i++)
            {
                Vector2 center = ToBox(positions[i], scale, offset);
                float radius = Mathf.Max(radii[i] * scale, SmallestRadius);
                Label count = counts[i];
                count.style.left = center.x - radius;
                count.style.top = center.y - radius;
                count.style.width = radius * 2f;
                count.style.height = radius * 2f;
                count.style.fontSize = Mathf.Clamp(radius * 0.55f, 14f, 26f);
            }
        }

        void Draw(MeshGenerationContext context)
        {
            if (!Fit(out float scale, out Vector2 offset)) return;

            Painter2D painter = context.painter2D;
            for (int i = 0; i < positions.Count; i++)
            {
                Vector2 center = ToBox(positions[i], scale, offset);
                float radius = Mathf.Max(radii[i] * scale, SmallestRadius);

                painter.fillColor = Color.Lerp(Night, colors[i], OwnerShare);
                painter.BeginPath();
                painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Fill();

                painter.strokeColor = colors[i];
                painter.lineWidth = RingWidth;
                painter.BeginPath();
                painter.Arc(center, radius + RingGap, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
            }
        }
    }
}
