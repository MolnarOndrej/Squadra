using System;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The title over a place: its emblem in its color, its name and the short line for its state, on a thin stem whose foot
    /// stands on the place. It is the control the player points at and the keyboard moves between. A place that can't be
    /// entered keeps a working title, so it can still be highlighted; only choosing it does nothing.
    ///
    /// At rest it lies lightly over the picture: a building site's is small, on a soft shade alone. Highlighted, it grows
    /// to its full size on a plate. It grows as a whole, by its scale, so its text never moves within it, and the button
    /// round it keeps its size, so the pointer never falls off a title that shrinks. Where another title is in its way it
    /// stands on a longer stem (<see cref="TitleSpread"/>).
    /// </summary>
    sealed class PlaceTitle
    {
        const string LitClass = "place-title--lit";
        const string SiteClass = "place-title--site";
        const string NewClass = "place-title--new";
        const string EmptyClass = "place-title__line--empty";
        const string WaitingClass = "place-title--waiting";
        const float EdgeMargin = 16f;

        // The stem at its shortest, as in HomeBase.uss.
        const float Stem = 15f;

        // The highlighted title may reach this far over the one beside it, which leaves as much of its own box empty at rest.
        const float Beside = 12f;

        // How strongly the edge shows the place's color: highlighted, and at rest on a place that can be entered.
        const float LitEdge = 0.75f;
        const float OpenEdge = 0.4f;

        readonly VisualElement anchor;
        readonly VisualElement plate;
        readonly VisualElement stem;
        readonly VisualElement stemLight;
        readonly Label line;
        readonly Color color;
        Vector2 placed = new Vector2(float.NaN, float.NaN);
        bool open;
        bool lit;
        bool waiting;
        float lift;

        /// <param name="order">The place's number in the list. Tab follows it, also after a highlighted title was brought to
        /// the front, which changes the order the titles are drawn in.</param>
        /// <param name="onResized">Called when the room it takes has changed.</param>
        public PlaceTitle(VisualElement layer, HomePlace place, int order, Action onChosen, Action onHighlighted, Action onResized)
        {
            color = place.Color;
            anchor = new VisualElement { pickingMode = PickingMode.Ignore };
            anchor.AddToClassList("place-anchor");
            Button = new Button { name = "title-" + place.Id, text = string.Empty, tabIndex = order + 1 };
            Button.AddToClassList("place-title");

            VisualElement body = Box("place-title__body");
            var shade = new SoftShade { Reach = place.TitleShadeReach };
            shade.AddToClassList("place-title__shade");
            shade.style.color = place.TitleShade;
            body.Add(shade);
            plate = Box("place-title__plate");
            plate.Add(Part("place-title__halo", color, true));
            body.Add(plate);

            VisualElement head = Box("place-title__row");
            if (place.Emblem != PlaceSignKind.None)
            {
                PlaceSign emblem = Sign(place.Emblem, "place-title__emblem");
                emblem.style.color = color;
                head.Add(emblem);
            }

            var name = new Label(place.Name) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("place-title__name");
            head.Add(name);
            body.Add(head);

            VisualElement foot = Box("place-title__row");
            foot.Add(Sign(PlaceSignKind.Works, "place-title__works"));
            line = new Label { pickingMode = PickingMode.Ignore };
            line.AddToClassList("place-title__line");
            foot.Add(line);
            body.Add(foot);
            Button.Add(body);

            stem = Part("place-stem", color, false);
            stemLight = Part("place-stem__light", color, false);
            anchor.Add(stem);
            anchor.Add(stemLight);
            anchor.Add(Part("place-foot", color, false));
            anchor.Add(Button);
            layer.Add(anchor);

            Button.clicked += onChosen;
            Button.RegisterCallback<FocusInEvent>(_ => onHighlighted());
            Button.RegisterCallback<GeometryChangedEvent>(changed =>
            {
                if (changed.oldRect.size != changed.newRect.size) onResized();
            });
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
            StretchStem();
            ShowEdge();
            if (lit) anchor.BringToFront();
        }

        void ShowEdge()
        {
            SetEdge(plate, new Color(color.r, color.g, color.b, lit ? LitEdge : open ? OpenEdge : 0f));
        }

        static VisualElement Box(string style)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.AddToClassList(style);
            return box;
        }

        static PlaceSign Sign(PlaceSignKind kind, string style)
        {
            var sign = new PlaceSign { Kind = kind };
            sign.AddToClassList(style);
            return sign;
        }

        // A part in the place's color, filled with it or only edged.
        static VisualElement Part(string style, Color color, bool edged)
        {
            VisualElement part = Box(style);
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

        /// <summary>The room the title needs on the point, on its shortest stem; false before it is laid out.</summary>
        public bool TryBox(Vector2 point, Vector2 panel, out TitleBox box)
        {
            Vector2 size = Button.layout.size;
            box = default;
            if (float.IsNaN(size.x) || float.IsNaN(size.y) || size.x <= 0f) return false;

            point = Inside(point, panel, size, 0f);
            float half = size.x * 0.5f - Beside;
            box = new TitleBox(point.x - half, point.y - Stem - size.y, point.x + half, point.y - Stem);
            return true;
        }

        /// <summary>Makes the stem this much longer than its shortest.</summary>
        public void Lift(float by)
        {
            if (Mathf.Approximately(by, lift)) return;

            lift = by;
            Button.style.bottom = Stem + lift;
            StretchStem();
        }

        void StretchStem()
        {
            stem.style.top = stemLight.style.top = -Stem - lift;
            stem.style.height = Stem + lift;
            stemLight.style.height = lit ? Stem + lift : 0f;
        }

        // Kept inside the panel, its stem included.
        static Vector2 Inside(Vector2 point, Vector2 panel, Vector2 size, float lift)
        {
            float half = size.x * 0.5f + EdgeMargin;
            float tall = EdgeMargin + size.y + Stem + lift;
            return new Vector2(Mathf.Clamp(point.x, half, Mathf.Max(half, panel.x - half)),
                Mathf.Clamp(point.y, tall, Mathf.Max(tall, panel.y - EdgeMargin)));
        }

        /// <summary>Stands the title on a point of the panel, kept inside a panel of the given size, its stem included.</summary>
        public void StandAt(Vector2 point, Vector2 panel)
        {
            Vector2 size = Button.layout.size;
            if (float.IsNaN(size.x) || float.IsNaN(size.y)) return;

            // In whole pixels of the panel the text would step along as the camera sways.
            point = Inside(point, panel, size, lift);
            if ((point - placed).sqrMagnitude < 0.0025f) return;

            placed = point;
            anchor.style.translate = new Translate(point.x, point.y);
        }
    }
}
