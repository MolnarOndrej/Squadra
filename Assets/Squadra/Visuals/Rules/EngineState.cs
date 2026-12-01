namespace Squadra.Visuals
{
    /// <summary>What a Dart's engine shows: what the Dart is doing with its speed.</summary>
    public enum EngineState
    {
        /// <summary>Speeding up: a long, bright plume.</summary>
        Pushing,

        /// <summary>Flying at a steady speed: a medium, steady plume.</summary>
        Cruising,

        /// <summary>Stopped: a short, dim glow.</summary>
        HoldingStill,

        /// <summary>Slowing down: the main plume cut and the retro jets firing forward.</summary>
        Braking,
    }
}
