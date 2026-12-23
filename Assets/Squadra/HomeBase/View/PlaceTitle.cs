using System;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The title over a place: its name in its color and the short line for its state, on a thin stem that stands on
    /// the place. It is the control the player points at and the keyboard moves between. A place that can't be entered
    /// keeps a working title, so it can still be highlighted; only choosing it does nothing.
    /// </summary>
    sealed class PlaceTitle
    {
        const string LitClass = "place-title--lit";
        const string LockedClass = "place-title--locked";
        const string NewClass = "place-title--new";
        const string EmptyClass = "place-title__line--empty";
        const float EdgeMargin = 16f;

        readonly VisualElement anchor;
        readonly Label line;
        readonly Color color;
        Vector2 placed = new Vector2(float.NaN, float.NaN);

        public PlaceTitle(VisualElement layer, HomePlace place, Action onChosen, Action onHighlighted)
        {
            color = place.Color;
            anchor = new VisualElement { pickingMode = PickingMode.Ignore };
            anchor.AddToClassList("place-anchor");
            Button = new Button { name = "title-" + place.Id, text = string.Empty };
            Button.AddToClassList("place-title");
            var name = new Label(place.Name) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("place-title__name");
            name.style.color = color;
            line = new Label { pickingMode = PickingMode.Ignore };
            line.AddToClassList("place-title__line");
            Button.Add(name);
            Button.Add(line);
            var stem = new VisualElement { pickingMode = PickingMode.Ignore };
            stem.AddToClassList("place-stem");
            stem.style.backgroundColor = color;
            anchor.Add(stem);
            anchor.Add(Button);
            layer.Add(anchor);

            Button.clicked += onChosen;
            Button.RegisterCallback<FocusInEvent>(_ => onHighlighted());
        }

        public Button Button { get; }

        /// <summary>The point of the panel the title stands on.</summary>
        public Vector2 Point => placed;

        public void Say(PlaceState state, string text)
        {
            line.text = text;
            line.EnableInClassList(EmptyClass, string.IsNullOrEmpty(text));
            anchor.EnableInClassList(LockedClass, !PlaceRules.CanEnter(state));
            anchor.EnableInClassList(NewClass, state == PlaceState.New);
        }

        public void Light(bool lit)
        {
            anchor.EnableInClassList(LitClass, lit);
            StyleColor edge = lit ? new StyleColor(new Color(color.r, color.g, color.b, 0.75f)) : new StyleColor(StyleKeyword.Null);
            Button.style.borderLeftColor = edge;
            Button.style.borderRightColor = edge;
            Button.style.borderTopColor = edge;
            Button.style.borderBottomColor = edge;
            if (lit) anchor.BringToFront();
        }

        /// <summary>Shows a press on the place itself as one on its title.</summary>
        public void Press(bool pressed)
        {
            Button.EnableInClassList(DisabledPress.PressedClass, pressed);
        }

        /// <summary>Stands the title on a point of the panel, kept inside a panel of the given size.</summary>
        public void StandAt(Vector2 point, Vector2 panel)
        {
            float half = Button.layout.width * 0.5f + EdgeMargin;
            float tall = Button.layout.height + EdgeMargin;
            if (float.IsNaN(half) || float.IsNaN(tall)) return;

            // In whole pixels of the panel the text would step along as the camera sways.
            point.x = Mathf.Clamp(point.x, half, Mathf.Max(half, panel.x - half));
            point.y = Mathf.Clamp(point.y, tall, Mathf.Max(tall, panel.y - EdgeMargin));
            if ((point - placed).sqrMagnitude < 0.0025f) return;

            placed = point;
            anchor.style.translate = new Translate(point.x, point.y);
        }
    }
}
