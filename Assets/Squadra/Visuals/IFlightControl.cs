using Squadra.Visuals;

namespace Squadra
{
    /// <summary>A model that can show sampled flight or fire its thrusters on the bench.</summary>
    public interface IFlightControl
    {
        FlightSettings Settings { get; }
        float HeatSeconds { get; }
        DartThrust Thrust { get; }
        void ShowThrust(DartThrust thrust, float heat);
    }
}
