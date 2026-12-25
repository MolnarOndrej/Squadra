using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PorterRoundTests
    {
        // A shuttle's round from its coming into sight to its being gone, seen from its touching down.
        const double Comes = -56.0;
        const double Goes = 46.0;
        const double Stands = 24.0;

        static PorterPlan Plan() => new PorterPlan
        {
            Perch = new Vector3(-0.8f, 0.5f, -0.6f),
            PerchHeading = 120f,
            Shuttle = new Vector3(0f, 0.23f, 0f),
            ShuttleHeading = 105f,
            FirstPlace = new Vector3(3f, 0.04f, -2.4f),
            SecondPlace = new Vector3(3f, 0.04f, -2.27f),
            StockHeading = 90f,
            Swing = new Vector3(-0.7f, 0f, -0.8f),
        };

        static readonly PorterRound Round = new PorterRound(Plan());

        // The two containers as such: each is the full one of every other visit.
        static PorterPose At(double stood, int visit, out CargoPose first, out CargoPose second)
        {
            return visit % 2 == 0 ? Round.At(stood, visit, out first, out second) : Round.At(stood, visit, out second, out first);
        }

        [Test]
        public void It_is_done_before_the_shuttle_leaves_and_back_on_its_perch()
        {
            Assert.Less(Round.Seconds, Stands - 0.5);
            foreach (double stood in new[] { Comes, 0.0, Round.Seconds, Stands, Goes })
            {
                PorterPose porter = Round.At(stood, 0, out _, out _);
                Assert.Less(Vector3.Distance(Plan().Perch, porter.Position), 1e-4f, "at " + stood);
                Assert.AreEqual(1f, porter.Idle, 1e-4f, "at " + stood);
                Assert.AreEqual(0.0, Math.IEEERemainder(Plan().PerchHeading - porter.Heading, 360.0), 1e-2, "at " + stood);
            }
        }

        [Test]
        public void The_full_one_ends_in_the_stock_and_the_empty_one_on_the_shuttle([Values(0, 1, 2, 7)] int visit)
        {
            Round.At(Comes, visit, out CargoPose full, out CargoPose empty);
            Assert.IsTrue(full.Aboard);
            Assert.IsFalse(empty.Aboard);
            Vector3 waited = empty.Position;

            Round.At(Goes, visit, out full, out empty);
            Assert.IsFalse(full.Aboard);
            Assert.IsTrue(empty.Aboard);
            Vector3 goes = visit % 2 == 0 ? Plan().FirstPlace : Plan().SecondPlace;
            Assert.Less(Vector3.Distance(goes, full.Position), 1e-4f);
            Assert.Greater(Vector3.Distance(waited, full.Position), 0.1f, "They would stand in one another.");
        }

        [Test]
        public void Nothing_ever_jumps_from_one_visit_to_the_next()
        {
            const double Step = 0.02;
            PorterPose porter = At(Comes, 0, out CargoPose first, out CargoPose second);
            for (int visit = 0; visit < 4; visit++)
                for (double stood = Comes; stood < Goes; stood += Step)
                {
                    PorterPose now = At(stood, visit, out CargoPose one, out CargoPose two);
                    string when = "in visit " + visit + " at " + stood;
                    Assert.Less(Vector3.Distance(porter.Position, now.Position) / Step, 1.9f, when);
                    Assert.Less(Math.Abs(Math.IEEERemainder(now.Heading - porter.Heading, 360.0)) / Step, 120.0, when);
                    // While the shuttle is away nobody sees what is aboard, and what comes back lies there as at first.
                    if (stood > Comes)
                    {
                        Steady(first, one, Step, when);
                        Steady(second, two, Step, when);
                    }

                    porter = now;
                    first = one;
                    second = two;
                }
        }

        static void Steady(CargoPose before, CargoPose now, double step, string when)
        {
            Assert.Less(Vector3.Distance(before.Position, now.Position) / step, 1.9f, when);
            Assert.Less(Math.Abs(Math.IEEERemainder(now.Heading - before.Heading, 360.0)) / step, 60.0, when);
        }

        [Test]
        public void What_is_in_the_stock_stays_there_from_one_visit_to_the_next()
        {
            for (int visit = 0; visit < 3; visit++)
            {
                At(Goes, visit, out CargoPose first, out CargoPose second);
                At(Comes, visit + 1, out CargoPose firstThen, out CargoPose secondThen);
                CargoPose before = visit % 2 == 0 ? first : second;
                CargoPose after = visit % 2 == 0 ? firstThen : secondThen;
                Assert.IsFalse(before.Aboard);
                Assert.IsFalse(after.Aboard);
                Assert.AreEqual(before.Position, after.Position);
                Assert.AreEqual(before.Heading, after.Heading);
            }
        }

        [Test]
        public void A_container_in_the_air_hangs_from_the_porter()
        {
            PorterPlan plan = Plan();
            int seen = 0;
            for (double stood = 0.0; stood < Stands; stood += 0.05)
            {
                PorterPose porter = Round.At(stood, 0, out CargoPose full, out CargoPose empty);
                foreach ((CargoPose cargo, Vector3 stands) in new[] { (full, plan.FirstPlace), (empty, plan.SecondPlace) })
                {
                    if (cargo.Aboard || Vector3.Distance(cargo.Position, stands) < 1e-4f) continue;

                    seen++;
                    Assert.Less(Vector3.Distance(cargo.Position + Vector3.UnitY * plan.Hang, porter.Position), 1e-4f, "at " + stood);
                    Assert.AreEqual(0.0, Math.IEEERemainder(cargo.Heading - porter.Heading, 360.0), 1e-2, "at " + stood);
                }
            }

            Assert.AreEqual(2.0 * plan.CarrySeconds / 0.05, seen, 8.0);
        }

        [Test]
        public void It_carries_them_over_in_an_arch()
        {
            float highest = 0f;
            for (double stood = 0.0; stood < Stands; stood += 0.05)
            {
                Round.At(stood, 0, out CargoPose full, out _);
                highest = Math.Max(highest, full.Position.Y);
            }

            Assert.AreEqual(Plan().Arch + 0.135f, highest, 0.12f);
        }

        [Test]
        public void Every_way_takes_time()
        {
            PorterPlan plan = Plan();
            plan.CarrySeconds = 0f;
            Assert.Throws<ArgumentException>(() => new PorterRound(plan));
            Assert.Throws<ArgumentNullException>(() => new PorterRound(null));
        }
    }
}
