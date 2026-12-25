using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A small drone putting a building site together: it takes a plate from the pile, carries it to a point of the
    /// building's plan, holds it there while it tacks it on, and welds seams before it flies for the next. Nothing weighs
    /// anything up here, so there are no cranes, and it works at a wall or a roof alike. It flies gently, and works faster
    /// while its place is highlighted. What it does next is its <see cref="BuilderShift"/>'s to say. Its front is Z.
    /// </summary>
    public sealed class BuilderDrone : MonoBehaviour, IPlaceLoop, IPlaceAnswer
    {
        static readonly int WindowGlowId = Shader.PropertyToID("_WindowGlow");
        static readonly int LampGlowId = Shader.PropertyToID("_LampGlow");

        // The longest step a frame counts as, so a hitch doesn't throw it through a wall.
        const float LongestStep = 0.05f;

        // It keeps this far from its place's light on the way: closer, the light would burn it out white.
        const float LightBerth = 1.2f;

        const float TakeSeconds = 0.9f;
        const float WaitSeconds = 1.5f;

        // Where it holds a plate, seen from its middle, and half the plate's size: Art/HomeBase/places.py.
        static readonly Vector3 Carried = new Vector3(0f, -0.03f, 0.225f);
        static readonly Vector2 PlateHalf = new Vector2(0.17f, 0.11f);

        // It looks up at the player for this long, coming round and going back to its work within the shares at both ends.
        const float AnswerSeconds = 1.3f;
        const float AnswerTurn = 0.25f;

        [Tooltip("The plate it carries, shown while it has one.")]
        [SerializeField] Transform part;
        [Tooltip("The arc at the point it welds.")]
        [SerializeField] Renderer spark;
        [Tooltip("How fast it works at rest, as a share of how fast it does while its place is highlighted.")]
        [Range(0f, 1f)]
        [SerializeField] float paceAtRest = 0.4f;
        [Tooltip("Degrees it leans into setting off and braking.")]
        [Range(0f, 40f)]
        [SerializeField] float lean = 14f;

        BuilderShift shift;
        SiteWork site;
        Pose[] points;
        Pose pile;
        Vector3 lamp;
        Renderer body;
        WeldSpark arc;
        MaterialPropertyBlock block;
        Color windowGlow;
        Color lampGlow;
        Pose from;
        Pose to;
        float pace;
        float flight;
        float work;
        float clock;
        float level;
        float answering = AnswerSeconds;
        Vector3 eye;
        Vector3 drift;
        Vector3 at;
        Quaternion facing;
        int seam;
        Vector3 weld;
        bool welded;

        /// <summary>The plate it carries: also what the plates that are on look like.</summary>
        public Mesh Plate => part.GetComponent<MeshFilter>().sharedMesh;

        public Material PlateMaterial => part.GetComponent<Renderer>().sharedMaterial;

        /// <summary>Starts it working. All poses are in the space of its parent.</summary>
        /// <param name="points">The middles of the plates to come, Z out of the building and Y up along it.</param>
        /// <param name="pile">Where the plates lie, looked at as the drone does to take one.</param>
        /// <param name="lamp">Where the place's light hangs.</param>
        /// <param name="number">Which of the site's drones it is, from 0.</param>
        /// <param name="home">The point it starts at.</param>
        /// <param name="ahead">How far into its first task it is, from 0 to 1: no two drones of the base work in step.</param>
        /// <param name="ownPace">How fast this one works, 1 for the usual.</param>
        public void Begin(SiteWork site, Pose[] points, Pose pile, Vector3 lamp, int number, int home, float ahead, float ownPace)
        {
            this.site = site;
            this.points = points;
            this.pile = pile;
            this.lamp = lamp;
            pace = ownPace;
            seam = number;
            shift = new BuilderShift(site, home);
            block = new MaterialPropertyBlock();
            arc = spark.GetComponent<WeldSpark>();
            foreach (Renderer drawn in GetComponentsInChildren<Renderer>())
                if (drawn != spark && drawn.transform != part) body = drawn;
            windowGlow = body.sharedMaterial.GetColor(WindowGlowId);
            lampGlow = body.sharedMaterial.GetColor(LampGlowId);
            part.SetLocalPositionAndRotation(Carried, Quaternion.Euler(0f, 180f, 0f));

            // Every other one starts out with a plate already.
            at = pile.position;
            facing = pile.rotation;
            Next();
            if (number % 2 == 0) Next();
            clock = ahead * (flight + work);
            Move(0f);
        }

        public void SetHighlight(float highlight)
        {
            level = highlight;
        }

        public void Answer(Vector3 eye)
        {
            this.eye = transform.parent.InverseTransformPoint(eye);
            if (answering >= AnswerSeconds) answering = 0f;
        }

        /// <summary>Tells of a weld that has just been closed, once.</summary>
        /// <param name="point">Where, in the scene.</param>
        public bool TryTakeWeld(out Vector3 point)
        {
            point = welded ? transform.parent.TransformPoint(weld) : default;
            bool closed = welded;
            welded = false;
            return closed;
        }

        void Update()
        {
            if (shift == null) return;

            float step = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            // It stops working while it answers.
            if (answering < AnswerSeconds)
            {
                answering += step;
                Blink();
            }
            else
            {
                clock += step * pace * Mathf.Lerp(paceAtRest, 1f, level);
                // It may have begun past that moment, as the base opened.
                if (shift.Task == BuilderTask.Place && clock - flight >= WeldRun.Held && !site.IsPlaced(shift.Point)) Close();
                if (clock >= flight + work)
                {
                    if (shift.Task == BuilderTask.Weld) Close();
                    Next();
                }
            }

            Move(step);
        }

        void Close()
        {
            shift.Fix();
            weld = points[shift.Point].position;
            welded = true;
        }

        void Next()
        {
            shift.Next();
            clock = 0f;
            drift = Vector3.zero;
            from = new Pose(at, facing);
            switch (shift.Task)
            {
                case BuilderTask.Fetch:
                    to = pile;
                    work = TakeSeconds;
                    break;
                case BuilderTask.Wait:
                    to = from;
                    work = WaitSeconds;
                    break;
                default:
                    to = AtPoint(points[shift.Point]);
                    work = WeldRun.Seconds;
                    seam = shift.Task == BuilderTask.Place ? 0 : seam + 1;
                    break;
            }

            flight = shift.Task == BuilderTask.Wait ? 0f : GentleFlight.SecondsFor(Vector3.Distance(from.position, to.position));
        }

        // Before the building, facing it, so that the plate it holds lies just where it belongs.
        static Pose AtPoint(Pose point)
        {
            Quaternion facing = Quaternion.LookRotation(-point.forward, point.up);
            return new Pose(point.position - facing * Carried, facing);
        }

        void Move(float step)
        {
            float busy = clock - flight;
            if (busy < 0f)
            {
                Fly(clock / flight);
                arc.Burn(0f);
            }
            else
            {
                at = to.position;
                facing = to.rotation;
                if (shift.Task == BuilderTask.Place || shift.Task == BuilderTask.Weld) Weld(busy, step);
            }

            float looking = Mathf.Min(answering, AnswerSeconds - answering) / AnswerTurn;
            Quaternion seen = facing;
            // Not while it still holds a plate against the building.
            bool holds = shift.Task == BuilderTask.Place && !site.IsPlaced(shift.Point) && busy > 0f;
            if (looking > 0f && !holds)
                seen = Quaternion.Slerp(facing, Quaternion.LookRotation(eye - at), Mathf.SmoothStep(0f, 1f, looking));
            transform.SetLocalPositionAndRotation(at, seen);
            Carry(busy);
        }

        // Away from where it was as it faced it, over in a curve, and up to the next point the way it will face it.
        void Fly(float share)
        {
            float gone = GentleFlight.At(share, out float push);
            float bow = Mathf.Clamp(Vector3.Distance(from.position, to.position) * 0.45f, 0.1f, 0.7f);
            Vector3 leave = from.position - from.forward * bow;
            Vector3 come = to.position - to.forward * bow;
            float left = 1f - gone;
            at = left * left * left * from.position + 3f * left * left * gone * leave + 3f * left * gone * gone * come
                + gone * gone * gone * to.position;
            Vector3 off = at - lamp;
            float near = Mathf.Max(off.magnitude, 0.05f);
            if (near < LightBerth) at += off * ((LightBerth / near - 1f) * Mathf.SmoothStep(0f, 1f, Mathf.Min(gone, left) * 6f));

            Vector3 way = to.position - from.position;
            way.y = 0f;
            if (way.sqrMagnitude < 0.04f)
            {
                facing = Quaternion.Slerp(from.rotation, to.rotation, gone);
                return;
            }

            Quaternion ahead = Quaternion.LookRotation(way) * Quaternion.Euler(push * lean, 0f, 0f);
            facing = Quaternion.Slerp(from.rotation, ahead, Mathf.SmoothStep(0f, 1f, share / 0.4f));
            facing = Quaternion.Slerp(facing, to.rotation, Mathf.SmoothStep(0f, 1f, (share - 0.55f) / 0.45f));
        }

        void Weld(float busy, float step)
        {
            Pose point = points[shift.Point];
            float burns = WeldRun.Arc(busy, out float along);
            if (answering < AnswerSeconds) burns = 0f;
            Vector2 torch = Torch(along);

            // Once the plate holds, it follows its torch, a little below it so the arc stays in sight.
            Vector3 wanted = busy > WeldRun.Held || shift.Task == BuilderTask.Weld
                ? new Vector3(torch.x * 0.7f, torch.y - PlateHalf.y - 0.03f, 0.02f)
                : Vector3.zero;
            drift = Vector3.Lerp(drift, wanted, 1f - Mathf.Exp(-2.2f * step));
            at += point.rotation * drift;

            arc.Burn(burns);
            if (burns <= 0f) return;

            arc.transform.SetPositionAndRotation(
                transform.parent.TransformPoint(point.position + point.rotation * new Vector3(torch.x, torch.y, 0.012f)),
                transform.parent.rotation * point.rotation);
        }

        // Along one edge of the plate, another every time: the top first, then the sides and the bottom.
        Vector2 Torch(float along)
        {
            float across = Mathf.Lerp(-1f, 1f, along);
            switch (seam % 4)
            {
                case 0: return new Vector2(across * PlateHalf.x, PlateHalf.y);
                case 1: return new Vector2(PlateHalf.x, -across * PlateHalf.y);
                case 2: return new Vector2(-PlateHalf.x, across * PlateHalf.y);
                default: return new Vector2(-across * PlateHalf.x, -PlateHalf.y);
            }
        }

        // It has a plate from the pile until the plate holds by itself.
        void Carry(float busy)
        {
            float held = 0f;
            if (shift.Task == BuilderTask.Fetch) held = Mathf.SmoothStep(0f, 1f, (busy - 0.4f) / 0.3f);
            else if (shift.Task == BuilderTask.Place && !site.IsPlaced(shift.Point)) held = 1f;

            bool carries = held > 0f;
            if (part.gameObject.activeSelf != carries) part.gameObject.SetActive(carries);
            if (carries) part.localScale = Vector3.one * held;
        }

        // Two short blinks of its lamps as it looks up.
        void Blink()
        {
            float bright = 1f;
            if (answering < AnswerSeconds)
            {
                float blink = Mathf.Max(1f - Mathf.Abs(answering - 0.4f) / 0.13f, 1f - Mathf.Abs(answering - 0.75f) / 0.13f);
                bright = 1f + 2.2f * Mathf.Max(blink, 0f);
            }

            block.SetColor(WindowGlowId, windowGlow * bright);
            block.SetColor(LampGlowId, lampGlow * bright);
            body.SetPropertyBlock(block);
        }
    }
}
