using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// A squadron saluting the player: it coasts by in a close arrow, engines dark, banks away as if it were a single wing,
    /// and burns once, all of them together, as it leaves. Where <see cref="PatrolPass"/> strings its Darts out level, the
    /// whole arrow tilts here with its leader. Worked out from the time alone.
    /// </summary>
    public sealed class SalutePass
    {
        // At the end of its way, far outside the picture, a Dart shrinks into a speck over this part of it.
        const double Fading = 6.0;

        readonly SquadronWay way;
        readonly SalutePlan plan;
        readonly EngineBurn burn;
        readonly double bank;

        public SalutePass(SquadronWay way, SalutePlan plan)
        {
            this.way = way ?? throw new ArgumentNullException(nameof(way));
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            if (plan.Darts < 1 || plan.Darts % 2 == 0) throw new ArgumentException("An arrow has a leader and two arms alike.", nameof(plan));
            if (!(plan.Speed > 0f) || !(plan.BurnSeconds > 0f) || plan.BurnSpeed < 0f)
                throw new ArgumentException("They fly, and burn for a while to fly faster.", nameof(plan));

            burn = new EngineBurn(plan.BurnSeconds, plan.BurnSpeed);
            bank = plan.Bank * Math.PI / 180.0;
            Seconds = (float)TimeFor(way.Length + RankOf(plan.Darts - 1) * plan.Behind);
        }

        public int Count => plan.Darts;

        /// <summary>From the leader's setting off to the last one's being gone.</summary>
        public float Seconds { get; }

        /// <param name="dart">0 for the leader; then those next to it, left before right, and those one further out.</param>
        /// <param name="seconds">Since the leader set off; before that nobody is there.</param>
        public SquadronDart At(int dart, double seconds)
        {
            if (dart < 0 || dart >= Count) throw new ArgumentOutOfRangeException(nameof(dart));
            if (seconds < 0.0 || seconds >= Seconds) return default;

            int rank = RankOf(dart);
            double flown = Flown(seconds) - rank * plan.Behind;
            double left = Math.Clamp((way.Length - flown) / Fading, 0.0, 1.0);
            if (left <= 0.0) return default;

            way.Lie(flown, Flown(seconds - rank * plan.Cascade), bank, out Vector3 point, out _, out Quaternion attitude, out float lift,
                out float roll);
            // Its place in the arrow, which leans as it does.
            var place = new Vector3(rank * plan.Beside * (dart % 2 == 0 ? 1f : -1f), rank * plan.Above, 0f);
            return new SquadronDart(point + Vector3.Transform(place, attitude), attitude, (float)(left * left * (3.0 - 2.0 * left)),
                burn.PushAt(seconds - plan.BurnsAt), lift, roll);
        }

        static int RankOf(int dart) => (dart + 1) / 2;

        double Flown(double seconds) => plan.Speed * seconds + burn.Flown(seconds - plan.BurnsAt);

        // The other way round. They never slow down, so halving finds it.
        double TimeFor(double distance)
        {
            double early = 0.0;
            double late = distance / plan.Speed;
            for (int i = 0; i < 60; i++)
            {
                double middle = 0.5 * (early + late);
                if (Flown(middle) < distance) early = middle;
                else late = middle;
            }

            return late;
        }
    }
}
