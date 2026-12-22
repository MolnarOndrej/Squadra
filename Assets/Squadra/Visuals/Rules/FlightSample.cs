using System.Numerics;

namespace Squadra.Visuals
{
    public readonly struct FlightSample
    {
        public readonly FlightState State;
        public readonly FlightPhase Phase;
        public readonly Vector2 Acceleration;
        public readonly DartThrust Thrust;
        public readonly double Heat;

        public FlightSample WithThrust(DartThrust thrust) => new FlightSample(State, Phase, Acceleration, thrust, Heat);

        internal FlightSample(FlightState state, FlightPhase phase = FlightPhase.Hold,
            Vector2 acceleration = default, DartThrust thrust = default, double heat = 0)
        {
            State = state;
            Phase = phase;
            Acceleration = acceleration;
            Thrust = thrust;
            Heat = heat;
        }
    }
}
