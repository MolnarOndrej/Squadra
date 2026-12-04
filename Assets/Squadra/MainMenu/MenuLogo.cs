using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The main menu's logo: SQUADRA in Sora Bold with both A's drawn as Darts. The first Dart is in the text
    /// color; the last is in the accent color with its engine glow and a dotted trail. Its letters are laid out
    /// in MainMenu.uss, where the gaps beside the Darts are set by eye, as type is kerned.
    /// <para>
    /// The last Dart flies. When the logo appears it flies in from below the screen along a curve and settles
    /// into its place; every 15 to 30 seconds it lifts off and flies away, shrinking into the distance, so the
    /// logo reads SQUADR for a few seconds, then it flies in again. The flight runs on the panel's clock, which
    /// is real time, for as long as the logo is on a panel, whatever screen is in front of it.
    /// </para>
    /// </summary>
    [UxmlElement]
    public sealed partial class MenuLogo : VisualElement
    {
        enum Flight
        {
            Away,
            Arriving,
            Resting,
            Leaving,
        }

        const float FirstArrivalDelay = 0.5f;
        const float ArrivalSeconds = 1.8f;
        const float LeavingSeconds = 1.6f;
        const float AwaySeconds = 3f;
        const float ShortestRest = 15f;
        const float LongestRest = 30f;

        // The engine idles at rest and burns full while flying.
        const float RestingEngine = 0.45f;

        // Panel pixels from the Dart's place: where the arrival's curve bends, and where leaving takes it.
        static readonly Vector2 ArrivalBend = new Vector2(0f, 380f);
        static readonly Vector2 LeavingBend = new Vector2(0f, -260f);
        static readonly Vector2 LeavingEnd = new Vector2(240f, -420f);
        const float ArrivalSideways = 300f;
        const float FarthestScale = 0.08f;

        // A frame that comes late, such as the first after loading, moves the Dart no further than this.
        const float LongestStep = 0.1f;

        readonly LogoDart flier;
        readonly VisualElement flierSlot;
        readonly IVisualElementScheduledItem ticking;
        Flight flight = Flight.Away;
        float elapsed;
        float duration = FirstArrivalDelay;
        Vector2 arrivalStart;

        public MenuLogo()
        {
            AddToClassList("logo");
            pickingMode = PickingMode.Ignore;

            Add(Letters("SQU"));
            Add(Slot(new LogoDart(false), "logo__slot--first", "logo__dart--first"));
            Add(Letters("DR"));
            flier = new LogoDart(true);
            flierSlot = Slot(flier, "logo__slot--last", "logo__dart--last");
            Add(flierSlot);
            flier.style.opacity = 0f;

            ticking = schedule.Execute(Tick).Every(0);
            ticking.Pause();
            RegisterCallback<AttachToPanelEvent>(_ => ticking.Resume());
            RegisterCallback<DetachFromPanelEvent>(_ => ticking.Pause());
        }

        static Label Letters(string text)
        {
            var letters = new Label(text) { pickingMode = PickingMode.Ignore };
            letters.AddToClassList("logo__letters");
            return letters;
        }

        // A slot holds a Dart's place among the letters, a capital letter's height; the Dart stands on its foot
        // and may leave it.
        static VisualElement Slot(LogoDart dart, string slotClass, string dartClass)
        {
            var slot = new VisualElement { pickingMode = PickingMode.Ignore };
            slot.AddToClassList("logo__slot");
            slot.AddToClassList(slotClass);
            dart.AddToClassList("logo__dart");
            dart.AddToClassList(dartClass);
            slot.Add(dart);
            return slot;
        }

        void Tick(TimerState time)
        {
            elapsed += Mathf.Min(time.deltaTime * 0.001f, LongestStep);
            if (elapsed >= duration) Advance();

            float t = Mathf.Clamp01(elapsed / duration);
            if (flight == Flight.Arriving) Arrive(t);
            else if (flight == Flight.Leaving) Leave(t);
        }

        // Fast from below the screen, slowing to settle into its place.
        void Arrive(float t)
        {
            float along = 1f - (1f - t) * (1f - t) * (1f - t);
            Place(arrivalStart, ArrivalBend, Vector2.zero, along, 1f, 1f);
            flier.Engine = Mathf.Lerp(1f, RestingEngine, Mathf.InverseLerp(0.75f, 1f, t));
        }

        // Slow off the mark, then away, shrinking into the distance and fading at the end.
        void Leave(float t)
        {
            float along = t * t;
            float fading = 1f - Mathf.InverseLerp(0.7f, 1f, t);
            Place(Vector2.zero, LeavingBend, LeavingEnd, along, Mathf.Lerp(1f, FarthestScale, along), fading);
            flier.Engine = Mathf.Lerp(RestingEngine, 1f, Mathf.InverseLerp(0f, 0.2f, t));
        }

        void Advance()
        {
            elapsed = 0f;
            switch (flight)
            {
                case Flight.Away:
                    flight = Flight.Arriving;
                    duration = ArrivalSeconds;
                    arrivalStart = BelowTheScreen();
                    break;
                case Flight.Arriving:
                    flight = Flight.Resting;
                    duration = Random.Range(ShortestRest, LongestRest);
                    Place(Vector2.zero, Vector2.zero, Vector2.zero, 0f, 1f, 1f);
                    flier.Engine = RestingEngine;
                    break;
                case Flight.Resting:
                    flight = Flight.Leaving;
                    duration = LeavingSeconds;
                    break;
                case Flight.Leaving:
                    flight = Flight.Away;
                    duration = AwaySeconds;
                    flier.style.opacity = 0f;
                    break;
            }
        }

        // Where the arrival starts: below the bottom of the panel, a little to the right of the Dart's place.
        Vector2 BelowTheScreen()
        {
            float below = 800f;
            if (panel != null)
                below = panel.visualTree.layout.height - flierSlot.worldBound.yMin + flierSlot.layout.height * 2f;
            return new Vector2(ArrivalSideways, Mathf.Max(below, flierSlot.layout.height * 2f));
        }

        // Puts the Dart at a point of the curve from start over bend to end, nose along the curve.
        void Place(Vector2 start, Vector2 bend, Vector2 end, float along, float scale, float opacity)
        {
            float rest = 1f - along;
            Vector2 at = rest * rest * start + 2f * rest * along * bend + along * along * end;
            Vector2 heading = rest * (bend - start) + along * (end - bend);
            float angle = heading.sqrMagnitude > 0.0001f ? Mathf.Atan2(heading.x, -heading.y) * Mathf.Rad2Deg : 0f;

            flier.style.translate = new Translate(at.x, at.y);
            flier.style.rotate = new Rotate(Angle.Degrees(angle));
            flier.style.scale = new Scale(new Vector2(scale, scale));
            flier.style.opacity = opacity;
        }
    }
}
