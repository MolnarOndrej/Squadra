using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>How much of a warp is drawn for each Dart: a lot for a few seen from near, little for hundreds far away.</summary>
    [Serializable]
    public struct WarpDetail
    {
        [Tooltip("Threads of light that gather, in bundles of six.")]
        [Range(6, 180)] public int threads;
        [Tooltip("Filaments the line of light breaks into.")]
        [Range(1, 24)] public int filaments;
        [Tooltip("Rings left standing round the line; the last is the wide ripple.")]
        [Range(1, 12)] public int rings;
        [Tooltip("Cracks that run out of the hole it goes through, in threes.")]
        [Range(0, 60)] public int cracks;
        [Tooltip("How many pieces each of these is bent from.")]
        [Range(8, 96)] public int segments;
        [Tooltip("Grains of dust its echo crumbles to.")]
        [Range(0, 600)] public int grains;
    }
}
