using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>Draws the pending fleet order between the two worlds' orbits.</summary>
    sealed class OrderPreview
    {
        // How fast the preview's dashes scroll toward the target, in world units per second.
        const float Scroll = 1.15f;

        readonly IReadOnlyList<WorldView> worlds;
        readonly LineStyle line;
        readonly RouteStyle style;

        public OrderPreview(IReadOnlyList<WorldView> worlds, Transform parent, Material material, RouteStyle style)
        {
            this.worlds = worlds;
            this.style = style;
            line = new LineStyle(Shapes.CreateQuad("Order Preview", parent, material, 8)) { Scroll = Scroll };
            line.Visible = false;
        }

        public void Draw(int source, int target)
        {
            bool show = source >= 0 && target >= 0 && source != target;
            line.Visible = show;
            if (!show) return;

            Vector2 delta = worlds[target].Position - worlds[source].Position;
            Vector2 direction = delta.sqrMagnitude > 1e-6f ? delta.normalized : Vector2.right;
            Vector2 from = worlds[source].Position + direction * worlds[source].OrbitRadius;
            Vector2 to = worlds[target].Position - direction * worlds[target].OrbitRadius;
            LineTuning tuning = style.Preview;
            line.Shape(tuning);
            line.Tint = Palette.Hdr(style.PreviewColor, tuning.Brightness, tuning.Opacity);
            line.Set(from, to);
        }
    }
}
