using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>A world with the flights of both sides, to be flown on step by step.</summary>
    sealed class FlightScene
    {
        public const float Step = 1f / 60f;
        public const float Body = 1f;

        public static FlightSpace Room(float tilt = 0.4f, float roll = 0.19f, float body = Body) => new FlightSpace
        {
            Orbit = new WorldOrbit(tilt, roll),
            Ring = body + 0.6f,
            Clear = body + 0.19f,
            Way = -1f,
            Pace = 0.5f
        };

        public readonly FlightSpace Space;
        public readonly WorldFlights Flights = new WorldFlights();
        public readonly List<FlownDart> Home = new List<FlownDart>();
        public readonly List<FlownDart> Others = new List<FlownDart>();
        int next;

        public FlightScene(FlightSpace space)
        {
            Space = space;
            Flights.Set(space);
        }

        public IEnumerable<FlownDart> All => Home.Concat(Others);

        public void Park(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = 2f * MathF.PI * (i + 0.3f * MathF.Sin(5f * i)) / count;
                float radius = Space.Ring + 0.12f * MathF.Sin(3f * i);
                var place = radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                var velocity = Space.Way * Space.Pace * new Vector2(-MathF.Sin(angle), MathF.Cos(angle));
                Home.Add(Dart(Space.Orbit.Seen(place, 1f), Space.Orbit.Seen(velocity, 1f), Space.Orbit.Behind(place, 1f)));
            }
        }

        public void Come(int count, float from, float away)
        {
            var way = -new Vector2(MathF.Cos(from), MathF.Sin(from));
            var left = new Vector2(-way.Y, way.X);
            for (int i = 0; i < count; i++)
            {
                int across = (int)MathF.Ceiling(MathF.Sqrt(count));
                Vector2 at = -way * (away + 0.33f * (i / across)) + left * 0.33f * (i % across - 0.5f * (across - 1));
                Others.Add(Dart(at, 1.6f * way, false));
            }
        }

        /// <summary>Has a fleet come in the flights it has travelled in, to be here 1.6 seconds from now. Tells who is in which one.</summary>
        public FleetFormation ComeInFlights(int count, float from, bool defends, float speed = 1.4f, float away = 4.25f)
        {
            var way = -new Vector2(MathF.Cos(from), MathF.Sin(from));
            var left = new Vector2(-way.Y, way.X);
            var formation = new FleetFormation(count);
            List<FlownDart> side = defends ? Home : Others;
            int before = side.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2 place = formation.Place(i);
                side.Add(Dart((place.X - formation.Lead - away) * way + place.Y * left, speed * way, false));
            }
            Flights.Enter(side.GetRange(before, count), defends, way, speed, 1.6f, formation.FlightNumbers);
            return formation;
        }

        FlownDart Dart(Vector2 at, Vector2 velocity, bool beyond) => new FlownDart
        {
            Id = ++next,
            Here = true,
            Beyond = beyond,
            Pilot = new DartPilot { Position = at, Velocity = velocity, Heading = MathF.Atan2(velocity.Y, velocity.X) }
        };

        /// <summary>
        /// Has a fleet come at those who are parked, as in a match: they set out before it breaks its formation. The battle
        /// begins 1.6 seconds from then.
        /// </summary>
        public void Battle(int home, int others, float from)
        {
            Park(home);
            Flights.Prepare(from, Space.Clear - 0.19f, home, others, 2.6f);
            Flights.Scramble(Home);
            Flights.Fly(1f);
            Come(others, from, 4.25f);
            Flights.Enter(Others, false, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.6f, 1.6f);
            Flights.Engage(false);
        }

        /// <summary>Has more attackers come, who are to be here 1.6 seconds from now.</summary>
        public List<FlownDart> Reinforce(int others, float from)
        {
            int before = Others.Count;
            Come(others, from, 4.25f);
            List<FlownDart> fresh = Others.GetRange(before, others);
            foreach (FlownDart dart in fresh) dart.Here = false;
            Flights.Enter(fresh, false, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.6f, 1.6f);
            return fresh;
        }

        /// <summary>Who falls next on a side if there is no time to wait for a shot.</summary>
        public FlownDart Falls(bool defends, int struck = 0) => Flights.Losses.Fallen(defends, 1, struck, 0f, false);

        /// <summary>Takes somebody out of the battle.</summary>
        public void Remove(FlownDart dart)
        {
            dart.Leave();
            Home.Remove(dart);
            Others.Remove(dart);
        }

        public void Fly(float seconds, Action check = null)
        {
            for (int i = 0; i < seconds / Step; i++)
            {
                var before = All.ToDictionary(d => d.Id, d => (d.Pilot, d.Beyond));
                Flights.Fly(Step);
                foreach (FlownDart dart in All)
                {
                    if (dart.Flight == null) continue;
                    (DartPilot pilot, bool beyond) = before[dart.Id];
                    Assert.That(Vector2.Distance(dart.Pilot.Position, pilot.Position), Is.LessThan(3.7f * Step), "it jumps");
                    Assert.That(MathF.Abs(MathF.IEEERemainder(dart.Pilot.Heading - pilot.Heading, 2f * MathF.PI)),
                        Is.LessThan(1.01f * DartPilot.TopTurn * Step), "it spins");
                    if (dart.Beyond != beyond)
                        Assert.That(dart.Pilot.Position.Length(), Is.GreaterThan(Space.Clear), "it passes through the world");
                }
                check?.Invoke();
            }
        }
    }
}
