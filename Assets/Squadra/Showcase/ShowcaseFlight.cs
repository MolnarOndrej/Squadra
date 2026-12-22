using System;
using Squadra.DodgePractice;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Serialization;
using Vector2 = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>Two mirrored trips and the four moves from Dodge Practice.</summary>
    [Serializable]
    public sealed class ShowcaseFlight
    {
        [Tooltip("One quarter of the distance across the stage, in model lengths.")]
        [FormerlySerializedAs("turnRadius"), Min(0.01f)]
        [SerializeField] float quarterDistance = 0.22f;

        [Tooltip("Nominal travel speed, in model lengths per second, before allowing for the turns.")]
        [FormerlySerializedAs("cruiseSpeed"), Min(0.01f)]
        [SerializeField] float travelSpeed = 0.45f;

        [Min(0f)]
        [SerializeField] float holdSeconds = 1.5f;

        readonly DartTrip[] legs = new DartTrip[2];
        readonly DodgeTuning drill = new DodgeTuning();
        readonly DodgeManoeuvre[] moves =
        {
            DodgeManoeuvre.RollLeft, DodgeManoeuvre.RollRight, DodgeManoeuvre.Lift, DodgeManoeuvre.Lower,
        };
        double heatSeconds;

        // A 90-degree roll peaks at 180 degrees per second, close to the arrival pitch.
        // Leave time to see the level Dart and each full pose before moving again.
        const double TravelSeconds = 0.75;
        const double PauseSeconds = 0.3;
        const double MoveSeconds = 2 * (PauseSeconds + TravelSeconds);

        public float Reach => 2 * quarterDistance;
        public double Period => 2 * (holdSeconds + legs[0].Duration + moves.Length * MoveSeconds);

        public void Plan(IFlightControl model)
        {
            FlightSettings settings = model.Settings;
            heatSeconds = model.HeatSeconds;
            double seconds = 2 * Reach / travelSpeed + 2 * settings.TurnSeconds + settings.FlipSeconds
                + settings.ArrivalSeconds + 2 * settings.BurnSeconds;
            for (int i = 0; i < 2; i++)
            {
                int sign = i == 0 ? 1 : -1;
                double heading = i == 0 ? 0 : Math.PI;
                var start = new FlightState(new Vector2(-sign * Reach, 0), Math.PI - heading);
                var end = new FlightState(new Vector2(sign * Reach, 0), heading);
                legs[i] = new DartTrip(start, end, seconds, settings, heatSeconds: heatSeconds);
            }
        }

        public FlightSample Sample(double time, out float heat, out DartPose pose)
        {
            double half = Period / 2;
            double t = (time + Period - holdSeconds) % Period;
            int index = t < half ? 0 : 1;
            if (index != 0) t -= half;
            DartTrip leg = legs[index];
            FlightSample sample = leg.Sample(t);
            double sinceBrake = t - leg.FaceAt;
            if (t < leg.BurnAt) sinceBrake += half;
            heat = leg.IsHop ? 0f : t >= leg.BurnAt ? (float)sample.Heat
                : (float)Math.Max(0, 1 - sinceBrake / heatSeconds);

            double elapsed = t - leg.Duration;
            pose = DartPose.Neutral;
            if (elapsed >= 0 && elapsed < moves.Length * MoveSeconds)
            {
                int move = (int)(elapsed / MoveSeconds);
                // Dodge Practice starts at full speed on a press. Here both legs ease out of rest.
                double timeInMove = elapsed - move * MoveSeconds;
                double travel = Math.Min(timeInMove - PauseSeconds, MoveSeconds - timeInMove);
                float amount = Mathf.SmoothStep(0f, 1f, (float)(travel / TravelSeconds));
                pose = drill.PoseOf(moves[move], amount);
            }
            return sample;
        }
    }
}
