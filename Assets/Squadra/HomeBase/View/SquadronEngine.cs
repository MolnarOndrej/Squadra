using Squadra.HomeBase;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The burning engine of one of the Darts at the base: the flame of the close-up model and the light it throws on the
    /// tail and on the platform. Dark, it costs nothing.
    /// </summary>
    sealed class SquadronEngine
    {
        readonly Transform root;
        readonly EngineFlame flame;
        readonly EngineLight light;
        readonly DartLook look;
        readonly Color owner;
        bool burning;

        /// <param name="nozzle">The engine's place in the close-up model's space, in which the nose points along +X.</param>
        /// <param name="turn">From that space to the one with the nose along +Z and the top along +Y.</param>
        public SquadronEngine(Transform parent, DartLook look, Vector3 nozzle, Quaternion turn, Color owner, float seed)
        {
            this.look = look;
            this.owner = owner;
            root = new GameObject("Engine").transform;
            root.SetParent(parent, false);
            Transform body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localRotation = turn;
            Transform mount = new GameObject("Mount").transform;
            mount.SetParent(body, false);
            mount.localPosition = nozzle;
            flame = new EngineFlame(body, mount, look.EngineFlame, seed);
            light = new EngineLight(body, mount, look);
            light.Draw(owner, 0f, 0f, 0f);
        }

        /// <param name="time">In seconds; only the flicker follows it.</param>
        public void Draw(in SquadronDart dart, float time)
        {
            bool burns = dart.Shown && dart.Main > 0f;
            if (!burns && !burning) return;

            burning = burns;
            if (burns)
            {
                Matrix4x4 place = SquadronBatch.PlaceOf(dart);
                root.SetPositionAndRotation(place.GetPosition(), place.rotation);
            }

            // It swells and dies down with the push, where in a battle it opens at once.
            float strength = burns ? Mathf.Sqrt(dart.Main) : 0f;
            DartEngineLook burn = look.Engine(EngineState.Pushing);
            flame.Draw(burn.PlumeLength * strength, burn.PlumeWidth * Mathf.Sqrt(strength), burn.PlumeBrightness * strength, strength,
                burn.PlumeFlicker, owner.linear, 0f, 0f, false, 0f);
            light.Draw(owner, look.EngineLight * strength, look.EngineLightFlicker, time);
        }

        /// <summary>Destroys the flame's own mesh, which would outlive the scene.</summary>
        public void Destroy() => flame.Destroy();
    }
}
