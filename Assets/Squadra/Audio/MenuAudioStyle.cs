using UnityEngine;

namespace Squadra
{
    [CreateAssetMenu(menuName = "Squadra/Menu Audio Style", fileName = "MenuAudioStyle")]
    public sealed class MenuAudioStyle : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] float volume = 0.6f;
        [Tooltip("Hover level as a fraction of the other cues, so sweeping across buttons stays quiet.")]
        [SerializeField, Range(0f, 1f)] float hoverLevel = 0.5f;
        [SerializeField] AudioClip sliderTick;

        public float Volume => volume;
        public float HoverLevel => hoverLevel;
        public AudioClip SliderTick => sliderTick;
    }
}
