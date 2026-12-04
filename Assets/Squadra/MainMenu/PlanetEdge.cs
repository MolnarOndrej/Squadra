using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The dark edge of a planet curving across the bottom right of the main menu, with a thin lit rim and a
    /// soft glow, and a formation of three Darts flying along it. The planet is one grey image
    /// (<c>Visuals/Textures/MenuPlanetEdge.png</c>) tinted with the accent color in MainMenu.uss, so a change of
    /// colors recolors it. The formation rises from below the screen, follows the rim at a little height and
    /// leaves past the right edge, then comes round again after a while. Like the logo's flight it runs on the
    /// panel's clock, which is real time, while the menu is on a panel.
    /// </summary>
    [UxmlElement]
    public sealed partial class PlanetEdge : VisualElement
    {
        // The image is drawn for the box MainMenu.uss gives this element, 960 x 480 panel pixels: the planet's
        // center and radius in that box, in pixels. A new image keeps them (Art/MenuBackdrop/planet_edge.py
        // fits it to them).
        const float Width = 960f;
        const float Height = 480f;
        static readonly Vector2 PlanetCenter = new Vector2(1013f, 1816f);
        const float PlanetRadius = 1467f;

        // The formation flies this far above the rim, at this speed, and waits a while between flights.
        const float Altitude = 70f;
        const float Speed = 42f;
        const float FirstFlightDelay = 4f;
        const float ShortestWait = 12f;
        const float LongestWait = 25f;

        // Where the formation is out of sight: this far past the bottom and the right edge of the box.
        const float OutOfSight = 40f;

        // A frame that comes late, such as the first after loading, moves the formation no further than this.
        const float LongestStep = 0.1f;

        // The wingmen's places behind the leader, in a formation pointing up.
        static readonly Vector2 Wingman = new Vector2(19f, 32f);

        readonly VisualElement formation;
        readonly IVisualElementScheduledItem ticking;
        readonly float firstAngle;
        readonly float lastAngle;
        bool flying;
        float elapsed;
        float duration = FirstFlightDelay;

        public PlanetEdge()
        {
            AddToClassList("planet-edge");
            pickingMode = PickingMode.Ignore;

            formation = new VisualElement { pickingMode = PickingMode.Ignore };
            formation.AddToClassList("planet-edge__formation");
            formation.Add(Dart(Vector2.zero));
            formation.Add(Dart(new Vector2(-Wingman.x, Wingman.y)));
            formation.Add(Dart(Wingman));
            formation.style.visibility = Visibility.Hidden;
            Add(formation);

            // The path's angles about the planet's center, from straight up, clockwise: it starts below the
            // box and ends past its right edge.
            float path = PlanetRadius + Altitude;
            firstAngle = -Mathf.Acos((PlanetCenter.y - (Height + OutOfSight)) / path);
            lastAngle = Mathf.Asin((Width + OutOfSight - PlanetCenter.x) / path);

            ticking = schedule.Execute(Tick).Every(0);
            ticking.Pause();
            RegisterCallback<AttachToPanelEvent>(_ => ticking.Resume());
            RegisterCallback<DetachFromPanelEvent>(_ => ticking.Pause());
        }

        // A Dart of the formation, centered on its place.
        static LogoDart Dart(Vector2 place)
        {
            var dart = new LogoDart(true);
            dart.AddToClassList("planet-edge__dart");
            dart.style.translate = new Translate(place.x, place.y);
            dart.Engine = 1f;
            return dart;
        }

        void Tick(TimerState time)
        {
            elapsed += Mathf.Min(time.deltaTime * 0.001f, LongestStep);
            if (elapsed >= duration)
            {
                elapsed = 0f;
                flying = !flying;
                duration = flying
                    ? (lastAngle - firstAngle) * (PlanetRadius + Altitude) / Speed
                    : Random.Range(ShortestWait, LongestWait);
                formation.style.visibility = flying ? Visibility.Visible : Visibility.Hidden;
            }

            if (flying) Fly(Mathf.Lerp(firstAngle, lastAngle, elapsed / duration));
        }

        // Puts the leader on the path at the given angle, the formation heading along it.
        void Fly(float angle)
        {
            float path = PlanetRadius + Altitude;
            Vector2 at = PlanetCenter + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * path;
            formation.style.translate = new Translate(at.x, at.y);
            formation.style.rotate = new Rotate(Angle.Degrees(angle * Mathf.Rad2Deg + 90f));
        }
    }
}
