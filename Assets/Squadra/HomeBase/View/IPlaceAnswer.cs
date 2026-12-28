using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Something about a place that answers when the player chooses it, whether it can be entered or not, such as a builder
    /// drone that looks up from its work. A place's model carries its answers as components, and lets one end before it asks for
    /// another (<see cref="Squadra.HomeBase.AnswerRest"/>).
    /// </summary>
    public interface IPlaceAnswer
    {
        /// <summary>How long its answer takes if it is asked for now.</summary>
        float AnswerSeconds { get; }

        /// <summary>Answers. What the highlight has set off already isn't started over by it.</summary>
        /// <param name="eye">Where the player looks from, in the scene.</param>
        void Answer(Vector3 eye);
    }
}
