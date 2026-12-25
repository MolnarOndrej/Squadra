using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The pair of Darts that guards the base, on its round: it lifts off its platform on the nozzles, turns toward open
    /// space, burns once and coasts away; later the same two come home, go over onto their backs, roll level tail first,
    /// brake with one burn, turn, and sink onto their own spots. Both do everything as one, the second a blink later. Worked
    /// out from the time alone, and the pushes from how the Darts really move, so what fires is what moves them.
    /// </summary>
    public sealed class WatchRound
    {
        public const int Darts = 2;

        const double Degree = Math.PI / 180.0;

        // The time over which a motion is looked at to tell its pushes, and the ones that show at full: units and
        // radians per second squared.
        const double Glance = 0.04;
        const double FullLift = 1.0;
        const double FullTurn = 4.0;

        // They come out of a speck far away, and go into one, over this part of their way.
        const double Growing = 6.0;

        readonly WatchPlan plan;
        readonly NozzleMove rise;
        readonly NozzleMove turn;
        readonly NozzleMove over;
        readonly NozzleMove roll;
        readonly NozzleMove sink;
        readonly Vector3 hover;
        readonly Vector3 leaves;
        readonly Vector3 comes;
        readonly double turnsAt;
        readonly double burnsAt;
        readonly double goneAt;
        readonly double comesAt;
        readonly double flipsAt;
        readonly double brakesAt;
        readonly double stopsAt;
        readonly double sinksAt;
        readonly double landsAt;

        public WatchRound(WatchPlan plan)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            rise = new NozzleMove(plan.RiseSeconds, plan.Burst);
            turn = new NozzleMove(plan.TurnSeconds, plan.Burst);
            // Over onto its back by the pitch, and half round by the roll, which begins once the nose is well up.
            over = new NozzleMove(0.72f * plan.FlipSeconds, plan.Burst);
            roll = new NozzleMove(0.62f * plan.FlipSeconds, plan.Burst);
            sink = new NozzleMove(plan.SinkSeconds, plan.Burst);
            hover = plan.Spot + Vector3.UnitY * plan.Rise;
            leaves = Way(plan.LeaveHeading, plan.LeaveClimb);
            comes = Way(plan.ComeHeading, plan.ComeClimb);

            turnsAt = plan.RiseSeconds - plan.Overlap;
            burnsAt = turnsAt + plan.TurnSeconds + plan.PauseSeconds;
            goneAt = burnsAt + 0.5 * plan.BurnSeconds + plan.LeaveDistance / plan.LeaveSpeed;
            comesAt = plan.ComesAfter;
            brakesAt = comesAt + plan.ComeDistance / plan.ComeSpeed - 0.5 * plan.BrakeSeconds;
            flipsAt = brakesAt - plan.SteadySeconds - plan.FlipSeconds;
            stopsAt = brakesAt + plan.BrakeSeconds;
            sinksAt = stopsAt + plan.TurnSeconds - plan.Overlap;
            landsAt = sinksAt + plan.SinkSeconds;
            if (goneAt + plan.Cascade > comesAt) throw new ArgumentException("They come home before they are gone.", nameof(plan));
            if (flipsAt < comesAt) throw new ArgumentException("They have no room to turn over before they brake.", nameof(plan));

            Seconds = landsAt + plan.Cascade + plan.StandSeconds;
        }

        /// <summary>The whole round, which begins as they set off.</summary>
        public double Seconds { get; }

        /// <summary>When the last of them touches down.</summary>
        public double LandedAt => landsAt + plan.Cascade;

        /// <param name="dart">0 for the leader.</param>
        /// <param name="time">Since they set off for the first time; before that they stand.</param>
        public SquadronDart At(int dart, double time)
        {
            if (dart < 0 || dart >= Darts) throw new ArgumentOutOfRangeException(nameof(dart));

            double at = time > 0.0 ? time % Seconds : 0.0;
            at -= plan.Cascade * dart;
            float size = SizeAt(at);
            if (size <= 0f) return default;

            Lie(dart, at, out Vector3 point, out Quaternion attitude);
            // Coasting or standing, nothing pushes.
            if (at <= 0.0 || at >= landsAt) return new SquadronDart(plan.Spot + point, attitude, size);

            Lie(dart, at - Glance, out Vector3 before, out Quaternion lay);
            Lie(dart, at + Glance, out Vector3 after, out Quaternion lies);
            Vector3 push = Vector3.Transform((after - 2f * point + before) / (float)(Glance * Glance), Quaternion.Conjugate(attitude));
            Vector3 twist = (Attitudes.Turned(attitude, lies) - Attitudes.Turned(lay, attitude)) / (float)(Glance * Glance);
            return new SquadronDart(plan.Spot + point, attitude, size, Burn(at), Share(push.Y / FullLift),
                Share(twist.Z / FullTurn), Share(-twist.X / FullTurn));
        }

        // The engine's push, from how it speeds them up or slows them down.
        float Burn(double at)
        {
            double share = at < goneAt ? (at - burnsAt) / plan.BurnSeconds : (at - brakesAt) / plan.BrakeSeconds;
            return share > 0.0 && share < 1.0 ? (float)(4.0 * share * (1.0 - share)) : 0f;
        }

        // What it takes to hold them steady is not worth a jet.
        static float Share(double push) => Math.Abs(push) < 0.03 ? 0f : (float)Math.Clamp(push, -1.0, 1.0);

        float SizeAt(double at)
        {
            double left;
            if (at < burnsAt || at > stopsAt) return 1f;
            if (at < goneAt) left = plan.LeaveDistance - Flown(at - burnsAt, plan.BurnSeconds, plan.LeaveSpeed);
            else if (at > comesAt) left = plan.ComeDistance - Flown(stopsAt - at, plan.BrakeSeconds, plan.ComeSpeed);
            else return 0f;

            double share = Math.Clamp(left / Growing, 0.0, 1.0);
            return (float)(share * share * (3.0 - 2.0 * share));
        }

        // Where a Dart is, seen from the middle between the two spots, and how it lies.
        void Lie(int dart, double at, out Vector3 point, out Quaternion attitude)
        {
            double heading;
            Vector3 middle;
            if (at < 0.5 * (goneAt + comesAt)) Leave(at, out middle, out heading, out attitude);
            else if (at < stopsAt) Come(at, out middle, out heading, out attitude);
            else Land(at, out middle, out heading, out attitude);
            Vector3 right = Way(heading / Degree + 90.0, 0.0);
            point = middle + right * ((dart == 0 ? 0.5f : -0.5f) * plan.Apart);
        }

        void Leave(double at, out Vector3 middle, out double heading, out Quaternion attitude)
        {
            double share = turn.At(at - turnsAt);
            heading = Degree * (plan.Heading + By(plan.Heading, plan.LeaveHeading) * share);
            attitude = Attitudes.Of(heading, Degree * plan.LeaveClimb * share, Leaning(share, By(plan.Heading, plan.LeaveHeading)));
            middle = Vector3.UnitY * (float)(plan.Rise * rise.At(at)) + leaves * (float)Flown(at - burnsAt, plan.BurnSeconds, plan.LeaveSpeed);
        }

        void Come(double at, out Vector3 middle, out double heading, out Quaternion attitude)
        {
            // Side by side they keep to the places they have tail first, whichever way they lie.
            heading = Degree * (plan.ComeHeading + 180.0);
            middle = hover - plan.Spot - comes * (float)Flown(stopsAt - at, plan.BrakeSeconds, plan.ComeSpeed);
            attitude = Attitudes.Of(Degree * plan.ComeHeading, Degree * plan.ComeClimb, 0.0)
                * Attitudes.About(Vector3.UnitX, -Math.PI * over.At(at - flipsAt))
                * Attitudes.About(Vector3.UnitZ, -Math.PI * roll.At(at - (flipsAt + plan.FlipSeconds - roll.Seconds)));
        }

        void Land(double at, out Vector3 middle, out double heading, out Quaternion attitude)
        {
            double share = turn.At(at - stopsAt);
            double from = plan.ComeHeading + 180.0;
            heading = Degree * (from + By(from, plan.Heading) * share);
            attitude = Attitudes.Of(heading, Degree * -plan.ComeClimb * (1.0 - share), Leaning(share, By(from, plan.Heading)));
            middle = Vector3.UnitY * (float)(plan.Rise * (1.0 - sink.At(at - sinksAt)));
        }

        // Into the turn and out of it again.
        double Leaning(double share, double way) => Degree * plan.Lean * Math.Sign(way) * 4.0 * share * (1.0 - share);

        // How far they are after a time under way, when a burn has brought them from rest up to a speed. The other way
        // round, how far they still have to go when that burn is to stop them.
        static double Flown(double time, double burn, double speed)
        {
            if (time <= 0.0) return 0.0;
            if (time >= burn) return speed * (time - 0.5 * burn);

            double share = time / burn;
            return speed * burn * share * share * share * (1.0 - 0.5 * share);
        }

        // The shorter way round, in degrees.
        static double By(double from, double to) => Math.IEEERemainder(to - from, 360.0);

        static Vector3 Way(double heading, double climb)
        {
            return Vector3.Transform(Vector3.UnitZ, Attitudes.Of(Degree * heading, Degree * climb, 0.0));
        }
    }
}
