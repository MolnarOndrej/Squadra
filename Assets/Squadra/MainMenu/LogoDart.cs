using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// A Dart of the logo, standing in for an A: pointing up and drawn like the menu's Dart icon, as tall as the
    /// element with its foot on the element's bottom, where the letters stand. Its color comes from the
    /// <c>--icon-color</c> style variable, as a menu icon's does.
    /// </summary>
    public sealed class LogoDart : VisualElement
    {
        static readonly CustomStyleProperty<Color> ColorProperty = new CustomStyleProperty<Color>("--icon-color");

        Color color = Color.white;

        public LogoDart()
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
            float height = Mathf.Min(contentRect.height, contentRect.width / 0.68f);
            if (height < 1f) return;

            var center = new Vector2(contentRect.center.x, contentRect.yMax - height * 0.5f);
            Painter2D painter = context.painter2D;
            painter.fillColor = color;
            painter.BeginPath();
            MenuIcon.TraceDart(painter, center, height);
            painter.Fill();
        }
    }
}
