using Squadra.Warp;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// How a warp looks, sounds and is timed: the materials of its parts, how much of each is drawn, how long everything
    /// lasts and how the jump runs through a squadron. The shipped one is <c>Warp/WarpLook.asset</c>;
    /// <c>Squadra &gt; Build Showcase Scene</c> makes it and its materials when they are missing and otherwise leaves them as
    /// edited.
    /// </summary>
    [CreateAssetMenu(menuName = "Squadra/Warp Look", fileName = "WarpLook")]
    public sealed class WarpLook : ScriptableObject
    {
        [Header("Seconds")]
        [Tooltip("From the first thread of light to the jump of a Dart that leaves.")]
        [SerializeField, Min(0.3f)] float gather = 2.6f;
        [Tooltip("The same where one is about to arrive.")]
        [SerializeField, Min(0.3f)] float herald = 1.3f;
        [Tooltip("The end of either, when everything draws tight.")]
        [SerializeField, Min((float)WarpTiming.DrawsAhead)] float hush = 0.24f;
        [Tooltip("From the jump until nothing is left to see.")]
        [SerializeField, Min(0.5f)] float wake = 3f;
        [Tooltip("How long the hull of a Dart that has arrived glows.")]
        [SerializeField, Min(0.05f)] float cool = 1.3f;

        [Header("A squadron")]
        [Tooltip("How long the jump takes to run over one Dart length of the formation.")]
        [SerializeField, Min(0f)] float waveSecondsPerLength = 0.085f;
        [Tooltip("The most seconds from the first jump to the last, however large the fleet.")]
        [SerializeField, Min(0f)] float longestWave = 1.1f;
        [Tooltip("How strong what the whole squadron shares is: the bow wave, the threads that gather and the first flash.")]
        [SerializeField, Range(0f, 4f)] float shared = 1f;
        [Tooltip("What each Dart keeps for itself in a squadron large enough to share.")]
        [SerializeField] WarpShare ownInSquadron = new WarpShare(0.16f, 0f, 0.55f, 0.35f);
        [Tooltip("From how many Darts on they share.")]
        [SerializeField, Min(2)] int sharesFrom = 3;

        [Header("What is drawn")]
        [SerializeField] WarpDetail close = new WarpDetail { threads = 72, filaments = 12, rings = 4, cracks = 36, segments = 72, grains = 340 };
        [Tooltip("For fleets seen from far away, such as on the battlefield.")]
        [SerializeField] WarpDetail far = new WarpDetail { threads = 18, filaments = 4, rings = 3, cracks = 6, segments = 24, grains = 40 };
        [Tooltip("The Dart's hull, front along +Z and top up, cut finely enough along Z to be drawn out.")]
        [SerializeField] Mesh hullMesh;
        [SerializeField] Material hull;
        [SerializeField] Material echo;
        [SerializeField] Material lens;
        [SerializeField] Material rift;
        [SerializeField] Material bow;
        [SerializeField] Material threads;
        [SerializeField] Material sparks;

        [Header("The light it throws")]
        [SerializeField] Color lightColor = new Color(0.72f, 0.86f, 1f);
        [SerializeField, Min(0f)] float lightAtJump = 9f;
        [SerializeField, Min(0f)] float lightRange = 7f;

        public WarpTiming Timing => new WarpTiming(gather, herald, hush, wake, cool);
        public float WaveSecondsPerLength => waveSecondsPerLength;
        public float LongestWave => longestWave;
        public float Shared => shared;
        public WarpShare OwnInSquadron => ownInSquadron;
        public int SharesFrom => sharesFrom;
        public WarpDetail Close => close;
        public WarpDetail Far => far;
        public Mesh HullMesh => hullMesh;
        public Material Hull => hull;
        public Material Echo => echo;
        public Material Lens => lens;
        public Material Rift => rift;
        public Material Bow => bow;
        public Material Threads => threads;
        public Material Sparks => sparks;
        public Color LightColor => lightColor;
        public float LightAtJump => lightAtJump;
        public float LightRange => lightRange;

        /// <summary>Whether everything needed to draw a warp is there.</summary>
        public bool Complete => hullMesh != null && hull != null && echo != null && lens != null && rift != null && bow != null
            && threads != null && sparks != null;
    }
}
