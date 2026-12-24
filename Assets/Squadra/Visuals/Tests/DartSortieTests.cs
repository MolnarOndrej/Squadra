using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a Dart fights: it comes through its post as the fight begins, flies at an enemy with its guns
    /// on it, breaks away before they meet, comes back, and turns onto its orbit when it is over or when it lands.
    /// </summary>
    public class DartSortieTests
    {
        const float Step = 1f / 60f;
        const float Clear = 1.2f;

        static readonly Vector2 Front = new Vector2(1f, 0f);
        static readonly Vector2 Post = new Vector2(1.7f, 0.2f);

        static Vector2 Polar(float angle, float radius) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

        static DartPilot At(Vector2 position, Vector2 velocity) =>
            new DartPilot { Position = position, Velocity = velocity, Heading = MathF.Atan2(velocity.Y, velocity.X) };

        static DartSortie Going(SortiePhase phase)
        {
            var sortie = new DartSortie { Post = Post, Nerve = 0.6f, Side = 1f };
            sortie.Begin(phase);
            return sortie;
        }

        static void Fly(ref DartPilot pilot, ref DartSortie sortie, bool hasFoe = false, Vector2 foe = default, Vector2 pace = default)
        {
            sortie.Decide(pilot, Clear, Front, hasFoe, foe, pace, Step);
            pilot.Fly(sortie.Wanted, sortie.Face, Vector2.Zero, Step);
        }

        [TestCase(0.6f, 1.6f)]
        [TestCase(1.2f, 1.6f)]
        [TestCase(2.4f, 2.4f)]
        [TestCase(3.1f, 2.4f)]
        [TestCase(4.4f, 2f)]
        [TestCase(5.8f, 1.6f)]
        public void It_flies_round_its_world_and_comes_through_its_post_as_the_fight_begins(float angle, float due)
        {
            DartPilot pilot = At(Polar(angle, 1.5f), Polar(angle - 0.5f * MathF.PI, 0.5f));
            DartSortie sortie = Going(SortiePhase.Muster);
            sortie.Due = due;
            int steps = 0;
            for (; steps < 240 && Vector2.Distance(pilot.Position, Post) > 0.35f; steps++)
            {
                Fly(ref pilot, ref sortie);
                // It cuts the corner at most.
                Assert.That(pilot.Position.Length(), Is.GreaterThan(0.75f * Clear), $"over the world after {steps} steps");
            }
            Assert.That(steps * Step, Is.InRange(0.3f, due + 0.5f));
            Assert.That(sortie.Ready, Is.True);
            for (int i = 0; i < 20; i++) Fly(ref pilot, ref sortie);
            Assert.That(pilot.Velocity.Length(), Is.GreaterThan(0.9f), "it stops at its post");
            Assert.That(Vector2.Dot(pilot.Nose, Front), Is.GreaterThan(0.7f), "it does not face the enemy");
        }

        [Test]
        public void One_with_time_to_spare_flies_slower_than_one_that_is_late()
        {
            float Flown(float due)
            {
                DartPilot pilot = At(new Vector2(-0.2f, 1.6f), new Vector2(0.8f, 0f));
                DartSortie sortie = Going(SortiePhase.Muster);
                sortie.Due = due;
                for (int i = 0; i < 45; i++) Fly(ref pilot, ref sortie);
                return pilot.Velocity.Length();
            }

            Assert.That(Flown(0f), Is.GreaterThan(Flown(3f) + 0.4f));
        }

        [Test]
        public void Without_an_enemy_it_keeps_moving_in_front_of_its_world()
        {
            DartPilot pilot = At(new Vector2(1.45f, 0.1f), new Vector2(1f, 0f));
            DartSortie sortie = Going(SortiePhase.Muster);
            for (int i = 0; i < 600; i++)
            {
                Fly(ref pilot, ref sortie);
                Assert.That(Vector2.Distance(pilot.Position, Post), Is.LessThan(1.6f), $"it is gone after {i} steps");
                if (i > 20) Assert.That(pilot.Velocity.Length(), Is.GreaterThan(0.35f), $"it stands still after {i} steps");
            }
        }

        [Test]
        public void One_over_its_world_goes_straight_out()
        {
            DartPilot pilot = At(new Vector2(0.3f, -0.4f), new Vector2(0.4f, 0f));
            DartSortie sortie = Going(SortiePhase.Muster);
            int steps = 0;
            while (pilot.Position.Length() < Clear && steps < 200)
            {
                Fly(ref pilot, ref sortie);
                steps++;
            }
            Assert.That(steps * Step, Is.LessThan(1f));
        }

        [Test]
        public void It_circles_on_until_its_turn_comes()
        {
            DartPilot pilot = At(new Vector2(0f, 1.5f), new Vector2(-0.6f, 0f));
            var sortie = new DartSortie { Post = Post, Round = 0.4f };
            sortie.Begin(SortiePhase.Circle, 2f);
            for (int i = 0; i < 119; i++)
            {
                Fly(ref pilot, ref sortie);
                Assert.That(sortie.Phase, Is.EqualTo(SortiePhase.Circle));
                Assert.That(pilot.Position.Length(), Is.EqualTo(1.5f).Within(0.03f));
                Assert.That(pilot.Velocity.Length(), Is.EqualTo(0.6f).Within(0.04f));
            }
            for (int i = 0; i < 3; i++) Fly(ref pilot, ref sortie);
            Assert.That(sortie.Phase, Is.EqualTo(SortiePhase.Muster));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void It_attacks_breaks_away_and_comes_back(float side)
        {
            DartPilot pilot = At(Post, new Vector2(0.1f, 0f));
            DartSortie sortie = Going(SortiePhase.Muster);
            sortie.Side = side;
            sortie.Begin(SortiePhase.Strike);
            var foe = new Vector2(3.4f, 0.4f);
            float nearest = 9f;
            int bears = 0, steps = 0;
            var last = SortiePhase.Strike;
            for (; steps < 400 && !sortie.Ready; steps++)
            {
                Fly(ref pilot, ref sortie, true, foe);
                Assert.That(sortie.Phase == last || sortie.Phase == last + 1, $"{last} to {sortie.Phase}");
                last = sortie.Phase;
                nearest = MathF.Min(nearest, Vector2.Distance(pilot.Position, foe));
                if (sortie.Bears) bears++;
            }
            Assert.That(last, Is.EqualTo(SortiePhase.Regroup));
            Assert.That(steps * Step, Is.LessThan(3.5f));
            Assert.That(bears * Step, Is.GreaterThan(0.3f), "it hardly gets to shoot");
            Assert.That(nearest, Is.InRange(0.1f, 0.6f));
        }

        [Test]
        public void Its_guns_bear_only_on_an_enemy_ahead_and_within_range()
        {
            bool Bears(Vector2 foe, Vector2 pace)
            {
                DartSortie sortie = Going(SortiePhase.Strike);
                sortie.Decide(At(new Vector2(2f, 0f), new Vector2(1f, 0f)), Clear, Front, true, foe, pace, Step);
                return sortie.Bears;
            }

            Assert.That(Bears(new Vector2(4f, 0f), default), Is.True);
            Assert.That(Bears(new Vector2(5f, 0f), default), Is.False, "too far");
            Assert.That(Bears(new Vector2(2f, 1.5f), default), Is.False, "beside it");
            Assert.That(Bears(new Vector2(4f, 0f), new Vector2(0f, 2f)), Is.False, "gone by the time a bolt gets there");
        }

        [Test]
        public void Without_an_enemy_it_does_not_attack()
        {
            DartPilot pilot = At(Post, new Vector2(1f, 0f));
            DartSortie sortie = Going(SortiePhase.Strike);
            Fly(ref pilot, ref sortie);
            Assert.That(sortie.Phase, Is.EqualTo(SortiePhase.Regroup));
            Assert.That(sortie.Bears, Is.False);
        }

        [Test]
        public void It_does_not_follow_an_enemy_far_from_its_post()
        {
            DartPilot pilot = At(Post, new Vector2(1f, 0f));
            DartSortie sortie = Going(SortiePhase.Strike);
            float furthest = 0f;
            for (int i = 0; i < 400; i++)
            {
                if (sortie.Ready) sortie.Begin(SortiePhase.Strike);
                // It flees ahead for good.
                Fly(ref pilot, ref sortie, true, pilot.Position + new Vector2(1.5f, 0f), new Vector2(2f, 0f));
                furthest = MathF.Max(furthest, Vector2.Distance(pilot.Position, Post));
            }
            Assert.That(furthest, Is.InRange(1.2f, 2.4f));
        }

        [Test]
        public void On_its_way_back_it_goes_for_an_enemy_right_ahead()
        {
            DartPilot pilot = At(new Vector2(3f, 0.2f), new Vector2(-1f, 0f));
            var ahead = new Vector2(1.6f, 0.2f);
            Assert.That(Going(SortiePhase.Regroup).Tempts(pilot, ahead), Is.True);
            Assert.That(Going(SortiePhase.Regroup).Tempts(pilot, new Vector2(3f, 1.4f)), Is.False, "beside it");
            Assert.That(Going(SortiePhase.Regroup).Tempts(pilot, new Vector2(2.6f, 0.2f)), Is.False, "too near to turn on");
            Assert.That(Going(SortiePhase.Regroup).Tempts(pilot, new Vector2(0.1f, 0.2f)), Is.False, "too far from its post");
            Assert.That(Going(SortiePhase.Strike).Tempts(pilot, ahead), Is.False, "it has one");
        }

        [TestCase(0.25f)]
        [TestCase(-0.25f)]
        public void It_keeps_its_place_beside_its_leader(float left)
        {
            var aside = new Vector2(-0.17f, left);
            DartPilot lead = At(new Vector2(3f, 0f), new Vector2(1.5f, 0f));
            DartPilot pilot = At(new Vector2(2.4f, 0.6f), new Vector2(1f, 0f));
            DartSortie leads = Going(SortiePhase.Strike), sortie = Going(SortiePhase.Muster);
            for (int i = 0; i < 150; i++)
            {
                lead.Fly(new Vector2(1.5f, 0.3f), Vector2.Zero, Vector2.Zero, Step);
                sortie.Keep(pilot, lead, leads, aside, Clear);
                pilot.Fly(sortie.Wanted, sortie.Face, Vector2.Zero, Step);
            }
            Vector2 nose = lead.Nose;
            Vector2 place = lead.Position + nose * aside.X + new Vector2(-nose.Y, nose.X) * aside.Y;
            Assert.That(Vector2.Distance(pilot.Position, place), Is.LessThan(0.05f));
            Assert.That(sortie.Phase, Is.EqualTo(SortiePhase.Strike));
        }

        [Test]
        public void One_far_from_its_leader_does_not_shoot()
        {
            DartPilot lead = At(new Vector2(2f, 0f), new Vector2(1f, 0f));
            DartSortie leads = Going(SortiePhase.Strike), sortie = Going(SortiePhase.Muster);
            leads.Decide(lead, Clear, Front, true, new Vector2(3.5f, 0f), default, Step);
            Assert.That(leads.Bears, Is.True);
            sortie.Keep(At(new Vector2(2f, 0.3f), new Vector2(1f, 0f)), lead, leads, new Vector2(-0.17f, 0.25f), Clear);
            Assert.That(sortie.Bears, Is.True);
            sortie.Keep(At(new Vector2(2f, 1.8f), new Vector2(1f, 0f)), lead, leads, new Vector2(-0.17f, 0.25f), Clear);
            Assert.That(sortie.Bears, Is.False);
        }

        [Test]
        public void After_a_fight_it_turns_onto_its_orbit_whichever_way_it_flies([Values(1f, -1f)] float way,
            [Values(0f, 1.5f, 3f, 4.5f)] float course, [Values(1.3f, 1.9f, 3.4f)] float away)
        {
            DartPilot pilot = At(new Vector2(away, 0f), Polar(course, 2.1f));
            DartSortie sortie = Going(SortiePhase.Home);
            int steps = 0;
            for (; steps < 400 && !sortie.Ready; steps++)
            {
                sortie.ComeHome(pilot, Clear, 1.6f, way, Step);
                pilot.Fly(sortie.Wanted, sortie.Face, Vector2.Zero, Step);
                Assert.That(pilot.Position.Length(), Is.GreaterThan(0.6f * Clear));
            }
            Assert.That(sortie.Ready, Is.True);
            Assert.That(steps * Step, Is.LessThan(3.2f));
            Assert.That(pilot.Velocity.Length(), Is.LessThan(1.1f));
            Assert.That((pilot.Position.X * pilot.Velocity.Y - pilot.Position.Y * pilot.Velocity.X) * way, Is.GreaterThan(0f),
                "it goes round the wrong way");
        }

        [Test]
        public void One_that_lands_against_the_orbit_passes_the_others_and_swings_round_at_its_place([Values(1f, -1f)] float way,
            [Values] bool inward, [Values(0f, 2f, 4f)] float start)
        {
            const float Radius = 1.4f;
            DartPilot pilot = At(Polar(start, 1.7f), Polar(start - way * 0.5f * MathF.PI, 1.3f));
            DartSortie sortie = Going(SortiePhase.Pass);
            float Way(in DartPilot me) => (me.Position.X * me.Velocity.Y - me.Position.Y * me.Velocity.X) * way;
            for (int i = 0; i < 90; i++)
            {
                sortie.PassBy(pilot, Radius, way, false, inward, Step);
                pilot.Fly(sortie.Wanted, sortie.Face, Vector2.Zero, Step);
                Assert.That(Way(pilot), Is.LessThan(0f), "it goes round with the others");
                Assert.That(pilot.Position.Length(), Is.GreaterThan(Clear));
                Assert.That(sortie.Ready, Is.False);
            }
            Assert.That(pilot.Position.Length(), Is.EqualTo(Radius).Within(0.15f));

            Vector2 from = pilot.Position;
            int steps = 0;
            for (; steps < 180 && !sortie.Ready; steps++)
            {
                // Where its place is seen changes meanwhile. It swings on the way it began.
                sortie.PassBy(pilot, Radius, way, true, steps < 5 ? inward : !inward, Step);
                pilot.Fly(sortie.Wanted, sortie.Face, Vector2.Zero, Step);
            }
            Assert.That(sortie.Ready, Is.True);
            Assert.That(steps * Step, Is.LessThan(2f));
            Assert.That(Way(pilot), Is.GreaterThan(0f), "it goes round the wrong way");
            Assert.That(pilot.Position.Length() < from.Length(), Is.EqualTo(inward), "it swings to the wrong side");
            Assert.That(pilot.Velocity.Length(), Is.GreaterThan(0.6f), "it turns on the spot");
        }

        [TestCase(-3f, 0.1f, 3f, 0.1f)]
        [TestCase(-3f, -0.1f, 3f, -0.1f)]
        [TestCase(0f, 1.3f, 0.5f, -2f)]
        [TestCase(1.21f, 0f, -1.21f, 0.3f)]
        public void It_gets_round_the_world(float x, float y, float toX, float toY)
        {
            var at = new Vector2(x, y);
            var to = new Vector2(toX, toY);
            Vector2 going = default;
            float flown = 0f;
            const float Pace = 0.01f;
            while (Vector2.Distance(at, to) > 0.02f && flown < 9f)
            {
                Vector2 way = DartSortie.Around(at, to, Clear, going);
                Assert.That(way.Length(), Is.EqualTo(1f).Within(1e-3f));
                at += way * Pace;
                going = way;
                flown += Pace;
                Assert.That(at.Length(), Is.GreaterThan(0.98f * Clear));
            }
            Assert.That(flown, Is.LessThan(Vector2.Distance(new Vector2(x, y), to) + 1.9f));
        }

        [Test]
        public void Straight_on_is_the_way_where_the_world_is_not_in_it()
        {
            Assert.That(DartSortie.Around(new Vector2(-2f, 1.5f), new Vector2(2f, 1.5f), Clear, default), Is.EqualTo(Vector2.UnitX));
            Assert.That(DartSortie.Around(Post, Post, Clear, default), Is.EqualTo(Vector2.Zero));
        }
    }
}
