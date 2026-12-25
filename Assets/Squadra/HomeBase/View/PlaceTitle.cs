using System;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The title over a place: its name in its color and the short line for its state, on a thin stem whose foot stands on
    /// the place. It is the control the player points at and the keyboard moves between. A place that can't be entered
    /// keeps a working title, so it can still be highlighted; only choosing it does nothing. It has no edge of its own, and
    /// a building site's is smaller too.
    /// </summary>
    sealed class PlaceTitle
    {
        const string LitClass = "place-title--lit";
        const string SiteClass = "place-title--site";
        const string NewClass = "place-title--new";
        const string EmptyClass = "place-title__line--empty";
        const string WaitingClass = "place-title--waiting";
        const float EdgeMargin = 16f;

        // How strongly the edge shows the place's color: highlighted, and at rest on a place that can be entered.
        const float LitEdge = 0.75f;
        const float OpenEdge = 0.4f;

        readonly VisualElement anchor;
        readonly Label line;
        readonly Color color;
        Vector2 placed = new Vector2(float.NaN, float.NaN);
        bool open;
        bool lit;
        bool waiting;

        /// <param name="order">The place's number in the list. Tab follows it, also after a highlighted title was brought to
        /// the front, which changes the order the titles are drawn in.</param>
        public PlaceTitle(VisualElement layer, HomePlace place, int order, Action onChosen, Action onHighlighted)
        {
            color = place.Color;
            anchor = new VisualElement { pickingMode = PickingMode.Ignore };
            anchor.AddToClassList("place-anchor");
            Button = new Button { name = "title-" + place.Id, text = string.Empty, tabIndex = order + 1 };
            Button.AddToClassList("place-title");
            Button.Add(Part("place-title__halo", color, true));
            var name = new Label(place.Name) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("place-title__name");
            name.style.color = color;
            line = new Label { pickingMode = PickingMode.Ignore };
            line.AddToClassList("place-title__line");
            Button.Add(name);
            Button.Add(line);
            anchor.Add(Part("place-stem", color, false));
            anchor.Add(Part("place-stem__light", color, false));
            anchor.Add(Part("place-foot", color, false));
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
            open = PlaceRules.CanEnter(state);
            line.text = text;
            line.EnableInClassList(EmptyClass, string.IsNullOrEmpty(text));
            anchor.EnableInClassList(SiteClass, state == PlaceState.UnderConstruction);
            anchor.EnableInClassList(NewClass, state == PlaceState.New);
            ShowEdge();
        }

        /// <summary>
        /// Hides the title until the base's lights have reached its place. It can be chosen and highlighted all the while.
        /// </summary>
        public void Wait()
        {
            waiting = true;
            anchor.AddToClassList(WaitingClass);
        }

        /// <summary>Fades a waiting title in.</summary>
        public void Appear()
        {
            if (!waiting) return;

            waiting = false;
            anchor.RemoveFromClassList(WaitingClass);
        }

        public void Light(bool on)
        {
            // Whoever is there before the lights sees at once what they have highlighted.
            if (on) Appear();
            lit = on;
            anchor.EnableInClassList(LitClass, lit);
            ShowEdge();
            if (lit) anchor.BringToFront();
        }

        void ShowEdge()
        {
            SetEdge(Button, new Color(color.r, color.g, color.b, lit ? LitEdge : open ? OpenEdge : 0f));
        }

        // A part in the place's color, filled with it or only edged.
        static VisualElement Part(string style, Color color, bool edged)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(style);
            if (edged) SetEdge(part, color);
            else part.style.backgroundColor = color;
            return part;
        }

        static void SetEdge(VisualElement element, Color edge)
        {
            element.style.borderLeftColor = edge;
            element.style.borderRightColor = edge;
            element.style.borderTopColor = edge;
            element.style.borderBottomColor = edge;
        }

        /// <summary>Shows a press on the place itself as one on its title.</summary>
        public void Press(bool pressed)
        {
            Button.EnableInClassList(DisabledPress.PressedClass, pressed);
        }

        /// <summary>Stands the title on a point of the panel, kept inside a panel of the given size, its stem included.</summary>
        public void StandAt(Vector2 point, Vector2 panel)
        {
            float half = Button.layout.width * 0.5f + EdgeMargin;
            float tall = EdgeMargin - Button.layout.yMin;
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
