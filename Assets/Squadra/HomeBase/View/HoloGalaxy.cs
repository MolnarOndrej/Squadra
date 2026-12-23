using System.Collections.Generic;
using Squadra.Campaign;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The hologram of a galaxy above Command, turning slowly, and faster and brighter while Command is highlighted. The
    /// campaign's worlds lie along one of its arms, from its rim toward its heart, so the way the player has come and
    /// where it goes on can be seen from the base.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class HoloGalaxy : MonoBehaviour, IPlaceLoop
    {
        static readonly int TurnId = Shader.PropertyToID("_Turn");
        static readonly int BoostId = Shader.PropertyToID("_Boost");
        static readonly int WorldsId = Shader.PropertyToID("_Worlds");
        static readonly int WorldCountId = Shader.PropertyToID("_WorldCount");
        static readonly int WindingId = Shader.PropertyToID("_Winding");

        // As in HoloGalaxy.shader.
        const int MostWorlds = 16;

        [Tooltip("Degrees it turns a second, at rest and highlighted.")]
        [SerializeField] float turnSpeed = 3f;
        [SerializeField] float turnSpeedHighlighted = 22f;
        [Min(0f)]
        [SerializeField] float brightness = 0.85f;
        [Min(0f)]
        [SerializeField] float brightnessHighlighted = 1.7f;

        [Tooltip("How far from its middle the campaign's first and last world lie, as a share of its size.")]
        [SerializeField] Vector2 worldsReach = new Vector2(0.80f, 0.30f);

        readonly Vector4[] worlds = new Vector4[MostWorlds];
        Renderer disc;
        MaterialPropertyBlock block;
        float turned;
        float level;

        public void SetHighlight(float highlight)
        {
            level = highlight;
        }

        /// <summary>Shows the campaign's worlds, in their order. The first one that can be played but isn't won is the next.</summary>
        public void ShowWorlds(IReadOnlyList<MissionState> states)
        {
            int count = Mathf.Min(states.Count, MostWorlds);
            float winding = disc.sharedMaterial.GetFloat(WindingId);
            bool next = false;
            for (int i = 0; i < count; i++)
            {
                float reach = Mathf.Lerp(worldsReach.x, worldsReach.y, count > 1 ? (float)i / (count - 1) : 0f);
                float angle = -Mathf.Log(reach) * winding;
                float state = 0f;
                if (states[i] == MissionState.Completed)
                {
                    state = 2f;
                }
                else if (states[i] == MissionState.Available && !next)
                {
                    state = 1f;
                    next = true;
                }

                worlds[i] = new Vector4(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach, state);
            }

            block.SetVectorArray(WorldsId, worlds);
            block.SetInteger(WorldCountId, count);
        }

        void Awake()
        {
            disc = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
        }

        void Update()
        {
            turned = Mathf.Repeat(turned + Mathf.Lerp(turnSpeed, turnSpeedHighlighted, level) * Mathf.Deg2Rad * Time.unscaledDeltaTime,
                2f * Mathf.PI);
            block.SetFloat(TurnId, turned);
            block.SetFloat(BoostId, Mathf.Lerp(brightness, brightnessHighlighted, level));
            disc.SetPropertyBlock(block);
        }
    }
}
