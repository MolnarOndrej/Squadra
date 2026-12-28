using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The arc of a builder drone's weld: a small bright point, sparks that fly off it and the light it throws on what is
    /// near. <c>WeldSpark.shader</c> moves the sparks, which go on falling a while after the arc is out, also once it burns
    /// again; this only says where the arc is, how it moves and when it burned.
    /// </summary>
    [NoAutoStaticsCleanup]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class WeldSpark : MonoBehaviour
    {
        static readonly int ArcId = Shader.PropertyToID("_Arc");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int SinceId = Shader.PropertyToID("_Since");
        static readonly int MovesId = Shader.PropertyToID("_Moves");
        static readonly int BeforeId = Shader.PropertyToID("_Before");
        static readonly int BeforeMovesId = Shader.PropertyToID("_BeforeMoves");

        // The arc's own point and the sparks round it.
        const int Quads = 25;
        // How far a spark can get from the arc, in units.
        const float Reach = 1f;
        // No spark lasts longer than this: the most in the material's _SparkSeconds.
        const float SparkSeconds = 1.3f;

        [Tooltip("The light it throws round it.")]
        [ColorUsage(false)]
        [SerializeField] Color lightColor = new Color(0.72f, 0.86f, 1f);
        [Min(0f)]
        [SerializeField] float lightStrength = 0.9f;
        [Min(0.1f)]
        [SerializeField] float lightRange = 1.1f;

        // The same for all of them, made with the first and kept for good.
        static Mesh quads;

        MeshRenderer drawn;
        Light thrown;
        MaterialPropertyBlock block;
        Vector3 at;
        Quaternion turn;
        Vector3 moves;
        float burning;
        float lit;
        float gone = SparkSeconds;
        // Of the burn before this one, whose sparks may still be falling: where it ended, how the arc moved then, and how long
        // ago it went out and had lit up. No spark lasts through a third.
        Vector3 burnedAt;
        Vector3 burnedMoves;
        Vector3 beforeAt;
        Vector3 beforeMoves;
        float beforeGone = SparkSeconds;
        float beforeLit = SparkSeconds;

        void Awake()
        {
            if (quads == null) quads = NumberedQuads.Make("Weld Spark", Quads, new Bounds(Vector3.zero, 2f * Reach * Vector3.one));
            GetComponent<MeshFilter>().sharedMesh = quads;
            drawn = GetComponent<MeshRenderer>();
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            transform.localScale = Vector3.one;

            thrown = gameObject.AddComponent<Light>();
            thrown.type = LightType.Point;
            thrown.color = lightColor;
            thrown.range = lightRange;
            thrown.shadows = LightShadows.None;

            block = new MaterialPropertyBlock();
            block.SetFloat(SeedId, Random.Range(1f, 100f));
            drawn.enabled = thrown.enabled = false;
        }

        /// <summary>Puts the arc where the torch is, in the scene, its front out of what it burns on.</summary>
        public void MoveTo(Vector3 point, Quaternion facing)
        {
            // The sparks that are flying keep to where they came from.
            float step = Time.unscaledDeltaTime;
            moves = burning > 0f && lit > 0f && step > 0f ? Vector3.Lerp(moves, (point - at) / step, 0.3f) : Vector3.zero;
            at = point;
            turn = facing;
        }

        /// <summary>Call once a frame, after it was moved.</summary>
        /// <param name="arc">How brightly it burns, from 0, when it is out, to 1.</param>
        public void Burn(float arc)
        {
            float step = Time.unscaledDeltaTime;
            beforeGone = Mathf.Min(beforeGone + step, SparkSeconds);
            beforeLit = Mathf.Min(beforeLit + step, SparkSeconds);
            if (arc > 0f)
            {
                if (burning <= 0f)
                {
                    (beforeAt, beforeMoves) = (burnedAt, burnedMoves);
                    beforeGone = Mathf.Min(gone + step, SparkSeconds);
                    beforeLit = Mathf.Min(lit + step, SparkSeconds);
                    lit = 0f;
                }

                gone = 0f;
                burnedAt = at;
                burnedMoves = moves;
            }
            else
            {
                gone = Mathf.Min(gone + step, SparkSeconds);
            }

            burning = arc;
            lit += step;
            bool seen = gone < SparkSeconds;
            if (drawn.enabled != seen) drawn.enabled = seen;
            if (thrown.enabled != arc > 0f) thrown.enabled = arc > 0f;
            if (!seen) return;

            // The drone flies on while its last sparks still fall.
            transform.SetPositionAndRotation(at, turn);
            thrown.intensity = lightStrength * arc;
            block.SetFloat(ArcId, arc);
            block.SetVector(SinceId, new Vector4(lit, gone, beforeGone, beforeLit));
            block.SetVector(MovesId, moves);
            block.SetVector(BeforeId, beforeAt - at);
            block.SetVector(BeforeMovesId, beforeMoves);
            drawn.SetPropertyBlock(block);
        }
    }
}
