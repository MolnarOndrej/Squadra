using System.Collections.Generic;
using Squadra.Simulation;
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
        readonly OrderPreviewStyle style;

        public OrderPreview(IReadOnlyList<WorldView> worlds, Transform parent, Material material, OrderPreviewStyle style,
            bool animated = true)
        {
            this.worlds = worlds;
            this.style = style;
            line = new LineStyle(Shapes.CreateQuad("Order Preview", parent, material, 8)) { Scroll = animated ? Scroll : 0f };
            line.Visible = false;
        }

        public void Refresh(Match match, Faction player, int source, int target)
        {
            Draw(source, match.CanLaunch(player, source, target) ? target : -1);
        }

        public void Draw(int source, int target)
        {
            bool show = source >= 0 && target >= 0 && source != target;
            line.Visible = show;
            if (!show) return;

            var path = new FlightPath(worlds[source], worlds[target]);
            LineTuning tuning = style.Preview;
            line.Shape(tuning);
            line.Tint = Palette.Hdr(style.PreviewColor, tuning.Brightness, tuning.Opacity);
            line.Set(path.Start, path.End);
        }
    }
}
