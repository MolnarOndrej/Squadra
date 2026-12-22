using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The way Dodge Practice's training drones fly between lanes, joining or leaving: out past the edge of the view
    /// nearest them, round outside it, and back in, so a drone never crosses a lane, a hint or the Dart. It goes by the
    /// view as it was at rest when the run started, not by the camera's later moves.
    /// </summary>
    public sealed class DroneFlightPath
    {
        readonly Vector3 eye;
        readonly Quaternion eyeTurn;
        readonly float tanHalf;
        readonly float aspect;

        /// <summary>Paths round what <paramref name="view"/> sees now.</summary>
        public DroneFlightPath(Camera view)
        {
            eye = view.transform.position;
            eyeTurn = view.transform.rotation;
            tanHalf = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            aspect = view.aspect;
        }

        /// <summary>
        /// A point a share <paramref name="t"/> of the way along a flight from one post to another: out past the edge
        /// nearest the first, round outside the view, <paramref name="swingOut"/> out from its middle (1 is the edge's
        /// middle), and in at the second. A join only comes in (<paramref name="arrives"/>); a leave only goes out
        /// (<paramref name="leaves"/>).
        /// </summary>
        public Vector3 At(Vector3 from, Vector3 to, float t, bool leaves, bool arrives, float swingOut)
        {
            Vector3 a = ToView(from);
            Vector3 b = ToView(to);
            float outward = Mathf.Max(swingOut, Mathf.Max(a.y, b.y));
            float angleA = a.x;
            float angleB = b.x;
            if (leaves && arrives)
            {
                // Out, round, in: the shorter way round.
                float turn = Mathf.DeltaAngle(angleA * Mathf.Rad2Deg, angleB * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                if (t < 0.3f) return FromView(angleA, Mathf.Lerp(a.y, outward, Smooth(t / 0.3f)), a.z);
                if (t > 0.7f) return FromView(angleB, Mathf.Lerp(outward, b.y, Smooth((t - 0.7f) / 0.3f)), b.z);
                float round = Smooth((t - 0.3f) / 0.4f);
                return FromView(angleA + turn * round, outward, Mathf.Lerp(a.z, b.z, round));
            }

            if (leaves) return FromView(angleA, Mathf.Lerp(a.y, outward, t), a.z);
            return FromView(angleB, Mathf.Lerp(outward, b.y, t), b.z);
        }

        /// <summary>Eases a share from 0 to 1 in and out.</summary>
        public static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // A world point in the rest view's terms: its angle round the view's middle, how far out toward the view's
        // edge it is (1 at the middle of an edge), and its depth.
        Vector3 ToView(Vector3 world)
        {
            Vector3 local = Quaternion.Inverse(eyeTurn) * (world - eye);
            float depth = Mathf.Max(0.01f, local.z);
            float x = local.x / (depth * tanHalf * aspect);
            float y = local.y / (depth * tanHalf);
            return new Vector3(Mathf.Atan2(y, x), Mathf.Sqrt(x * x + y * y), depth);
        }

        Vector3 FromView(float angle, float outward, float depth)
        {
            var local = new Vector3(Mathf.Cos(angle) * outward * depth * tanHalf * aspect,
                Mathf.Sin(angle) * outward * depth * tanHalf, depth);
            return eye + eyeTurn * local;
        }
    }
}
