using Squadra.Visuals;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice selects an engine look directly for the drill and the surrounding traffic.
    /// A model following a planned trip takes its thrust through IFlightControl instead.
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
