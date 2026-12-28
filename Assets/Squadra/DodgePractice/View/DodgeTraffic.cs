using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The base at work beside Dodge Practice: flights of two to four Darts in a V behind their lead, setting out from the
    /// base in the distance, coming home to it or passing in front of it. Each is the game's own Dart model, painted the
    /// blue the player's Dart flies in. A flight setting out grows out of the base on long, bright plumes and passes out
    /// over the top or the side edge of the view; a patrol coming home comes in over one of those edges, flies off to the
    /// base on a steady plume, cuts its engine and fires its retro jets to brake as it gets there, shrinking away to
    /// nothing; a patrol passing across comes in over one, swoops down in front of the base and leaves over the other.
    /// Each flight picks its own ends, bends its way a little, banking into the turn, and flies a little faster or slower
    /// than the last, so no two fly the same line. More fly as the Dodge level rises, from a couple a minute at the first
    /// level to the most from the eighth. No enemy comes near the base.
    ///
    /// The traffic keeps to the top right of the view, where the base is: above the right drone and clear of the pause
    /// button, so none of it crosses a lane and none of it flies by the drone ahead. Only at the base may a flight pass
    /// behind the right lane's hint, whose plate keeps it readable. The Darts are drawn larger than their true size, as games draw distant craft, so they read as Darts. Nothing about them
    /// is red, orange or gold, so none can pass for a threat or an Orb.
    ///
    /// It runs on the drill's time: the Darts' flight and their engines' easing, flicker and exhaust stand still under
    /// the pause menu and slow with a last call. The Darts are made when the run starts and flown flight after flight;
    /// nothing it does allocates. It flies for the drill's view only and counts with its level; the base's own patrols
    /// (<see cref="BaseSquadrons"/>) follow a timetable of their own.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeTraffic : MonoBehaviour
    {
        // As many Darts as three full flights: more never fly at once at the busiest, and a flight with too few free
        // waits for its next turn.
        const int MostDarts = 12;

        // The close-up model lies as the battlefield lays it, nose along +X and top toward -Z: this turns its nose
        // along +Z and its top along +Y.
        static readonly Quaternion ModelTurn = Quaternion.LookRotation(Vector3.down, Vector3.left);

        [Tooltip("The Darts' close-up model, with DartCloseUp on its root: the Dart the player flies.")]
        [SerializeField] GameObject dartModel;

        [Tooltip("Their position lights, the same as those of the base's squadrons: against dark space hardly more is seen of a "
            + "Dart far off. The material has to allow GPU instancing.")]
        [SerializeField] Material lights;

        [Header("How many")]
        [Tooltip("Flights a minute: at the first Dodge level, and from the fullest level on.")]
        [SerializeField] Vector2 flightsPerMinute = new Vector2(2f, 6f);
        [Tooltip("The Dodge level from which as many fly as ever do.")]
        [SerializeField] int fullFromLevel = 8;
        [Tooltip("The chance that a flight passes across, in over one edge and out over the other, rather than setting "
            + "out or coming home.")]
        [SerializeField, Range(0f, 1f)] float passingChance = 0.3f;
        [Tooltip("The chance that a flight not passing across is setting out rather than coming home.")]
        [SerializeField, Range(0f, 1f)] float outboundChance = 0.5f;

        [Header("Where")]
        [Tooltip("The base: what the flights set out from and come home to.")]
        [SerializeField] Transform home;
        [Tooltip("The middle of the spot they do, from the base's middle, and how far to each side of it they may.")]
        [SerializeField] Vector3 homeMiddle = new Vector3(0f, 1.5f, 0f);
        [SerializeField] Vector3 homeReach = new Vector3(6f, 1f, 6f);
        [Tooltip("How far ahead of the camera a flight passes the edge of the view, at the least, and how far off one "
            + "passing across is at its farthest: beyond the rocks, short of the base. Each flight's near end lies up "
            + "to 40% further off, and its far end up to 30% nearer.")]
        [SerializeField] Vector2 depth = new Vector2(16f, 50f);
        [Tooltip("The patch of the view on the right it keeps to, in shares of the view across and up: in front of the "
            + "base, above the right drone.")]
        [SerializeField] Rect rightPatch = new Rect(0.79f, 0.76f, 0.14f, 0.14f);
        [Tooltip("A patch of the view on the left it may keep to as well, clear of the display's card; an empty one is "
            + "left out. None by default: there the Darts pass the hints and the drone ahead, against dark space.")]
        [SerializeField] Rect leftPatch = new Rect(0f, 0f, 0f, 0f);
        [Tooltip("How far past the edge, as a share of the view, a flight starts or ends, so it comes in unseen.")]
        [SerializeField] float overEdge = 0.15f;
        [Tooltip("The chance that a flight setting out or coming home uses the side edge beside its patch rather than "
            + "the top edge.")]
        [SerializeField, Range(0f, 1f)] float sideChance = 0.4f;
        [Tooltip("How far a flight's way may bend: 0 flies straight, 1 lets the middle of its way stray anywhere in its "
            + "patch.")]
        [SerializeField, Range(0f, 1f)] float bend = 1f;
        [Tooltip("How far the Darts bank into a turn: degrees of bank for each degree a second they turn, up to the "
            + "most the Dart look allows.")]
        [SerializeField] float bankPerTurn = 1.5f;

        [Header("Darts")]
        [Tooltip("How large the Darts are: 1 is the true size of the player's Dart. Drawn larger, as games draw "
            + "distant craft, so they read as Darts.")]
        [SerializeField] float dartSize = 1.6f;
        [Tooltip("How fast the Darts fly, in units a second.")]
        [SerializeField] float shipSpeed = 9f;
        [Tooltip("How much faster or slower than that a flight may fly, as a share of it.")]
        [SerializeField, Range(0f, 0.5f)] float speedSpread = 0.2f;
        [Tooltip("How far apart the Darts of a flight fly.")]
        [SerializeField] float spacing = 1.4f;
        [Tooltip("The share of a flight's way, at its far end, over which a Dart shrinks away to nothing, or grows out of it.")]
        [SerializeField, Range(0.05f, 0.6f)] float fadeShare = 0.3f;
        [Tooltip("The share of a patrol's way home after which it cuts its engine and brakes on its retro jets.")]
        [SerializeField, Range(0f, 1f)] float brakeFrom = 0.55f;
        [Tooltip("How long, in seconds, a Dart flies on out of sight past its flight's end, so its exhaust trails off "
            + "rather than going out at once.")]
        [SerializeField] float lingerSeconds = 0.8f;

        // Which way a flight goes: out of the base and past the camera, home to it, or across in front of it.
        enum Course
        {
            Outbound,
            Homebound,
            Passing,
        }

        // One Dart of the pool and the flight it is on: a curve from Start to End, bent toward Bend, that the lead
        // flies over Seconds. The others fly it Lag behind, as a share of the way, and Offset to its side.
        sealed class Flier
        {
            public DartCloseUp Model;
            public Vector3 Start;
            public Vector3 Bend;
            public Vector3 End;
            public float Lag;
            public float Offset;
            public float Seconds;
            public float Age;
            public Course Course;
            public bool Flying;
            public EngineState Engine;
        }

        Camera view;
        Flier[] fliers;
        SquadronLights shine;
        float due = -1f;

        /// <summary>Makes the Darts, placed in <paramref name="stage"/>'s view.</summary>
        public void Build(DodgeStage stage)
        {
            view = stage != null ? stage.View : null;
            DartCloseUp model = dartModel != null ? dartModel.GetComponent<DartCloseUp>() : null;
            if (model == null || view == null || home == null || lights == null)
            {
                Debug.LogError("Squadra: Dodge Practice's traffic is missing its Dart model, its view, the base or its lights. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            fliers = new Flier[MostDarts];
            var renderers = new List<Renderer>();
            for (int i = 0; i < MostDarts; i++)
            {
                DartCloseUp dart = Instantiate(model, transform);
                dart.name = "Traffic Dart " + i;
                dart.Paint = Palette.Blue;
                dart.Engine = EngineState.Cruising;
                // The engines' easing, flicker and exhaust keep the drill's time, pausing and slowing with it.
                dart.TakeClock();

                // Far off and lit from far off, they need no shadows of their own.
                dart.GetComponentsInChildren(true, renderers);
                foreach (Renderer part in renderers)
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    part.receiveShadows = false;
                }

                dart.gameObject.SetActive(false);
                fliers[i] = new Flier { Model = dart };
            }

            shine = new SquadronLights(lights, MostDarts, new Bounds(view.transform.position, Vector3.one * 400f));
        }

        void OnDestroy() => shine?.Destroy();

        /// <summary>
        /// Moves the traffic on by <paramref name="deltaTime"/> seconds of the drill, as much of it as the Dodge
        /// <paramref name="level"/> brings.
        /// </summary>
        public void Advance(float deltaTime, int level)
        {
            if (fliers == null) return;

            float share = fullFromLevel > 1 ? Mathf.Clamp01((level - 1) / (float)(fullFromLevel - 1)) : 1f;
            float perSecond = Mathf.Lerp(flightsPerMinute.x, flightsPerMinute.y, share) / 60f;
            if (Due(perSecond, deltaTime)) Flight();
            for (int i = 0; i < fliers.Length; i++)
                Fly(fliers[i], deltaTime);
            shine.Draw();
        }

        // True when the next flight is due; spaced at random about 1 / rate apart, the first after a share of that.
        bool Due(float rate, float deltaTime)
        {
            if (rate <= 0f)
            {
                due = -1f;
                return false;
            }

            if (due < 0f) due = Random.Range(0.1f, 0.6f) / rate;
            due -= deltaTime;
            if (due > 0f) return false;

            due = Random.Range(0.5f, 1.5f) / rate;
            return true;
        }

        // A flight of its own: between an edge, near, and the base, setting out or coming home, or across a patch in front
        // of it from one edge to the other; its ends, bend and speed picked at random.
        void Flight()
        {
            int count = Random.Range(2, 5);
            if (FreeDarts() < count) return;

            bool left = Usable(leftPatch), right = Usable(rightPatch);
            if (!left && !right) return;
            Rect patch = left && (!right || Random.value < 0.5f) ? leftPatch : rightPatch;

            float near = depth.x * Random.Range(1f, 1.4f);
            float far = Mathf.Max(near, depth.y * Random.Range(0.7f, 1f));
            Vector3 top = view.ViewportToWorldPoint(new Vector3(PatchX(patch, Random.value), 1f + overEdge, near));
            Vector3 side = view.ViewportToWorldPoint(new Vector3(SideX(patch), PatchY(patch, Random.value), near));
            Vector3 start, bent, end;
            Course course;
            if (Random.value < passingChance)
            {
                // Across: in over one edge, down in front of the base, toward its inner lower part, and out over the
                // other.
                course = Course.Passing;
                bent = view.ViewportToWorldPoint(new Vector3(
                    PatchX(patch, patch.center.x >= 0.5f ? Random.Range(0f, 0.5f) : Random.Range(0.5f, 1f)),
                    PatchY(patch, Random.Range(0f, 0.5f)), Mathf.Lerp(near, far, Random.Range(0.1f, 0.5f))));
                bool fromTop = Random.value < 0.5f;
                start = fromTop ? top : side;
                end = fromTop ? side : top;
            }
            else
            {
                course = Random.value < outboundChance ? Course.Outbound : Course.Homebound;
                Vector3 edge = Random.value < sideChance ? side : top;
                Vector3 distant = home.position + homeMiddle + Vector3.Scale(homeReach, new Vector3(
                    Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
                float away = Vector3.Dot(distant - view.transform.position, view.transform.forward);
                Vector3 stray = view.ViewportToWorldPoint(new Vector3(
                    PatchX(patch, Random.value), PatchY(patch, Random.value), (near + away) * 0.5f));
                start = course == Course.Outbound ? distant : edge;
                end = course == Course.Outbound ? edge : distant;
                bent = Vector3.Lerp((start + end) * 0.5f, stray, bend);
            }

            // About the curve's length: halfway between its chord and the two legs through the bend.
            float length = ((end - start).magnitude + (bent - start).magnitude + (end - bent).magnitude) * 0.5f;
            float speed = Mathf.Max(0.1f, shipSpeed * Random.Range(1f - speedSpread, 1f + speedSpread));
            float seconds = Mathf.Max(0.1f, length / speed);
            float lag = spacing / Mathf.Max(0.1f, length);

            int placed = 0;
            for (int i = 0; i < fliers.Length && placed < count; i++)
            {
                Flier flier = fliers[i];
                if (flier.Flying) continue;

                // In a V behind the lead.
                int rank = (placed + 1) / 2;
                float wing = placed == 0 ? 0f : (placed % 2 == 0 ? 1f : -1f);
                flier.Start = start;
                flier.Bend = bent;
                flier.End = end;
                flier.Lag = rank * lag;
                flier.Offset = wing * rank * spacing * 0.7f;
                flier.Seconds = seconds;
                flier.Age = 0f;
                flier.Course = course;
                flier.Flying = true;
                flier.Engine = course == Course.Outbound ? EngineState.Pushing : EngineState.Cruising;

                DartCloseUp dart = flier.Model;
                dart.gameObject.SetActive(true);
                float t = -flier.Lag;
                Vector3 heading = Heading(flier, t);
                dart.Place(Point(flier, t) + Side(heading) * flier.Offset, Lies(heading) * ModelTurn);
                dart.transform.localScale = Vector3.one * Size(flier, t);
                dart.Engine = flier.Engine;
                dart.Bank = 0f;
                placed++;
            }
        }

        // Across a patch, and up it, by a share of it.
        static float PatchX(Rect patch, float share) => patch.x + patch.width * share;
        static float PatchY(Rect patch, float share) => patch.y + patch.height * share;

        // Just past the side edge beside a patch: the right for one on the right of the view, the left for one on the
        // left.
        float SideX(Rect patch) => patch.center.x >= 0.5f ? 1f + overEdge : -overEdge;

        static bool Usable(Rect patch) => patch.width > 0f && patch.height > 0f;

        int FreeDarts()
        {
            int free = 0;
            for (int i = 0; i < fliers.Length; i++)
                if (!fliers[i].Flying) free++;
            return free;
        }

        // On along its way, past its end while it lingers out of sight, banking into its turn; a patrol coming home
        // brakes as it gets to the base.
        void Fly(Flier flier, float deltaTime)
        {
            if (!flier.Flying) return;

            flier.Age += deltaTime;
            if (flier.Age >= flier.Seconds + lingerSeconds)
            {
                flier.Flying = false;
                flier.Model.gameObject.SetActive(false);
                return;
            }

            float t = flier.Age / flier.Seconds - flier.Lag;
            Vector3 heading = Heading(flier, t);
            Vector3 side = Side(heading);
            Transform dart = flier.Model.transform;
            Vector3 point = Point(flier, t) + side * flier.Offset;
            Quaternion lies = Lies(heading);
            float size = Size(flier, t);
            dart.SetPositionAndRotation(point, lies * ModelTurn);
            dart.localScale = Vector3.one * size;
            shine.Add(point, lies, size);
            flier.Model.Bank = Bank(flier, t, heading, side);
            if (flier.Course == Course.Homebound)
            {
                EngineState engine = t >= brakeFrom ? EngineState.Braking : EngineState.Cruising;
                if (engine != flier.Engine)
                {
                    flier.Engine = engine;
                    flier.Model.Engine = engine;
                }
            }

            flier.Model.Advance(deltaTime);
        }

        // Where the curve is t of the way along: before its start and past its end it runs on straight.
        static Vector3 Point(Flier flier, float t)
        {
            if (t < 0f) return flier.Start + 2f * t * (flier.Bend - flier.Start);
            if (t > 1f) return flier.End + 2f * (t - 1f) * (flier.End - flier.Bend);
            float u = 1f - t;
            return u * u * flier.Start + 2f * u * t * flier.Bend + t * t * flier.End;
        }

        // How fast and which way the curve runs t of the way along, in units a share of the way.
        static Vector3 Heading(Flier flier, float t)
        {
            t = Mathf.Clamp01(t);
            return 2f * (1f - t) * (flier.Bend - flier.Start) + 2f * t * (flier.End - flier.Bend);
        }

        // The Dart's right, level with the view, for a heading.
        Vector3 Side(Vector3 heading)
        {
            Vector3 side = Vector3.Cross(view.transform.up, heading);
            float size = side.magnitude;
            return size > 1e-4f ? side / size : view.transform.right;
        }

        // Nose along the heading, top up the view, or toward the camera when it flies straight up or down it.
        Quaternion Lies(Vector3 heading)
        {
            if (heading.sqrMagnitude < 1e-8f) heading = view.transform.forward;
            Vector3 up = Vector3.Cross(heading, view.transform.up).sqrMagnitude > 1e-6f * heading.sqrMagnitude
                ? view.transform.up
                : -view.transform.forward;
            return Quaternion.LookRotation(heading, up);
        }

        // Into the turn, by how fast it turns there: none on the straight before its start and past its end.
        float Bank(Flier flier, float t, Vector3 heading, Vector3 side)
        {
            if (t <= 0f || t >= 1f) return 0f;

            float pace = heading.magnitude;
            if (pace < 1e-4f) return 0f;
            Vector3 swing = 2f * (flier.Start - 2f * flier.Bend + flier.End);
            float degreesPerSecond = Vector3.Dot(swing, side) / pace / flier.Seconds * Mathf.Rad2Deg;
            return degreesPerSecond * bankPerTurn;
        }

        // Full size but for the far end of its way, where it shrinks away to nothing, or grows out of it; a patrol
        // passing across keeps its size, both its ends out of view.
        float Size(Flier flier, float t)
        {
            if (flier.Course == Course.Passing) return dartSize;

            float fromFar = flier.Course == Course.Outbound ? t : 1f - t;
            float grown = Mathf.Clamp01(fromFar / Mathf.Max(0.01f, fadeShare));
            return dartSize * grown * grown * (3f - 2f * grown);
        }
    }
}
