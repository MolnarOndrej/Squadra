using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The two of the ground crew and their small cart on the platform of the pair on watch: they wait at its edge, come to
    /// the Darts once those have touched down, and are back at the edge well before they set off again.
    /// </summary>
    sealed class WatchCrew
    {
        const int People = 2;
        const float WalkSpeed = 0.07f;
        const float DriveSpeed = 0.2f;

        // To the right of the way the pair points, and ahead, from the middle between the two: where each waits at the edge,
        // and where it goes: to the nose of the nearer Dart, to its wing, and beside it. The cart is the last. Their ways
        // cross only while the cart stands.
        static readonly Vector2[] Edge = { new Vector2(0.90f, 0.08f), new Vector2(0.93f, -0.16f), new Vector2(0.85f, -0.36f) };
        static readonly Vector2[] Work = { new Vector2(0.50f, 0.40f), new Vector2(0.64f, -0.14f), new Vector2(0.80f, 0f) };
        // The cart is there first, and the last to leave.
        static readonly Vector2[] Spare = { new Vector2(2.6f, 7f), new Vector2(3.3f, 6.2f), new Vector2(1.5f, 5f) };

        readonly ServiceCall[] calls = new ServiceCall[People + 1];
        readonly Matrix4x4 ground;
        readonly TrafficBatch crew;
        readonly TrafficBatch cart;

        /// <param name="middle">On the floor, in the middle between the two Darts.</param>
        /// <param name="ahead">The way they point as they stand, level.</param>
        /// <param name="stands">How long they stand, in seconds.</param>
        public WatchCrew(GameObject crewMember, GameObject cart, Material material, Vector3 middle, Vector3 ahead, double stands, Bounds within)
        {
            ground = Matrix4x4.TRS(middle, Quaternion.LookRotation(ahead), Vector3.one);
            crew = new TrafficBatch(crewMember, material, People, within, false);
            this.cart = new TrafficBatch(cart, material, 1, within, true);
            for (int i = 0; i < calls.Length; i++)
            {
                float ride = Vector2.Distance(Edge[i], Work[i]) / (i < People ? WalkSpeed : DriveSpeed);
                calls[i] = new ServiceCall(stands, Spare[i].x, Spare[i].y, ride);
            }
        }

        /// <param name="standing">Seconds since the pair has touched down; negative while it is out.</param>
        public void Draw(double standing)
        {
            for (int i = 0; i < People; i++)
            {
                float share = calls[i].At(standing);
                Vector2 way = calls[i].Done(standing) ? Edge[i] - Work[i] : Work[i] - Edge[i];
                // There, and at the edge, they look at the Darts.
                if (share <= 0f || share >= 1f) way = new Vector2(-1f, 0f);
                crew.Places[i] = Stand(i, share, way);
            }

            // It backs away as it came.
            cart.Places[0] = Stand(People, calls[People].At(standing), Work[People] - Edge[People]);
            crew.Draw();
            cart.Draw();
        }

        Matrix4x4 Stand(int one, float share, Vector2 facing)
        {
            Vector2 at = Vector2.Lerp(Edge[one], Work[one], share);
            return ground * Matrix4x4.TRS(new Vector3(at.x, 0f, at.y), Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y)), Vector3.one);
        }
    }
}
