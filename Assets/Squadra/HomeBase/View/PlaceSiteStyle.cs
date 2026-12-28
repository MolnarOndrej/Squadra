using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// How the base's places are lit at rest and highlighted, and what they are drawn with, shared by every scene that shows
    /// them (<c>HomeBase/PlaceSiteStyle.asset</c>).
    /// </summary>
    public sealed class PlaceSiteStyle : ScriptableObject
    {
        [Tooltip("Seconds the highlight takes to come up on a place, and to go out.")]
        [Min(0.01f)] public float fadeSeconds = 0.22f;
        [Tooltip("Seconds a place rests after it has answered a click, before it answers another.")]
        [Min(0f)] public float answerRest = 2f;

        [Header("The place's light")]
        [Min(0f)] public float openLight = 7f;
        [Min(0f)] public float openLightHighlighted = 20f;
        [Tooltip("A building site's light is white, not the place's color.")]
        [ColorUsage(false)] public Color siteLightColor = new Color(1f, 0.86f, 0.68f);
        [Min(0f)] public float siteLight = 0.6f;
        [Min(0f)] public float siteLightHighlighted = 7f;

        [Header("Lamps on the model: how brightly they glow, and how much light they throw round them")]
        [Min(0f)] public float accentGlow = 2.2f;
        [Min(0f)] public float accentGlowHighlighted = 5f;
        [Min(0f)] public float accentLight = 1.4f;
        [Min(0f)] public float accentLightHighlighted = 3f;
        [Min(0f)] public float lampGlow = 1.9f;
        [Min(0f)] public float lampGlowHighlighted = 3.6f;
        [Min(0f)] public float lampLight = 1.2f;
        [Min(0f)] public float lampLightHighlighted = 2.8f;

        [Header("A building site's plan: the hologram of the building to come")]
        [ColorUsage(false)] public Color planColor = new Color(0.8f, 0.87f, 0.95f);
        [Tooltip("How far it takes on the place's color, at rest and highlighted.")]
        [Range(0f, 1f)] public float planOwnColorAtRest = 0.55f;
        [Range(0f, 1f)] public float planOwnColor = 0.8f;
        [Min(0f)] public float planGlow = 0.8f;
        [Min(0f)] public float planGlowHighlighted = 1.6f;
        [Tooltip("The luminance every highlighted plan is brought toward, so that a white one does not burn out beside a violet one.")]
        [Range(0.05f, 1f)] public float planLuminance = 0.45f;

        [Header("Materials and models")]
        [Tooltip("On the models: the plan's faces, and its edges.")]
        public Material plan;
        public Material planEdge;
        [Tooltip("The drone that puts building sites together.")]
        public BuilderDrone builder;
        public Material outlineMask;
        public Material outlineLine;
    }
}
