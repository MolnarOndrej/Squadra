using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The home base at work round Dodge Practice's range, beyond the rocks: flights of two to four Darts in a V
    /// behind their lead, heading out from the base or coming home. Each is the game's own Dart model, painted the
    /// home blue the player's Dart flies in. A flight heading out comes in over the top edge of the view from the base
    /// behind the camera and flies off into the distance on long, bright plumes, shrinking away to nothing at the far
    /// end; a patrol coming home grows out of the distance on a steady plume, cuts its engine and fires its retro jets
    /// to brake as it nears the base, and passes out over the top edge. More fly as the Dodge level rises, from a few a
    /// minute at the first level to the most from the eighth. No enemy comes near the base.
    ///
    /// Flying almost straight toward or away from the camera, close to its eye line, the Darts are seen nearly edge on,
    /// their unpainted rears or undersides toward it, so they show as dark Dart shapes with glowing engines. So the
    /// traffic keeps to the top right of the view, in front of the planet, where those shapes stand out against its
    /// disc: above the right drone, right of the hints and clear of the pause button, so none of it crosses a lane or a
    /// hint and none of it flies by the drone ahead. The Darts are drawn larger than their true size, as games draw
    /// distant craft, so they read as Darts. Nothing about them is red, orange or gold, so none can pass for a threat
    /// or an Orb.
    ///
    /// It runs on the drill's time: the Darts' flight and their engines' easing, flicker and exhaust stand still under
    /// the pause menu and slow with a last call. The Darts are made when the run starts and flown flight after flight;
    /// nothing it does allocates.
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

        [Header("How many")]
        [Tooltip("Flights a minute: at the first Dodge level, and from the fullest level on.")]
        [SerializeField] Vector2 flightsPerMinute = new Vector2(3f, 12f);
        [Tooltip("The Dodge level from which as many fly as ever do.")]
        [SerializeField] int fullFromLevel = 8;
        [Tooltip("The chance that a flight is heading out rather than coming home.")]
        [SerializeField, Range(0f, 1f)] float outboundChance = 0.5f;

        [Header("Where")]
        [Tooltip("How far ahead of the camera a flight passes the top edge, and how far off it is at its farthest: "
            + "beyond the rocks, short of the planet.")]
        [SerializeField] Vector2 depth = new Vector2(16f, 50f);
        [Tooltip("The patch of the view on the right it keeps to, in shares of the view across and up: in front of the "
            + "planet, where the Darts stand out against its disc, above the right drone and right of the hints.")]
        [SerializeField] Rect rightPatch = new Rect(0.79f, 0.76f, 0.14f, 0.14f);
        [Tooltip("A patch of the view on the left it may keep to as well, clear of the display's card; an empty one is "
            + "left out. None by default: there the Darts pass the hints and the drone ahead, against dark space.")]
        [SerializeField] Rect leftPatch = new Rect(0f, 0f, 0f, 0f);
        [Tooltip("How far above the top edge, as a share of the view, a flight starts or ends, so it comes in unseen.")]
        [SerializeField] float overEdge = 0.15f;

        [Header("Darts")]
        [Tooltip("How large the Darts are: 1 is the true size of the player's Dart. Drawn larger, as games draw "
            + "distant craft, so they read as Darts.")]
        [SerializeField] float dartSize = 1.6f;
        [Tooltip("How fast the Darts fly, in units a second.")]
        [SerializeField] float shipSpeed = 9f;
        [Tooltip("How far apart the Darts of a flight fly.")]
        [SerializeField] float spacing = 1.4f;
        [Tooltip("The share of a flight's way, at its far end, over which a Dart shrinks away to nothing, or grows out of it.")]
        [SerializeField, Range(0.05f, 0.6f)] float fadeShare = 0.3f;
        [Tooltip("The share of a patrol's way home after which it cuts its engine and brakes on its retro jets.")]
        [SerializeField, Range(0f, 1f)] float brakeFrom = 0.55f;
        [Tooltip("How long, in seconds, a Dart flies on out of sight past its flight's end, so its exhaust trails off "
            + "rather than going out at once.")]
        [SerializeField] float lingerSeconds = 0.8f;

        // One Dart of the pool and the flight it is on.
        sealed class Flier
        {
            public DartCloseUp Model;
            public Vector3 From;
            public Vector3 Way;
            public float Seconds;
            public float Age;
            public bool Outbound;
            public bool Flying;
            public EngineState Engine;
        }

        Camera view;
        Flier[] fliers;
        float due = -1f;

        /// <summary>Makes the Darts, placed in <paramref name="stage"/>'s view.</summary>
        public void Build(DodgeStage stage)
        {
            view = stage != null ? stage.View : null;
            DartCloseUp model = dartModel != null ? dartModel.GetComponent<DartCloseUp>() : null;
            if (model == null || view == null)
            {
                Debug.LogError("Squadra: Dodge Practice's traffic is missing its Dart model or view. "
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
        }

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

        // A flight between the top edge, near, and a point far off in one patch: heading out or coming home.
        void Flight()
        {
            int count = Random.Range(2, 5);
            if (FreeDarts() < count) return;

            bool left = Usable(leftPatch), right = Usable(rightPatch);
            if (!left && !right) return;
            Rect patch = left && (!right || Random.value < 0.5f) ? leftPatch : rightPatch;
            float across = Random.value;
            Vector3 near = view.ViewportToWorldPoint(new Vector3(patch.x + patch.width * across, 1f + overEdge, depth.x));
            Vector3 far = view.ViewportToWorldPoint(new Vector3(
                patch.x + patch.width * Mathf.Clamp01(across + Random.Range(-0.3f, 0.3f)),
                patch.y + patch.height * Random.Range(0f, 0.6f), depth.y));
            bool outbound = Random.value < outboundChance;
            Vector3 from = outbound ? near : far;
            Vector3 to = outbound ? far : near;

            Vector3 way = to - from;
            float length = way.magnitude;
            Vector3 heading = length > 1e-4f ? way / length : Vector3.forward;
            Vector3 side = view.transform.right;
            Quaternion turn = Quaternion.LookRotation(heading, view.transform.up) * ModelTurn;
            float seconds = Mathf.Max(0.1f, length / Mathf.Max(0.1f, shipSpeed));

            int placed = 0;
            for (int i = 0; i < fliers.Length && placed < count; i++)
            {
                Flier flier = fliers[i];
                if (flier.Flying) continue;

                // In a V behind the lead.
                int rank = (placed + 1) / 2;
                float wing = placed == 0 ? 0f : (placed % 2 == 0 ? 1f : -1f);
                flier.From = from - heading * (rank * spacing) + side * (wing * rank * spacing * 0.7f);
                flier.Way = way;
                flier.Seconds = seconds;
                flier.Age = 0f;
                flier.Outbound = outbound;
                flier.Flying = true;
                flier.Engine = outbound ? EngineState.Pushing : EngineState.Cruising;

                DartCloseUp dart = flier.Model;
                dart.gameObject.SetActive(true);
                dart.Place(flier.From, turn);
                dart.transform.localScale = Vector3.one * Size(flier);
                dart.Engine = flier.Engine;
                placed++;
            }
        }

        static bool Usable(Rect patch) => patch.width > 0f && patch.height > 0f;

        int FreeDarts()
        {
            int free = 0;
            for (int i = 0; i < fliers.Length; i++)
                if (!fliers[i].Flying) free++;
            return free;
        }

        // On along its way, past its end while it lingers out of sight; a patrol brakes as it nears the base.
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

            float t = flier.Age / flier.Seconds;
            Transform dart = flier.Model.transform;
            dart.position = flier.From + flier.Way * t;
            dart.localScale = Vector3.one * Size(flier);
            if (!flier.Outbound)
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

        // Full size but for the far end of its way, where it shrinks away to nothing, or grows out of it.
        float Size(Flier flier)
        {
            float t = flier.Age / flier.Seconds;
            float fromFar = flier.Outbound ? 1f - t : t;
            float grown = Mathf.Clamp01(fromFar / Mathf.Max(0.01f, fadeShare));
            return dartSize * grown * grown * (3f - 2f * grown);
        }
    }
}
