using UnityEngine;

namespace Squadra
{
    [CreateAssetMenu(menuName = "Squadra/Menu Audio Style", fileName = "MenuAudioStyle")]
    public sealed class MenuAudioStyle : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] float volume = 0.6f;
        [Tooltip("Hover level as a fraction of click level, so sweeping across controls stays quiet.")]
        [SerializeField, Range(0f, 1f)] float hoverLevel = 0.5f;
        [Tooltip("Dialog opening level as a fraction of click level.")]
        [SerializeField, Range(0f, 1f)] float dialogOpenLevel = 0.75f;
        [SerializeField] AudioClip dialogOpen;
        [SerializeField] AudioClip sliderTick;

        public float Volume => volume;
        public float HoverLevel => hoverLevel;
        public float DialogOpenLevel => dialogOpenLevel;
        public AudioClip DialogOpen => dialogOpen;
        public AudioClip SliderTick => sliderTick;
    }
}
