using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The light a Dart's close-up model casts from its engine's flame, on its own tail and on what it passes: a point
    /// light standing in the flame a little behind the nozzle, in a paler shade of the owner's color, as bright as the
    /// flame burns and flickering with it. Only for a model that is asked to cast it, as a scene can afford few lights.
    /// </summary>
    public sealed class EngineLight
    {
        // How far the owner's color is paled, toward the flame's white-hot core.
        const float Paled = 0.35f;

        // How often the light flickers, in slow turns a second.
        const float FlickerRate = 9f;

        readonly Light light;

        /// <summary>The light behind <paramref name="nozzle"/>, the engine's mount point, turning with <paramref name="body"/>.</summary>
        public EngineLight(Transform body, Transform nozzle, DartLook look)
        {
            light = new GameObject("Engine Light") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
            light.transform.SetParent(body, false);
            light.transform.position = nozzle.position - nozzle.right * (look.EngineLightBack * body.lossyScale.x);
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.range = look.EngineLightReach * body.lossyScale.x;
        }

        /// <summary>Lights at <paramref name="brightness"/>, flickering by a share of it at <paramref name="time"/>.</summary>
        public void Draw(Color owner, float brightness, float flicker, float time)
        {
            bool shown = brightness > 0.001f;
            if (light.enabled != shown) light.enabled = shown;
            if (!shown) return;

            light.color = Color.Lerp(owner, Color.white, Paled);
            light.intensity = brightness * (1f + flicker * (Mathf.PerlinNoise(time * FlickerRate, 0.37f) * 2f - 1f));
        }

        public void Destroy()
        {
            if (light == null) return;
            if (Application.isPlaying) Object.Destroy(light.gameObject);
            else Object.DestroyImmediate(light.gameObject);
        }
    }
}
