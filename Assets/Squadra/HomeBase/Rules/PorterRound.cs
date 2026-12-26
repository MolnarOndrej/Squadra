using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// What a porter drone does while a shuttle stands on its pad: it takes the container off the shuttle's back, carries it
    /// over to the stock, takes the empty one from the last visit and loads that, all from the time since the shuttle touched
    /// down. Two containers are enough for good: the one that has left comes back full with the next shuttle. The stock has
    /// a place for each, so none ever has to be moved out of the way.
    /// </summary>
    public sealed class PorterRound
    {
        readonly PorterPlan plan;
        // When it lifts the full one, and has let go of it, and the same with the empty one.
        readonly double lifts;
        readonly double steps;
        readonly double liftsEmpty;
        readonly double loads;
        readonly double leaves;

        public PorterRound(PorterPlan plan)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            if (!(plan.FetchSeconds > 0f && plan.CarrySeconds > 0f && plan.StepSeconds > 0f && plan.ReturnSeconds > 0f))
                throw new ArgumentException("Every way takes time.", nameof(plan));

            lifts = plan.WaitSeconds + plan.FetchSeconds + plan.GripSeconds;
            steps = lifts + plan.CarrySeconds + plan.LetGoSeconds;
            liftsEmpty = steps + plan.StepSeconds + plan.GripSeconds;
            loads = liftsEmpty + plan.CarrySeconds;
            leaves = loads + plan.LetGoSeconds;
            Seconds = (float)(leaves + plan.ReturnSeconds);
        }

        /// <summary>From the shuttle's touching down until the porter is back on its perch.</summary>
        public float Seconds { get; }

        /// <param name="stood">Seconds since the shuttle touched down; less than 0 before that.</param>
        /// <param name="visit">Which visit of the shuttle it is, counted from any number.</param>
        /// <param name="full">The container this shuttle brings.</param>
        /// <param name="empty">The one it takes along.</param>
        public PorterPose At(double stood, int visit, out CargoPose full, out CargoPose empty)
        {
            bool odd = (visit & 1) != 0;
            Vector3 goes = odd ? plan.SecondPlace : plan.FirstPlace;
            Vector3 waits = odd ? plan.FirstPlace : plan.SecondPlace;
            Vector3 hang = Vector3.UnitY * plan.Hang;
            Vector3 back = plan.Shuttle + hang;
            // The empty one is turned round on its way, since the porter turns to where it flies. Its ends are alike.
            float turned = plan.ShuttleHeading + 180f;

            full = new CargoPose(plan.Shuttle, plan.ShuttleHeading, true);
            empty = new CargoPose(waits, plan.StockHeading, false);
            if (stood < lifts)
                return Hop((stood - plan.WaitSeconds) / plan.FetchSeconds, plan.Perch, back, plan.PerchHeading, plan.ShuttleHeading);

            if (stood < steps)
            {
                PorterPose carries = Carry((stood - lifts) / plan.CarrySeconds, back, goes + hang, plan.ShuttleHeading);
                full = new CargoPose(carries.Position - hang, carries.Heading, false);
                return carries;
            }

            full = new CargoPose(goes, plan.StockHeading, false);
            if (stood < liftsEmpty)
                return Hop((stood - steps) / plan.StepSeconds, goes + hang, waits + hang, plan.StockHeading, plan.StockHeading);

            if (stood < loads)
            {
                // The same way, back.
                PorterPose carries = Carry(1.0 - (stood - liftsEmpty) / plan.CarrySeconds, back, waits + hang, turned);
                empty = new CargoPose(carries.Position - hang, carries.Heading, false);
                return carries;
            }

            empty = new CargoPose(plan.Shuttle, turned, true);
            // From the far end, so that it is on its perch as a visit begins and as it ends.
            return Hop(1.0 - (stood - leaves) / plan.ReturnSeconds, plan.Perch, back, plan.PerchHeading, turned);
        }

        // From its perch to the shuttle, or a step along the stock.
        PorterPose Hop(double share, Vector3 from, Vector3 to, float heading, float turnsTo)
        {
            float idle = from == plan.Perch ? 1f - (float)Math.Clamp(share * 4.0, 0.0, 1.0) : 0f;
            return Fly(share, from, to, plan.Hop, Vector3.Zero, heading, turnsTo, idle * idle * (3f - 2f * idle));
        }

        PorterPose Carry(double share, Vector3 shuttle, Vector3 stock, float heading) =>
            Fly(share, shuttle, stock, plan.Arch, plan.Swing, heading, plan.StockHeading, 0f);

        // Straight up from where it is, over in an arch, and down on where it goes.
        static PorterPose Fly(double share, Vector3 from, Vector3 to, float arch, Vector3 swing, float heading, float turnsTo, float idle)
        {
            float t = GentleFlight.At((float)share, out float push);
            // Such a curve rises to three quarters of the height of its two handles.
            Vector3 up = Vector3.UnitY * (arch / 0.75f);
            float left = 1f - t;
            Vector3 position = left * left * left * from + 3f * left * left * t * (from + up) + 3f * left * t * t * (to + up + swing) + t * t * t * to;
            Vector3 way = to - from;
            way.Y = 0f;
            float far = way.Length();
            float turn = (float)Math.IEEERemainder(turnsTo - heading, 360.0) * t;
            return new PorterPose(position, heading + turn, far > 0.01f ? way * (push / far) : Vector3.Zero, idle);
        }
    }
}
