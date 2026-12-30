using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// What one warp has of each part of the look. A Dart alone has all of it. In a squadron the great gestures belong to the
    /// whole formation, once, and each Dart keeps little of them for itself, or they would add up to a tangle.
    /// </summary>
    [Serializable]
    public struct WarpShare
    {
        [Tooltip("The bow wave.")]
        [SerializeField, Range(0f, 1f)] float bow;
        [Tooltip("The threads of light that gather.")]
        [SerializeField, Range(0f, 1f)] float threads;
        [Tooltip("What its passage leaves: the hole with its lip and tears, the filaments and the dust.")]
        [SerializeField, Range(0f, 1f)] float trail;
        [Tooltip("The flash, the bent space and the wide ripple.")]
        [SerializeField, Range(0f, 1f)] float flash;

        public WarpShare(float bow, float threads, float trail, float flash)
        {
            this.bow = bow;
            this.threads = threads;
            this.trail = trail;
            this.flash = flash;
        }

        public float Bow => bow;
        public float Threads => threads;
        public float Trail => trail;
        public float Flash => flash;

        /// <summary>All of it, for a Dart that warps alone.</summary>
        public static WarpShare Alone => new WarpShare(1f, 1f, 1f, 1f);

        /// <summary>What the foremost Dart of a squadron has: the one whole passage, which those that follow only echo.</summary>
        public static WarpShare Leader => new WarpShare(0f, 0f, 1f, 0.3f);

        /// <summary>What a whole squadron has together.</summary>
        public static WarpShare Squadron => new WarpShare(1f, 1f, 0f, 0.7f);
    }
}
