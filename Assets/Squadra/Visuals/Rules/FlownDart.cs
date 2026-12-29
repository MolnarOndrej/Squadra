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

        // It flies on all the while: never slower than this share of the flight's speed, and never faster than it can.
        // Only if there is no choice it closes up so slowly instead.
        const float SlowestShare = 0.55f;
        const float LeastClosing = 0.05f;

        // It moves over at a slight angle, so no faster than this share of its speed, but never slower than that.
        const float Slant = 0.32f;
        const float SlowestAside = 0.25f;

        // How quickly it makes up for being off its place, roughly, for telling where it is going to be.
        const float Regains = 2f;
        const float Loose = 0.16f;

        // The same for its nose, which lags behind a bend that begins or ends.
        const float Rights = 5f;

        /// <summary>Its own small way of keeping its place, so that a flight breathes.</summary>
        const float Drift = 0.025f;

        public int Id;
        public DartPilot Pilot;

        /// <summary>Beyond the world, which hides it. It changes over only outside the world's outline.</summary>
        public bool Beyond;

        /// <summary>True once its fleet has arrived. Until then nothing can happen to it.</summary>
        public bool Here;

        /// <summary>What its drive and its thrusters do.</summary>
        public DartThrust Thrust => Pilot.Thrusting(MathF.Max(drive, Pilot.Burn));

        /// <summary>A push away from others too close to it.</summary>
        public Vector2 Push;

        /// <summary>The flight it is in, or null.</summary>
        public DartFlight Flight { get; internal set; }

        /// <summary>Its number in the flight, from the front.</summary>
        public int Seat { get; internal set; }

        // Whether it may be about to fire at one who is to fall, and whether it may be to fall itself. Neither is sure, but
        // without them there is no need to look.
        internal bool Aims, Marked;

        // From when on it may fire a killing shot again.
        internal float Loaded;

        // Where it is in the flight by now, on its way to its seat.
        internal float Back;
        internal float Aside;
        internal float BackSpeed;
        internal float AsideSpeed;

        float drive;
        float stretch = 1f; // how much longer its own way is than the flight's, on the outside or the inside of a bend
        Vector2 off;        // how far it is from where it is to be

        /// <summary>It is over the world, but on the wrong side of it. That is to pass before it takes a place in the orbit.</summary>
        internal bool Astray { get; private set; }

        /// <summary>It keeps to its way so closely that it can be told where it is going to be.</summary>
        internal bool Steady => off.LengthSquared() < Loose * Loose;

        /// <summary>
        /// Where it is going to be in a moment, and the way it faces there. The flight's way is known, so this is good for
        /// a third of a second.
        /// </summary>
        internal void Soon(float seconds, out Vector2 place, out Vector2 nose)
        {
            Vector2 seat = Flight.Place(this);
            Flight.Soon(Eased(Back, BackSpeed, seat.X, seconds), Eased(Aside, AsideSpeed, seat.Y, seconds), seconds, out place, out nose);
            place = Regained(place, seconds);
            // Its nose is off the way of the flight where it flies now, and rights itself.
            Flight.Soon(Back, Aside, 0f, out _, out Vector2 way);
            Vector2 now = Pilot.Nose;
            float turned = MathF.Atan2(way.X * now.Y - way.Y * now.X, Vector2.Dot(way, now));
            float still = turned * MathF.Max(0f, 1f - Rights * seconds), sin = MathF.Sin(still), cos = MathF.Cos(still);
            nose = new Vector2(cos * nose.X - sin * nose.Y, sin * nose.X + cos * nose.Y);
        }

        /// <summary>The same without the way it faces, which takes most of the time.</summary>
        internal Vector2 Soon(float seconds)
        {
            Vector2 seat = Flight.Place(this);
            return Regained(Flight.Soon(Eased(Back, BackSpeed, seat.X, seconds), Eased(Aside, AsideSpeed, seat.Y, seconds), seconds), seconds);
        }

        // Where it is going to be, seeing how far it still is from its place in the flight now.
        Vector2 Regained(Vector2 place, float seconds)
        {
            place += off * MathF.Max(0f, 1f - Regains * seconds);
            if (Steady) return place;
            // One that has fallen far behind goes on as it flies for that long.
            return Vector2.Lerp(place, Pilot.Position + seconds * Pilot.Velocity, MathF.Min(1f, off.Length() / Loose - 1f));
        }

        /// <summary>The same for a shot that follows it, seen from its world. False if it flies in no flight any more.</summary>
        public bool WillBe(float seconds, out Vector2 place)
        {
            place = Pilot.Position;
            if (Flight == null) return false;
            place = Soon(seconds);
            return true;
        }

        /// <summary>Has it fly in no flight any more. The rest close up.</summary>
        public void Leave() => Flight?.Leave(this);

        internal void Clear()
        {
            Flight = null;
            Push = default;
            off = default;
            stretch = 1f;
        }

        // One that begins to fly here may have shown another one before. Those who only change flights keep their engines running.
        internal void Starts()
        {
            drive = Pilot.Burn;
            Loaded = 0f;
        }

        // Closes up to its seat and flies on with the flight.
        internal void Fly(DartFlight flight, float clear, float seconds)
        {
            Vector2 seat = flight.Place(this);
            float time = flight.Clock + 1.7f * Id;
            float back = seat.X + Drift * MathF.Sin(2.1f * time);
            float closes = back > Back ? flight.Speed * (1f - SlowestShare / stretch) : DartPilot.TopSpeed / stretch - flight.Speed;
            Ease(ref Back, ref BackSpeed, back, Math.Clamp(closes, LeastClosing, Closing), seconds);
            Ease(ref Aside, ref AsideSpeed, seat.Y + Drift * MathF.Sin(1.6f * time + 1f),
                MathF.Max(SlowestAside, Slant * flight.Speed), seconds);
            flight.Slot(Back, Aside, BackSpeed, AsideSpeed, out Vector2 place, out Vector2 velocity, out float turn, out float soon, out bool beyond);
            float pace = flight.Speed - BackSpeed;
            if (pace > SlowestAside) stretch = MathF.Max(velocity.Length() / pace, SlowestAside);
            drive += (flight.Drive - drive) * (1f - MathF.Exp(-7f * seconds));
            Pilot.Follow(place, velocity, turn, soon, Push, seconds);
            off = Pilot.Position - place;
            if (Pilot.Position.LengthSquared() > clear * clear) Beyond = beyond;
            Astray = Beyond != beyond;
        }

        // Where it is going to be on the way to its seat. It doesn't go past it.
        static float Eased(float at, float speed, float to, float seconds)
        {
            float left = to - at, goes = speed * seconds;
            return at + (left > 0f ? Math.Clamp(goes, 0f, left) : Math.Clamp(goes, left, 0f));
        }

        static void Ease(ref float at, ref float speed, float to, float most, float seconds)
        {
            float wanted = Math.Clamp(3f * (to - at), -most, most);
            speed += Math.Clamp(wanted - speed, -ClosingPush * seconds, ClosingPush * seconds);
            at += speed * seconds;
        }
    }
}
