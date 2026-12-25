using Squadra.HomeBase;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The squadron's salute to a player who comes home from the first win of a mission: it passes once in a close arrow,
    /// low over the outer ring from behind the camera toward the citadel, engines dark, banks away between the tower and the
    /// star, and burns as one as it leaves. It is seen from near, so these are the close-up model; they are there only while
    /// they fly. On real time, whatever the game speed.
    /// </summary>
    public sealed class BaseSalute : MonoBehaviour
    {
        // A scene that has just loaded can have a long first frame, which must not eat the beginning.
        const float LongestStep = 0.1f;
        const float ShortestBurn = 0.1f;
        // The shadow of a part smaller than this is not seen, and each costs as much to draw as the hull's.
        const float LeastShadow = 0.2f;
        // A push that has changed by less than this share of a full one looks the same, and a model draws itself anew for
        // every push it is shown.
        const float LeastChange = 0.01f;

        [Tooltip("The Dart's close-up model: front along +X, top along -Z.")]
        [SerializeField] GameObject dartModel;
        [Tooltip("What their hulls are made of at the base.")]
        [SerializeField] Material hull;
        [SerializeField] Material lights;

        [Tooltip("Seconds from the player's coming back to their setting off, just outside the picture.")]
        [Min(0f)]
        [SerializeField] float waits = 1f;
        [SerializeField]
        PatrolRoute route = new PatrolRoute(new Vector3(1.85f, 6.03f, -22.2f), new Vector3(-5f, 5.2f, -1f), new Vector3(-46f, 3.8f, 30f), 18f);
        [Tooltip("The leader and two arms alike, so an even number flies with one more.")]
        [Range(1, 9)]
        [SerializeField] int darts = 5;
        [Tooltip("Units a second, before the burn. One unit is one Dart's length.")]
        [Min(0.1f)]
        [SerializeField] float speed = 3.1f;
        [Tooltip("From each Dart of an arm to the next one out: beside it, above it, and behind it.")]
        [SerializeField] Vector3 step = new Vector3(0.68f, 0.04f, 0.95f);
        [Tooltip("Degrees they lean into the bend.")]
        [Range(0f, 80f)]
        [SerializeField] float bank = 52f;
        [Tooltip("Seconds over which they lean into the bend, and those of each of the two bursts that do it.")]
        [SerializeField] Vector2 lean = new Vector2(2.4f, 0.6f);
        [Tooltip("Those one further out lean this many seconds later.")]
        [Min(0f)]
        [SerializeField] float cascade = 0.05f;
        [Tooltip("The burn: when it begins, in seconds after they set off, how long it lasts, and the units a second it adds.")]
        [SerializeField] Vector3 burn = new Vector3(6.7f, 2.4f, 5f);

        DartCloseUp[] flown;
        SalutePass pass;
        SquadronLights shine;
        Quaternion turn;
        double clock;
        bool begun;

        /// <summary>
        /// Lets the squadron pass, once. It makes itself ready on its own (<see cref="Start"/>), so whatever is wrong with
        /// how it is set up can't keep the base from opening.
        /// </summary>
        public void Begin()
        {
            if (begun) return;

            begun = true;
            enabled = true;
        }

        void Awake() => enabled = false;

        // Off again until everything is there: Unity reports what goes wrong here, and must not go on to fly it.
        void Start()
        {
            enabled = false;
            if (dartModel == null || hull == null || lights == null)
            {
                Debug.LogError("Squadra: the salute lacks its Darts. Run Squadra > Build Base of Operations Scene.", this);
                return;
            }

            // From the battlefield's plane, front along +X and top toward the camera, to front ahead and top up.
            turn = Quaternion.LookRotation(Vector3.down, Vector3.left);
            // The arrow has a leader and two arms alike, so an even number gets one more.
            int count = darts | 1;
            pass = new SalutePass(route.Lay(lean.x * speed, lean.y * speed), new SalutePlan
            {
                Darts = count,
                Behind = step.z,
                Beside = step.x,
                Above = step.y,
                Speed = speed,
                Bank = bank,
                Cascade = cascade,
                BurnsAt = burn.x,
                BurnSeconds = Mathf.Max(burn.y, ShortestBurn),
                BurnSpeed = Mathf.Max(burn.z, 0f),
            });
            flown = new DartCloseUp[count];
            for (int i = 0; i < flown.Length; i++)
            {
                flown[i] = CloseDart.Make(dartModel, hull, Vector3.zero, Quaternion.identity, "Dart");
                flown[i].EngineCastsLight = true;
                DropSmallShadows(flown[i]);
                flown[i].transform.SetParent(transform, false);
                flown[i].gameObject.SetActive(false);
            }

            shine = new SquadronLights(lights, count, new Bounds(Vector3.zero, Vector3.one * 160f));
            clock = -waits;
            enabled = true;
        }

        static void DropSmallShadows(DartCloseUp dart)
        {
            foreach (MeshRenderer part in dart.GetComponentsInChildren<MeshRenderer>())
                if (part.localBounds.size.magnitude < LeastShadow) part.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Update()
        {
            float passed = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            clock += passed;
            if (clock >= pass.Seconds)
            {
                Leave();
                return;
            }

            for (int i = 0; i < flown.Length; i++) Show(flown[i], pass.At(i, clock), passed);
            shine.Draw();
        }

        void Show(DartCloseUp model, in SquadronDart dart, float passed)
        {
            if (model.gameObject.activeSelf != dart.Shown) model.gameObject.SetActive(dart.Shown);
            if (!dart.Shown) return;

            Matrix4x4 place = SquadronBatch.PlaceOf(dart);
            model.transform.SetPositionAndRotation(place.GetPosition(), place.rotation * turn);
            if (model.transform.localScale.x != dart.Size) model.transform.localScale = Vector3.one * dart.Size;
            // The model opens its engine wide at a sixteenth of its thrust. This one swells and dies down with the push.
            float flame = Mathf.Sqrt(dart.Main);
            DartThrust shown = model.Thrust;
            if (Changed(flame, 4f * Mathf.Sqrt((float)shown.Main)) || Changed(dart.Lift, (float)shown.Lift) || Changed(dart.Roll, (float)shown.Roll))
                model.ShowThrust(new DartThrust(dart.Lift, dart.Roll, dart.Pitch, dart.Main / 16f), flame);
            model.Advance(passed);
            shine.Add(dart);
        }

        // Going out, it goes out all the way.
        static bool Changed(float push, float shown) => push == 0f ? shown != 0f : Mathf.Abs(push - shown) >= LeastChange;

        void Leave()
        {
            foreach (DartCloseUp model in flown) Destroy(model.gameObject);
            shine.Destroy();
            shine = null;
            enabled = false;
        }

        void OnDestroy() => shine?.Destroy();
    }
}
