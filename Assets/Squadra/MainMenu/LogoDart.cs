using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// A Dart of the main menu, pointing up and drawn like the menu's Dart icon: the logo's two A's, and the
    /// formation flying along the planet edge.
    /// The Dart fills the top half of the element, its foot on the line where the letters stand; with an engine,
    /// a soft glow sits at its tail and a dotted trail hangs in the bottom half. Its color comes from the
    /// <c>--icon-color</c> style variable, as a menu icon's does.
    /// </summary>
    public sealed class LogoDart : VisualElement
    {
        static readonly CustomStyleProperty<Color> ColorProperty = new CustomStyleProperty<Color>("--icon-color");

        // The glow is a stack of faint circles, since the painter has no soft brush.
        const int GlowRings = 12;
        const float GlowAlpha = 0.035f;
        const int TrailDots = 4;

        readonly bool engine;
        readonly VisualElement glow;
        Color color = Color.white;

        public LogoDart(bool engine)
        {
            this.engine = engine;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);

            if (!engine) return;

            // The glow is an element of its own so that its strength changes through opacity alone, without
            // drawing the Dart again every frame of a flight.
            glow = new VisualElement { pickingMode = PickingMode.Ignore };
            glow.style.position = Position.Absolute;
            glow.style.left = 0;
            glow.style.top = 0;
            glow.style.right = 0;
            glow.style.bottom = 0;
            glow.generateVisualContent += DrawGlow;
            Add(glow);
        }

        /// <summary>How bright the engine glows, from 0 (off) to 1 (full thrust). Only a Dart with an engine has one.</summary>
        public float Engine
        {
            set
            {
                if (glow != null) glow.style.opacity = Mathf.Clamp01(value);
            }
        }

        void OnStyleResolved(CustomStyleResolvedEvent resolved)
        {
            if (!resolved.customStyle.TryGetValue(ColorProperty, out Color value) || value == color) return;

            color = value;
            MarkDirtyRepaint();
            glow?.MarkDirtyRepaint();
        }

        // The Dart in the top half of the box: its height, and its center.
        float DartHeight => Mathf.Min(contentRect.height * 0.5f, contentRect.width / 0.68f);

        Vector2 DartCenter => new Vector2(contentRect.center.x, contentRect.y + contentRect.height * 0.5f - DartHeight * 0.5f);

        void Draw(MeshGenerationContext context)
        {
            float height = DartHeight;
            if (height < 1f) return;

            Vector2 center = DartCenter;
            Painter2D painter = context.painter2D;
            painter.fillColor = color;
            painter.BeginPath();
            MenuIcon.TraceDart(painter, center, height);
            painter.Fill();

            if (!engine) return;

            // The dotted trail, fading and thinning away from the tail notch.
            for (int i = 0; i < TrailDots; i++)
            {
                float along = (i + 1) / (float)TrailDots;
                painter.fillColor = new Color(color.r, color.g, color.b, 0.75f * (1f - along * 0.8f));
                painter.BeginPath();
                painter.Arc(center + new Vector2(0f, height * (0.36f + 0.2f * (i + 1))), height * (0.05f - 0.008f * i),
                    Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Fill();
            }
        }

        void DrawGlow(MeshGenerationContext context)
        {
            float height = DartHeight;
            if (height < 1f) return;

            Vector2 tail = DartCenter + new Vector2(0f, height * 0.4f);
            Painter2D painter = context.painter2D;
            painter.fillColor = new Color(color.r, color.g, color.b, GlowAlpha);
            for (int i = 0; i < GlowRings; i++)
            {
                painter.BeginPath();
                painter.Arc(tail, height * (0.05f + 0.024f * i), Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Fill();
            }

            // A white-hot core at the nozzle.
            painter.fillColor = new Color(1f, 1f, 1f, 0.8f);
            painter.BeginPath();
            painter.Arc(tail, height * 0.045f, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
        }
    }
}
