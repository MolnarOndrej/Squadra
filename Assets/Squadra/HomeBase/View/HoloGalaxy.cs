using System.Collections.Generic;
using Squadra.Campaign;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The hologram of a galaxy above Command, turning slowly. As Command is highlighted or chosen it gathers way and
    /// brightens for a moment, and then settles a little brighter and faster than at rest. As the base wakes it is what
    /// lights up first, thrown up by its beam, and the title of its place comes up with it. The campaign's worlds lie along one of its arms, from its rim toward its heart, so the way the player has come and
    /// where it goes on can be seen from the base.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class HoloGalaxy : MonoBehaviour, IPlaceLoop, IPlaceAnswer
    {
        static readonly int TurnId = Shader.PropertyToID("_Turn");
        static readonly int BoostId = Shader.PropertyToID("_Boost");
        static readonly int WorldsId = Shader.PropertyToID("_Worlds");
        static readonly int WorldCountId = Shader.PropertyToID("_WorldCount");
        static readonly int WindingId = Shader.PropertyToID("_Winding");

        // As in HoloGalaxy.shader.
        const int MostWorlds = 16;

        // As the base wakes: when the beam starts up and when it is there, and the same for the disc, which grows from a
        // small one and slows as it spreads.
        const float BeamFrom = 0.6f;
        const float BeamUntil = 0.85f;
        const float DiscFrom = 0.75f;
        const float DiscUntil = 1.6f;
        const float SmallDisc = 0.15f;

        [Tooltip("Degrees it turns a second: at rest, as it is highlighted, and settled after that.")]
        [SerializeField] float turnSpeed = 3f;
        [SerializeField] float turnSpeedHighlighted = 22f;
        [SerializeField] float turnSpeedSettled = 7f;
        [Tooltip("At rest, as it is highlighted, and settled after that.")]
        [Min(0f)]
        [SerializeField] float brightness = 0.85f;
        [Min(0f)]
        [SerializeField] float brightnessHighlighted = 1.7f;
        [Min(0f)]
        [SerializeField] float brightnessSettled = 1.25f;
        [Tooltip("Seconds it takes to settle.")]
        [Min(0.1f)]
        [SerializeField] float settleSeconds = 2.5f;

        [Tooltip("The beam that throws it up, and grows up to it before it unfolds.")]
        [SerializeField] LightBeam beam;

        [Tooltip("How far from its middle the campaign's first and last world lie, as a share of its size.")]
        [SerializeField] Vector2 worldsReach = new Vector2(0.80f, 0.30f);

        readonly Vector4[] worlds = new Vector4[MostWorlds];
        Renderer disc;
        MaterialPropertyBlock block;
        float turned;
        float level;
        float surge;
        Vector3 size;
        float grown;

        public void SetHighlight(float highlight)
        {
            if (level <= 0f && highlight > 0f) surge = 1f;
            level = highlight;
        }

        public float AnswerSeconds => surge > 0f ? surge * settleSeconds : settleSeconds;

        // Highlighted a moment ago it is still settling, and goes on with that.
        public void Answer(Vector3 eye)
        {
            if (surge <= 0f) surge = 1f;
        }

        /// <summary>Shows the campaign's worlds, in their order.</summary>
        /// <param name="next">The one the player goes to next, or -1.</param>
        public void ShowWorlds(IReadOnlyList<MissionState> states, int next)
        {
            int count = Mathf.Min(states.Count, MostWorlds);
            float winding = disc.sharedMaterial.GetFloat(WindingId);
            for (int i = 0; i < count; i++)
            {
                float reach = Mathf.Lerp(worldsReach.x, worldsReach.y, count > 1 ? (float)i / (count - 1) : 0f);
                float angle = -Mathf.Log(reach) * winding;
                float state = states[i] == MissionState.Completed ? 2f : i == next ? 1f : 0f;
                worlds[i] = new Vector4(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach, state);
            }

            block.SetVectorArray(WorldsId, worlds);
            block.SetInteger(WorldCountId, count);
        }

        void Awake()
        {
            disc = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            size = transform.localScale;
            Unfold();
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime;
            if (grown < 1f || BaseWaking.Seconds < DiscUntil) Unfold();
            // The surge it has as Command is highlighted waits for the disc.
            if (grown > 0f) surge = Mathf.Max(surge - step / settleSeconds, 0f);
            float eased = Mathf.SmoothStep(0f, 1f, surge);
            float speed = Mathf.Lerp(turnSpeed, Mathf.Lerp(turnSpeedSettled, turnSpeedHighlighted, eased), level);
            turned = Mathf.Repeat(turned + speed * Mathf.Deg2Rad * step, 2f * Mathf.PI);
            block.SetFloat(TurnId, turned);
            float bright = Mathf.Lerp(brightness, Mathf.Lerp(brightnessSettled, brightnessHighlighted, eased), level);
            block.SetFloat(BoostId, bright * Mathf.Clamp01(grown * 8f));
            disc.SetPropertyBlock(block);
        }

        void Unfold()
        {
            if (beam != null) beam.Rise(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BeamFrom, BeamUntil, BaseWaking.Seconds)));
            grown = Mathf.InverseLerp(DiscFrom, DiscUntil, BaseWaking.Seconds);
            float left = 1f - grown;
            transform.localScale = size * Mathf.Lerp(1f, SmallDisc, left * left * left);
            disc.enabled = grown > 0f;
        }
    }
}
