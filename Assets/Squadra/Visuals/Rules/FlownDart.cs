using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>A Dart that flies in a flight, off its orbit: where it sits in the flight, and its own pilot.</summary>
    public sealed class FlownDart
    {
        // How quickly it closes up to its seat, and how quickly it starts to.
        const float Closing = 0.8f;
        const float ClosingPush = 3f;

        // One that has fallen behind a fast flight flies no faster than this, and catches up when the flight slows down.
        const float Fastest = 2.7f;
        const float SlowestClosing = 0.35f;

        // It moves over at a slight angle, so no faster than this share of its speed, but never slower than that.
        const float Slant = 0.32f;
        const float SlowestAside = 0.25f;

        /// <summary>Its own small way of keeping its place, so that a flight breathes.</summary>
        const float Drift = 0.025f;

        public int Id;
        public DartPilot Pilot;

        /// <summary>Beyond the world, which hides it. It changes over only outside the world's outline.</summary>
        public bool Beyond;

        /// <summary>True once its fleet has arrived. Until then nothing can happen to it.</summary>
        public bool Here;

        /// <summary>What its drive and its thrusters do.</summary>
        public DartThrust Thrust => new DartThrust(Pilot.Thrust.Lift, Pilot.Thrust.Roll, 0f, MathF.Max(drive, Pilot.Burn));

        /// <summary>A push away from others too close to it.</summary>
        public Vector2 Push;

        /// <summary>The flight it is in, or null.</summary>
        public DartFlight Flight { get; internal set; }

        /// <summary>Its number in the flight, from the front.</summary>
        public int Seat { get; internal set; }

        // Where it is in the flight by now, on its way to its seat.
        internal float Back;
        internal float Aside;
        internal float BackSpeed;
        internal float AsideSpeed;

        float drive;

        /// <summary>It is over the world, but on the wrong side of it. That is to pass before it takes a place in the orbit.</summary>
        internal bool Astray { get; private set; }

        /// <summary>True while it is where it belongs.</summary>
        public bool Settled { get; private set; }

        /// <summary>Has it fly in no flight any more. The rest close up.</summary>
        public void Leave() => Flight?.Leave(this);

        internal void Clear()
        {
            Flight = null;
            Push = default;
            Settled = false;
        }

        // Closes up to its seat and flies on with the flight.
        internal void Fly(DartFlight flight, bool mirrored, float clear, float seconds)
        {
            Vector2 seat = FlightSeats.Place(Seat, mirrored);
            float time = flight.Clock + 1.7f * Id;
            float squeeze = 1f - 0.18f * MathF.Min(1f, MathF.Abs(flight.Bend));
            float line = flight.Task == FlightTask.Fights ? flight.Line : 0f;
            Ease(ref Back, ref BackSpeed, seat.X + Drift * MathF.Sin(2.1f * time),
                Math.Clamp(Fastest - flight.Speed, SlowestClosing, Closing), seconds);
            Ease(ref Aside, ref AsideSpeed, line + seat.Y * squeeze + Drift * MathF.Sin(1.6f * time + 1f),
                MathF.Max(SlowestAside, Slant * flight.Speed), seconds);
            flight.Slot(Back, Aside, BackSpeed, AsideSpeed, out Vector2 place, out Vector2 velocity, out float turn, out float soon, out bool beyond);
            drive += (flight.Drive - drive) * (1f - MathF.Exp(-7f * seconds));
            Pilot.Follow(place, velocity, turn, soon, Push, seconds);
            if (Pilot.Position.LengthSquared() > clear * clear) Beyond = beyond;
            Astray = Beyond != beyond;
            Settled = Vector2.DistanceSquared(Pilot.Position, place) < 0.01f && MathF.Abs(seat.X - Back) < 0.1f;
        }

        static void Ease(ref float at, ref float speed, float to, float most, float seconds)
        {
            float wanted = Math.Clamp(3f * (to - at), -most, most);
            speed += Math.Clamp(wanted - speed, -ClosingPush * seconds, ClosingPush * seconds);
            at += speed * seconds;
        }
    }
}
