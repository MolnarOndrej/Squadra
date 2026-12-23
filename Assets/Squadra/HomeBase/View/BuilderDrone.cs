using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A small drone putting a building site together: it takes a part from the stock, carries it to a point of the
    /// building's plan, holds it there while it welds it in, and flies back for the next. Nothing weighs anything up
    /// here, so there are no cranes. It flies gently, and works faster while its place is highlighted. Its front is Z.
    /// </summary>
    public sealed class BuilderDrone : MonoBehaviour, IPlaceLoop
    {
        // The shares of a round at which it has the part, sets off, arrives, is done and is on the way back.
        const float Picked = 0.05f;
        const float Leaves = 0.1f;
        const float Arrives = 0.4f;
        const float Done = 0.78f;
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("The part it carries, shown while it has one.")]
        [SerializeField] Transform part;
        [Tooltip("The spark at the point it welds.")]
        [SerializeField] Renderer spark;
        [ColorUsage(false, true)]
        [SerializeField] Color sparkColor = new Color(5f, 7.5f, 10f);
        [Tooltip("Seconds a round takes while the place is highlighted.")]
        [Min(1f)]
        [SerializeField] float roundSeconds = 9f;
        [Tooltip("How fast it works at rest, as a share of that.")]
        [Range(0f, 1f)]
        [SerializeField] float paceAtRest = 0.4f;
        [Tooltip("Where it stops, seen from the point it works on.")]
        [SerializeField] Vector3 standOff = new Vector3(0f, 0.03f, -0.3f);
        [Tooltip("How far its way arches up, as a share of the way.")]
        [SerializeField] float arch = 0.22f;

        MaterialPropertyBlock block;
        Vector3 stock;
        Vector3[] work;
        int target;
        int stride = 1;
        float round;
        float level;

        /// <summary>Starts it working.</summary>
        /// <param name="stock">Where the parts wait, in the space of its parent, as the points are.</param>
        /// <param name="work">The points of the plan the parts belong to.</param>
        /// <param name="number">Which of the site's drones it is, from 0, and <paramref name="crew"/> how many there are:
        /// they share the points and the time out between them.</param>
        public void Begin(Vector3 stock, Vector3[] work, int number, int crew)
        {
            this.stock = stock;
            this.work = work;
            target = number % work.Length;
            stride = crew;
            round = (float)number / crew;
            Fly(0f);
        }

        public void SetHighlight(float highlight)
        {
            level = highlight;
        }

        void Update()
        {
            if (work == null) return;

            float step = Time.unscaledDeltaTime;
            round += step / roundSeconds * Mathf.Lerp(paceAtRest, 1f, level);
            if (round >= 1f)
            {
                round -= 1f;
                target = (target + stride) % work.Length;
            }

            Fly(step);
        }

        void Fly(float step)
        {
            Vector3 home = stock + standOff;
            Vector3 there = work[target] + standOff;
            // Out with the part, then back without.
            float out2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Leaves, Arrives, round));
            float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Done, 1f, round));
            float along = out2 - back;
            Vector3 at = Vector3.Lerp(home, there, along);
            at.y += Mathf.Sin(along * Mathf.PI) * arch * Vector3.Distance(home, there);

            // It looks where it goes on the way, and at its work once there.
            bool flying = (round > Leaves && round < Arrives) || round > Done;
            Vector3 way = round > Done ? home - there : there - home;
            way.y = 0f;
            Quaternion facing = flying && way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : Quaternion.identity;
            facing = step > 0f ? Quaternion.Slerp(transform.localRotation, facing, 1f - Mathf.Exp(-3.5f * step)) : facing;
            transform.SetLocalPositionAndRotation(at, facing);

            // The part shrinks into the plan as the weld closes.
            float held = round < Picked ? 0f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Done - 0.08f, Done, round));
            part.localScale = Vector3.one * held;
            bool carries = held > 0.01f;
            if (part.gameObject.activeSelf != carries) part.gameObject.SetActive(carries);

            bool welds = round > Arrives + 0.04f && round < Done;
            if (spark.enabled != welds) spark.enabled = welds;
            if (!welds) return;

            block ??= new MaterialPropertyBlock();
            block.SetColor(EmissionColorId, sparkColor * (0.35f + 0.65f * Mathf.PerlinNoise1D(Time.unscaledTime * 17f + stride + target * 7f)));
            spark.SetPropertyBlock(block);
        }
    }
}
