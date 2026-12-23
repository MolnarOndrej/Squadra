using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A shuttle that keeps coming to the pad it is placed on: it glides in from far away, slows, sinks onto the pad,
    /// stands a while, rises, turns and leaves. Gently all the way, since nothing in orbit has a reason to hurry. Runs on
    /// real time. Its front is Z.
    /// </summary>
    public sealed class BaseShuttle : MonoBehaviour
    {
        [Header("Its ways, seen from the pad, in the scene's directions")]
        [SerializeField] Vector3 comesFrom = new Vector3(-40f, 9f, 12f);
        [SerializeField] Vector3 leavesTo = new Vector3(-34f, 14f, 34f);
        [Tooltip("How high over the pad it stops, and starts off from.")]
        [Min(0.1f)]
        [SerializeField] float hoverHeight = 1f;

        [Header("Its round, in seconds")]
        [Min(0f)]
        [SerializeField] float away = 34f;
        [Min(1f)]
        [SerializeField] float flight = 17f;
        [Min(1f)]
        [SerializeField] float hover = 5f;
        [Min(0f)]
        [SerializeField] float stand = 16f;
        [Tooltip("How far into its round it is as the base opens.")]
        [Min(0f)]
        [SerializeField] float startsAt;

        [Tooltip("Degrees it leans into a turn, for every degree it turns a second.")]
        [SerializeField] float lean = 1.2f;

        // It has its full size after an eighth of its way in.
        const float SpeckUntil = 8f;

        ShuttleRound round;
        Renderer[] parts;
        Vector3 pad;
        Quaternion landed;
        double clock;
        bool shown = true;

        void Start()
        {
            round = new ShuttleRound(away, flight, hover, stand);
            parts = GetComponentsInChildren<Renderer>();
            pad = transform.position;
            // It stands on the pad the way it came in.
            landed = Quaternion.LookRotation(Flat(-comesFrom));
            clock = startsAt;
            Fly();
        }

        void Update()
        {
            clock = (clock + Time.unscaledDeltaTime) % round.Length;
            Fly();
        }

        void Fly()
        {
            ShuttleState state = round.At(clock, out float share);
            Show(state != ShuttleState.Away);
            Quaternion off = Quaternion.LookRotation(Flat(leavesTo));
            float eased = Mathf.SmoothStep(0f, 1f, share);
            switch (state)
            {
                case ShuttleState.Coming:
                    // Fast far out, and slower the nearer it is.
                    Along(comesFrom, Mathf.Pow(1f - share, 2.4f), -1f);
                    break;
                case ShuttleState.Landing:
                    transform.SetPositionAndRotation(pad + Vector3.up * (hoverHeight * (1f - eased)), landed);
                    break;
                case ShuttleState.Standing:
                    transform.localScale = Vector3.one;
                    transform.SetPositionAndRotation(pad, landed);
                    break;
                case ShuttleState.Lifting:
                    transform.SetPositionAndRotation(pad + Vector3.up * (hoverHeight * eased), Quaternion.Slerp(landed, off, Mathf.SmoothStep(0f, 1f, share * 1.6f - 0.6f)));
                    break;
                case ShuttleState.Leaving:
                    Along(leavesTo, Mathf.Pow(share, 2.4f), 1f);
                    break;
            }
        }

        // On its way between the point over the pad (0) and far away (1): level near the pad, then a long climb.
        void Along(Vector3 far, float share, float way)
        {
            Vector3 over = pad + Vector3.up * hoverHeight;
            transform.position = On(over, far, share);
            // Where it comes and goes in sight of the camera it grows out of a speck instead of popping up.
            transform.localScale = Vector3.one * Mathf.Clamp01((1f - share) * SpeckUntil);
            Vector3 heading = Way(far, share) * way;
            Vector3 ahead = Way(far, Mathf.Min(share + 0.02f, 1f)) * way;
            float turn = Vector3.SignedAngle(Flat(heading), Flat(ahead), Vector3.up) * way;
            // The nose stays closer to level than its way does.
            heading.y *= 0.4f;
            transform.rotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, Mathf.Clamp(-turn * lean * 6f, -20f, 20f));
        }

        static Vector3 On(Vector3 over, Vector3 far, float t)
        {
            return over + Flat(far) * (2f * t * (1f - t) * far.magnitude * 0.5f) + far * (t * t);
        }

        static Vector3 Way(Vector3 far, float t)
        {
            return (Flat(far) * ((1f - 2f * t) * far.magnitude) + far * (2f * t)).normalized;
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;

        void Show(bool show)
        {
            if (show == shown) return;

            shown = show;
            foreach (Renderer part in parts) part.enabled = show;
        }
    }
}
