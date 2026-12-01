using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// How a Dart's engine looks in one engine state, part of its <see cref="DartLook"/>: the main plume, the
    /// glow inside the nozzle, the retro jets beside the nose and the side thrusters' puffs. A Dart eases from
    /// one state's values to the next, so every value here blends smoothly.
    /// </summary>
    [Serializable]
    public sealed class DartEngineLook
    {
        [Tooltip("How far the main plume reaches behind its root inside the nozzle, in Dart lengths; 0 cuts it.")]
        [Min(0f)]
        [SerializeField] float plumeLength;

        [Tooltip("How wide the main plume is, as a share of its width at full thrust.")]
        [Min(0f)]
        [SerializeField] float plumeWidth = 1f;

        [Tooltip("How bright the main plume burns; above 1 the game's bloom catches it.")]
        [Min(0f)]
        [SerializeField] float plumeBrightness;

        [Tooltip("How much the main plume flickers, from 0, steady, to 1.")]
        [Range(0f, 1f)]
        [SerializeField] float plumeFlicker;

        [Tooltip("How much the plume and the nozzle's glow pulse, slowly dimming and brightening, from 0 to 1.")]
        [Range(0f, 1f)]
        [SerializeField] float pulse;

        [Tooltip("How bright the glow inside the main nozzle is, as a share of the engine glow material's own.")]
        [Min(0f)]
        [SerializeField] float nozzleGlow;

        [Tooltip("How far each retro jet's flame reaches ahead of the nose, in Dart lengths; 0 when they do not fire.")]
        [Min(0f)]
        [SerializeField] float retroLength;

        [Tooltip("How bright the retro jets' flames and nozzles burn.")]
        [Min(0f)]
        [SerializeField] float retroBrightness;

        [Tooltip("How strongly the side thrusters puff now and then, from 0, never, to 1.")]
        [Range(0f, 1f)]
        [SerializeField] float puffs;

        public DartEngineLook()
        {
        }

        public DartEngineLook(float plumeLength, float plumeWidth, float plumeBrightness, float plumeFlicker,
            float pulse, float nozzleGlow, float retroLength, float retroBrightness, float puffs)
        {
            this.plumeLength = plumeLength;
            this.plumeWidth = plumeWidth;
            this.plumeBrightness = plumeBrightness;
            this.plumeFlicker = plumeFlicker;
            this.pulse = pulse;
            this.nozzleGlow = nozzleGlow;
            this.retroLength = retroLength;
            this.retroBrightness = retroBrightness;
            this.puffs = puffs;
        }

        public float PlumeLength => plumeLength;

        public float PlumeWidth => plumeWidth;

        public float PlumeBrightness => plumeBrightness;

        public float PlumeFlicker => plumeFlicker;

        public float Pulse => pulse;

        public float NozzleGlow => nozzleGlow;

        public float RetroLength => retroLength;

        public float RetroBrightness => retroBrightness;

        public float Puffs => puffs;
    }
}
