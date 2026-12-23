using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>How the base's places are lit at rest and highlighted, tuned on the base's screen in the scene.</summary>
    [Serializable]
    public sealed class PlaceSiteStyle
    {
        [Tooltip("Seconds the highlight takes to come up on a place, and to go out.")]
        [Min(0.01f)] public float fadeSeconds = 0.22f;

        [Header("The place's light")]
        [Min(0f)] public float openLight = 7f;
        [Min(0f)] public float openLightHighlighted = 20f;
        [Tooltip("A building site's light is white, not the place's color.")]
        [ColorUsage(false)] public Color siteLightColor = new Color(1f, 0.86f, 0.68f);
        [Min(0f)] public float siteLight = 1.5f;
        [Min(0f)] public float siteLightHighlighted = 14f;

        [Header("Lamps on the model: how brightly they glow, and how much light they throw round them")]
        [Min(0f)] public float accentGlow = 2.2f;
        [Min(0f)] public float accentGlowHighlighted = 5f;
        [Min(0f)] public float accentLight = 1.4f;
        [Min(0f)] public float accentLightHighlighted = 3f;
        [Min(0f)] public float lampGlow = 1.9f;
        [Min(0f)] public float lampGlowHighlighted = 3.6f;
        [Min(0f)] public float lampLight = 2.3f;
        [Min(0f)] public float lampLightHighlighted = 4.2f;

        [Header("A building site's plan: the hologram of the building to come")]
        [ColorUsage(false)] public Color planColor = new Color(0.45f, 0.8f, 1f);
        [Tooltip("How far it takes on the place's color while highlighted.")]
        [Range(0f, 1f)] public float planOwnColor = 0.8f;
        [Min(0f)] public float planGlow = 0.95f;
        [Min(0f)] public float planGlowHighlighted = 1.6f;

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
