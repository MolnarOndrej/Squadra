using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How a Dart leaves its orbit for its way to another world: it flies on round the orbit until it is its turn, then
    /// bends its way round to the new one under power. It leans into the bend, its nose stays on its way, and it only gets
    /// faster or slower steadily, so it never slides, stops or spins on the spot. <see cref="Aim"/> works the bend out
    /// once. Positions are offsets from the world it leaves.
    /// </summary>
    public sealed class DartDeparture
    {
        // It leans into its bend a moment early, as a DartPilot does, and leans all the way in one of so many radians per second.
        const float Lead = 0.16f;
        const float FullBank = 2.9f;

        // A bend takes at least so long, and so much longer for half a turn. Any quicker and its way looks broken.
        const float ShortestBend = 0.4f;
        const float HalfTurn = 0.85f;

        // Over this share of the bend at either end the turning builds up and dies down, and over this one its speed changes.
        const float Eases = 0.32f;
        const float Burns = 0.65f;

        // How long it takes to lose what it had of its own at first: its roll and a nose off its way, and its sway, which can be
        // as much as it takes to keep clear of another Dart.
        const float Settles = 0.5f;
        const float StopsSwaying = 0.9f;

        // Slower than this it has no way of its own yet. Its nose says where it is off to.
        const float Still = 0.02f;

        // The quickest bend it takes over from its orbit or hands on to its new way, in radians per second.
        const float Gentle = 1.5f;

        // It turns round by more than this only away from its world. The short way would lead right across it.
        const float Across = 150f * MathF.PI / 180f;

        const int Steps = 16;

        readonly WorldOrbit orbit;
        readonly OrbitingDart from;
        readonly float hurry;
        readonly float clear;
        readonly bool beyond;
        readonly float bends;   // how fast its way turns as its bend begins
        readonly float nose;    // how far its nose is off its way at first
        readonly Vector2[] way = new Vector2[Steps + 1];
        float turn;
        float most;             // how fast it turns in the middle of the bend, and at the end
        float after;
        float faster;           // by how much its speed changes

        /// <summary>Until then it flies on round its orbit.</summary>
        public float Leaves { get; }

        /// <summary>How fast it is then, and which way it flies.</summary>
        public float Pace { get; }
        public float Begins { get; }

        /// <summary>How long its bend takes.</summary>
        public float Seconds { get; private set; }

        /// <summary>When it is on its new way.</summary>
        public float Ends => Leaves + Seconds;

        /// <summary>When it has nothing left of its own from its orbit, either.</summary>
        public float Settled => MathF.Max(Ends, StopsSwaying);

        /// <summary>Where it is then, how it moves and how that changes.</summary>
        public Vector2 End => way[Steps];
        public Vector2 EndVelocity => Flying(Seconds);
        public Vector2 EndPush => after * new Vector2(-EndVelocity.Y, EndVelocity.X);

        /// <summary>How far it was laid into the plane of its orbit.</summary>
        public float Laid => from.Laid;

        /// <param name="leaves">When its bend begins.</param>
        /// <param name="hurry">The share of the usual time that its bend may take.</param>
        /// <param name="clear">How far from the world a hull no longer overlaps it.</param>
        public DartDeparture(in WorldOrbit orbit, in OrbitingDart from, float leaves, float hurry, float clear)
        {
            this.orbit = orbit;
            this.from = from;
            this.hurry = hurry;
            this.clear = clear;
            Leaves = leaves;
            Circle(0f, out Vector2 now, out Vector2 velocity);
            if (velocity.Length() > Still)
                nose = MathF.IEEERemainder(from.Heading - MathF.Atan2(velocity.Y, velocity.X), 2f * MathF.PI);
            Circle(leaves, out way[0], out velocity);
            Pace = velocity.Length();
            Begins = Pace > Still ? MathF.Atan2(velocity.Y, velocity.X) : from.Heading;
            beyond = from.Beyond;
            if (from.Free) return;

            if (Pace > Still)
            {
                Vector2 pull = orbit.Seen(-from.Speed * from.Speed * from.Radius * Direction(from.Angle + from.Speed * leaves), from.Laid);
                bends = Math.Clamp((velocity.X * pull.Y - velocity.Y * pull.X) / (Pace * Pace), -Gentle, Gentle);
            }
            // Beside its world it is on neither side of it yet. Then the side counts that it is about to fly on to.
            float side = now.LengthSquared() < clear * clear ? 0f : leaves + 0.5f * ShortestBend;
            beyond = orbit.Behind(from.Radius * Direction(from.Angle + from.Speed * side), from.Laid);
        }

        /// <summary>Which way round and how far it turns from one heading to another, in radians.</summary>
        /// <param name="round">The way it circles its world: 1 counter-clockwise, -1 clockwise.</param>
        public static float Turning(float heading, float course, float round)
        {
            float turns = MathF.IEEERemainder(course - heading, 2f * MathF.PI);
            return turns * round > Across ? turns - 2f * MathF.PI * round : turns;
        }

        /// <summary>How long a bend takes that turns so far, if there is no hurry.</summary>
        public static float BendSeconds(float turning) => ShortestBend + HalfTurn * MathF.Abs(turning) / MathF.PI;

        /// <summary>Works the bend out. Until then nothing below is known.</summary>
        /// <param name="velocity">How it is to fly at the end of it.</param>
        /// <param name="push">How fast that changes then.</param>
        /// <param name="turning">About how far it turns, which says which way round.</param>
        public void Aim(Vector2 velocity, Vector2 push, float turning)
        {
            float speed = MathF.Max(velocity.Length(), 1e-3f);
            turn = turning + MathF.IEEERemainder(MathF.Atan2(velocity.Y, velocity.X) - Begins - turning, 2f * MathF.PI);
            Seconds = hurry * BendSeconds(turn);
            after = Math.Clamp((velocity.X * push.Y - velocity.Y * push.X) / (speed * speed), -Gentle, Gentle);
            most = (turn / Seconds - 0.5f * Eases * (bends + after)) / (1f - Eases);
            faster = speed - Pace;

            float step = Seconds / Steps;
            Vector2 last = Flying(0f);
            for (int i = 0; i < Steps; i++)
            {
                Vector2 middle = Flying((i + 0.5f) * step), next = Flying((i + 1) * step);
                way[i + 1] = way[i] + step / 6f * (last + 4f * middle + next);
                last = next;
            }
        }

        /// <summary>Where it is and how it moves, up to the end of its bend.</summary>
        public void At(float time, out Vector2 position, out Vector2 velocity)
        {
            if (time < Leaves) Circle(time, out position, out velocity);
            else
            {
                float into = Math.Clamp(time - Leaves, 0f, Seconds), step = Seconds / Steps;
                int i = Math.Min((int)(into / step), Steps - 1);
                float left = into - i * step;
                velocity = Flying(into);
                position = way[i] + left / 6f * (Flying(i * step) + 4f * Flying(i * step + 0.5f * left) + velocity);
            }
        }

        /// <summary>How far beside its way it still is, as it was in its orbit.</summary>
        public Vector2 Sway(float time) => from.Sway * (1f - Smooth(time / StopsSwaying));

        /// <summary>How far its nose is still off its way, in radians.</summary>
        public float Nose(float time) => nose * (1f - Smooth(time / Settles));

        /// <summary>The way it flies, up to the end of its bend.</summary>
        public float Course(float time)
        {
            if (time >= Leaves) return Begins + Turned(time - Leaves, out _);
            Circle(time, out _, out Vector2 velocity);
            return Pace > Still ? MathF.Atan2(velocity.Y, velocity.X) : from.Heading;
        }

        /// <summary>How fast that turns, in radians per second.</summary>
        public float Turns(float time)
        {
            if (time < Leaves) return bends;
            Turned(time - Leaves, out float turns);
            return turns;
        }

        /// <summary>
        /// True while its world hides it: it set out from beyond the world and has not cleared its edge yet.
        /// </summary>
        public bool Behind(float time, Vector2 position)
        {
            if (position.LengthSquared() >= clear * clear) return false;
            if (time >= Leaves || from.Free) return beyond;
            return orbit.Behind(from.Radius * Direction(from.Angle + from.Speed * time), from.Laid);
        }

        /// <summary>How far it has come from its orbit to its new way, from 0 to 1.</summary>
        public float Gone(float time) => Smooth((time - Leaves) / Seconds);

        /// <summary>Its roll in degrees: into the bend and level again.</summary>
        public float Roll(float time)
        {
            float settled = Smooth(time / Settles);
            return from.Roll * (1f - settled) + settled * Bank(time + Lead);
        }

        /// <summary>The thrusters roll it into its bend and out of it. The main drive pushes as told.</summary>
        public DartThrust Thrust(float time, double main)
        {
            const float Moment = 0.1f;
            float leans = 1.6f * (Bank(time + Lead + Moment) - Bank(time + Lead)) / DartPilot.MostBank;
            return new DartThrust(MathF.Max(MathF.Abs(leans), 0.3f * MathF.Abs(Bank(time)) / DartPilot.MostBank), leans, 0f, main);
        }

        // How far it leans for the turning it does then, beyond what it did in its orbit and will on its new way.
        float Bank(float time)
        {
            if (time <= Leaves || time >= Ends) return 0f;
            float t = (time - Leaves) / Seconds;
            Turned(time - Leaves, out float turns);
            turns -= bends * (1f - Smooth(t / Eases)) + after * Smooth((t - 1f + Eases) / Eases);
            return DartPilot.MostBank * Math.Clamp(turns / FullBank, -1f, 1f);
        }

        // Round its orbit, or straight on for one that flies freely.
        void Circle(float time, out Vector2 position, out Vector2 velocity)
        {
            if (from.Free)
            {
                position = from.Position + from.Velocity * time;
                velocity = from.Velocity;
                return;
            }
            Vector2 at = Direction(from.Angle + from.Speed * time);
            position = orbit.Seen(from.Radius * at, from.Laid);
            velocity = orbit.Seen(from.Speed * from.Radius * new Vector2(-at.Y, at.X), from.Laid);
        }

        // Its velocity so long into the bend.
        Vector2 Flying(float time)
        {
            float speed = Pace + faster * Smooth(time / (Burns * Seconds));
            return speed * Direction(Begins + Turned(time, out _));
        }

        // How far it has turned so long into the bend, and how fast it turns then: from the bend of its orbit its turning
        // builds up, holds, and dies down to the bend of its new way.
        float Turned(float time, out float turns)
        {
            float t = Math.Clamp(time / Seconds, 0f, 1f);
            float on = Math.Clamp(t / Eases, 0f, 1f), off = Math.Clamp((t - 1f + Eases) / Eases, 0f, 1f);
            turns = bends + (most - bends) * Smooth(on) + (after - most) * Smooth(off);
            // The areas under the two eases.
            float up = Eases * Under(on) + MathF.Max(0f, t - Eases), down = Eases * Under(off);
            return Seconds * (bends * t + (most - bends) * up + (after - most) * down);
        }

        static float Under(float t) => t * t * t * (1f - 0.5f * t);

        static float Smooth(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        static Vector2 Direction(float angle) => new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }
}
