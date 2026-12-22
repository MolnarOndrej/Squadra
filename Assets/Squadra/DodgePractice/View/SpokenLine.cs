using UnityEngine;

namespace Squadra
{
    /// <summary>One spoken line: its words, as they are shown on screen, and its recording.</summary>
    [System.Serializable]
    public sealed class SpokenLine
    {
        [Tooltip("The words, as they are shown on screen.")]
        [SerializeField] string words = string.Empty;
        [Tooltip("The recording. Without one the words are only shown.")]
        [SerializeField] AudioClip recording;

        public string Words => words;
        public AudioClip Recording => recording;
    }
}
