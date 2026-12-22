using Squadra.Visuals;

namespace Squadra
{
    /// <summary>
    /// A model whose engine shows what it is doing with its speed, such as a Dart: pushing, cruising,
    /// holding still or braking, easing from one to the next as its look does. <see cref="DartMotion"/>
    /// gives the state from the model's motion.
    /// </summary>
    public interface IEngineControl
    {
        /// <summary>The engine state the model shows, or eases toward.</summary>
        EngineState Engine { get; set; }

        /// <summary>
        /// Whether the engine's flame lights the model's own tail and what it passes. Off at first: a scene turns it on
        /// for the one or two models it looks at.
        /// </summary>
        bool EngineCastsLight { get; set; }
    }
}
