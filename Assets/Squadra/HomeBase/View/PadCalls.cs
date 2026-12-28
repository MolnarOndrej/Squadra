using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The calls of the landing pads: while a shuttle comes in, the lamps of its pad run round. The hull's shader draws
    /// them for several pads at a time, and this keeps the shuttles' calls apart.
    /// </summary>
    [AutoStaticsCleanup]
    static partial class PadCalls
    {
        static readonly int CallsId = Shader.PropertyToID("_PadCalls");

        // As in HomeBaseHull.shader.
        const int Most = 2;

        static Vector4[] calls;

        /// <summary>Says how strongly the lamps of a pad call. A call takes one of the few places and gives it back at 0.</summary>
        /// <param name="place">What the last one for this pad returned, or -1.</param>
        /// <returns>The call's place, or -1 when it is over or all places are taken.</returns>
        public static int Show(int place, Vector3 pad, float strength)
        {
            calls ??= new Vector4[Most];
            for (int i = 0; i < Most && place < 0; i++)
                if (calls[i].w <= 0f) place = i;
            if (place < 0) return -1;

            calls[place] = new Vector4(pad.x, pad.y, pad.z, strength);
            Shader.SetGlobalVectorArray(CallsId, calls);
            return strength > 0f ? place : -1;
        }
    }
}
