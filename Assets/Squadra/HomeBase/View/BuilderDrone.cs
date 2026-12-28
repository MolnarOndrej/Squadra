using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A small drone putting a building site together: it takes a plate from the pile, carries it to a point of the
    /// building's plan, holds it there while it tacks it on, and welds seams before it flies for the next. Nothing weighs
    /// anything up here, so there are no cranes, and it works at a wall or a roof alike. It flies gently, and works faster
    /// while its place is highlighted. What it does and where it is comes from its member of the site's <see cref="SiteCrew"/>,
    /// which keeps the drones out of each other's way; this turns, leans and lights it. Its front is Z.
    /// </summary>
    public sealed class BuilderDrone : MonoBehaviour, IPlaceLoop, IPlaceAnswer
    {
        static readonly int WindowGlowId = Shader.PropertyToID("_WindowGlow");
        static readonly int LampGlowId = Shader.PropertyToID("_LampGlow");

        // The longest step a frame counts as, so a hitch doesn't throw it through a wall.
        const float LongestStep = 0.05f;

        // Where it holds a plate, seen from its middle: Art/HomeBase/places.py.
        static readonly Vector3 Carried = new Vector3(0f, -WorkPoint.HoldsBelow, WorkPoint.HoldsAhead);

        // It looks up at the player for this long, coming round and going back to its work within the shares at both ends.
        const float LooksUpSeconds = 1.3f;
        const float AnswerTurn = 0.25f;

        [Tooltip("The plate it carries, shown while it has one.")]
        [SerializeField] Transform part;
        [Tooltip("The arc at the point it welds.")]
        [SerializeField] Renderer spark;
        [Tooltip("The glow of its welds while they are hot.")]
        [SerializeField] Material hotSeam;
        [Tooltip("How fast it works at rest, as a share of how fast it does while its place is highlighted.")]
        [Range(0f, 1f)]
        [SerializeField] float paceAtRest = 0.4f;
        [Tooltip("Degrees it leans into setting off and braking.")]
        [Range(0f, 40f)]
        [SerializeField] float lean = 14f;

        CrewDrone member;
        SiteWork site;
        Pose[] points;
        Pose pile;
        Renderer body;
        WeldSpark arc;
        MaterialPropertyBlock block;
        Color windowGlow;
        Color lampGlow;
        // How it looks as it sets off, and as it arrives.
        Quaternion from;
        Quaternion to;
        int tasks;
        int welds;
        float level;
        float answering = LooksUpSeconds;
        Vector3 eye;
        Vector3 at;
        Quaternion facing;
        // The one it is at and the one before, which may still glow.
        WeldSeam hot;
        WeldSeam cooling;
        Vector3 weld;
        bool welded;

        /// <summary>The plate it carries: also what the plates that are on look like.</summary>
        public Mesh Plate => part.GetComponent<MeshFilter>().sharedMesh;

        public Material PlateMaterial => part.GetComponent<Renderer>().sharedMaterial;

        /// <summary>Starts it working. All poses are in the space of its parent.</summary>
        /// <param name="member">What it does and where it is, begun already.</param>
        /// <param name="points">The middles of the plates to come, Z out of the building and Y up along it.</param>
        /// <param name="pile">Where it hovers to take a plate, looked at as it does then.</param>
        public void Begin(SiteWork site, CrewDrone member, Pose[] points, Pose pile)
        {
            this.site = site;
            this.member = member;
            this.points = points;
            this.pile = pile;
            block = new MaterialPropertyBlock();
            arc = spark.GetComponent<WeldSpark>();
            hot = new WeldSeam(hotSeam);
            cooling = new WeldSeam(hotSeam);
            foreach (Renderer drawn in GetComponentsInChildren<Renderer>())
                if (drawn != spark && drawn.transform != part) body = drawn;
            windowGlow = body.sharedMaterial.GetColor(WindowGlowId);
            lampGlow = body.sharedMaterial.GetColor(LampGlowId);
            part.SetLocalPositionAndRotation(Carried, Quaternion.Euler(0f, 180f, 0f));
            facing = pile.rotation;
            TakeUp();
            Move(0f);
        }

        /// <summary>The same place or way for the rules, which know no Unity.</summary>
        public static System.Numerics.Vector3 Rules(Vector3 vector) => new System.Numerics.Vector3(vector.x, vector.y, vector.z);

        public void SetHighlight(float highlight)
        {
            level = highlight;
        }

        public float AnswerSeconds => LooksUpSeconds;

        public void Answer(Vector3 eye)
        {
            this.eye = transform.parent.InverseTransformPoint(eye);
            answering = 0f;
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
            if (member == null) return;

            float step = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            float seconds = 0f;
            // It stops working while it answers.
            if (answering < LooksUpSeconds)
            {
                answering += step;
                Blink();
            }
            else
            {
                seconds = step * Mathf.Lerp(paceAtRest, 1f, level);
            }

            member.Advance(seconds, step);
            if (member.Welds != welds)
            {
                welds = member.Welds;
                weld = points[member.LastWeld].position;
                welded = true;
            }

            if (member.Tasks != tasks) TakeUp();
            Move(step);
        }

        void TakeUp()
        {
            tasks = member.Tasks;
            from = facing;
            switch (member.Task)
            {
                case BuilderTask.Fetch:
                    to = pile.rotation;
                    break;
                case BuilderTask.Wait:
                    to = from;
                    break;
                default:
                    Pose plate = points[member.Point];
                    to = Quaternion.LookRotation(-plate.forward, plate.up);
                    (hot, cooling) = (cooling, hot);
                    hot.Begin(transform.parent.localToWorldMatrix * Matrix4x4.TRS(plate.position, plate.rotation, Vector3.one), Torch(0f), Torch(1f));
                    break;
            }
        }

        void Move(float step)
        {
            float busy = member.Busy;
            System.Numerics.Vector3 place = member.Position;
            at = new Vector3(place.X, place.Y, place.Z);
            facing = busy < 0f ? Heading(member.Share) : to;
            cooling.Advance(step, 0f, 0f);
            if (busy >= 0f && (member.Task == BuilderTask.Place || member.Task == BuilderTask.Weld))
            {
                Weld(busy, step);
            }
            else
            {
                arc.Burn(0f);
                hot.Advance(step, 0f, 0f);
            }

            float looking = Mathf.Min(answering, LooksUpSeconds - answering) / AnswerTurn;
            Quaternion seen = facing;
            // Not while it still holds a plate against the building.
            bool holds = member.Task == BuilderTask.Place && !site.IsPlaced(member.Point) && busy > 0f;
            if (looking > 0f && !holds)
                seen = Quaternion.Slerp(facing, Quaternion.LookRotation(eye - at), Mathf.SmoothStep(0f, 1f, looking));
            transform.SetLocalPositionAndRotation(at, seen);
            Carry(busy);
        }

        // Away as it faced where it was, then the way it flies, and up to the next point the way it will face that.
        Quaternion Heading(float share)
        {
            float gone = GentleFlight.At(share, out float push);
            System.Numerics.Vector3 flies = member.To - member.From;
            var way = new Vector3(flies.X, 0f, flies.Z);
            if (way.sqrMagnitude < 0.04f) return Quaternion.Slerp(from, to, gone);

            Quaternion ahead = Quaternion.LookRotation(way) * Quaternion.Euler(push * lean, 0f, 0f);
            Quaternion turned = Quaternion.Slerp(from, ahead, Mathf.SmoothStep(0f, 1f, share / 0.4f));
            return Quaternion.Slerp(turned, to, Mathf.SmoothStep(0f, 1f, (share - 0.55f) / 0.45f));
        }

        void Weld(float busy, float step)
        {
            Pose point = points[member.Point];
            float burns = WeldRun.Arc(busy, out float along);
            if (answering < LooksUpSeconds) burns = 0f;
            Vector2 torch = Torch(along);
            hot.Advance(step, burns, along);
            if (burns > 0f)
                arc.MoveTo(transform.parent.TransformPoint(point.position + point.rotation * new Vector3(torch.x, torch.y, 0.012f)),
                    transform.parent.rotation * point.rotation);
            arc.Burn(burns);
        }

        Vector2 Torch(float along)
        {
            System.Numerics.Vector2 torch = PlateSeam.Torch(member.Seam, along);
            return new Vector2(torch.X, torch.Y);
        }

        // It has a plate from the pile until the plate holds by itself.
        void Carry(float busy)
        {
            float held = 0f;
            if (member.Task == BuilderTask.Fetch) held = Mathf.SmoothStep(0f, 1f, (busy - 0.4f) / 0.3f);
            else if (member.Task == BuilderTask.Place && !site.IsPlaced(member.Point)) held = 1f;

            bool carries = held > 0f;
            if (part.gameObject.activeSelf != carries) part.gameObject.SetActive(carries);
            if (carries) part.localScale = Vector3.one * held;
        }

        // Two short blinks of its lamps as it looks up.
        void Blink()
        {
            float bright = 1f;
            if (answering < LooksUpSeconds)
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
