using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Something about a place that answers when the player chooses it, whether it can be entered or not, such as a builder
    /// drone that looks up from its work. A place's model carries its answers as components.
    /// </summary>
    public interface IPlaceAnswer
    {
        /// <param name="eye">Where the player looks from, in the scene.</param>
        void Answer(Vector3 eye);
    }
}
