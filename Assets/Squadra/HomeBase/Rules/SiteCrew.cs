using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The builder drones of one building site, and how they keep out of each other's way. A drone only goes to a plate, or to
    /// the pile, if no other is at work beside it or bound for there. Before it sets off it looks at where the others will be
    /// until everyone has arrived, and swings aside for them or lets them pass. As whoever sets off later minds those that are
    /// under way already, no flight ever has to be changed, and nobody is pushed.
    /// </summary>
    public sealed class SiteCrew
    {
        /// <summary>How far the middles of two drones keep from each other. One is about 0.3 wide.</summary>
        public const float Berth = 0.4f;

        // It looks ahead in steps of this many seconds, over as much time as the longest flight takes.
        const float LookSeconds = 0.05f;
        const int MostLooks = 400;

        // The ways round another drone, from the smallest swing on: to the side, up and back from the wall it was at. Never
        // down, where the building and the deck are.
        static readonly Vector3[] Swings =
        {
            Vector3.Zero, new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 0.15f, 0f), new Vector3(-0.3f, 0.15f, 0f), new Vector3(0f, 0.1f, 0.35f),
            new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.3f, 0f), new Vector3(-0.5f, 0.3f, 0f), new Vector3(0f, 0.3f, 0.6f),
            new Vector3(0f, 0.95f, 0f), new Vector3(0.95f, 0.3f, 0f), new Vector3(-0.95f, 0.3f, 0f),
            new Vector3(1.4f, 0.1f, 0f), new Vector3(-1.4f, 0.1f, 0f),
        };

        // Faster than this, in units a second, it would seem to be thrown: where a way leads right past its place's light,
        // which it keeps off, it rather goes round on one side.
        const float MostSpeed = 2f;

        static readonly float[] Holds = { 0f, 0.7f, 1.4f, 2.4f, 3.6f };

        readonly WorkPoint[] points;
        readonly Vector3 lamp;
        readonly List<CrewDrone> drones = new List<CrewDrone>();
        // Where each of the others will be, look by look, and how many looks it takes to arrive.
        readonly List<Vector3[]> ways = new List<Vector3[]>();
        readonly List<int> arrives = new List<int>();

        /// <param name="lamp">Where the place's light hangs.</param>
        public SiteCrew(SiteWork site, WorkPoint[] points, Vector3 lamp)
        {
            Site = site ?? throw new ArgumentNullException(nameof(site));
            this.points = points ?? throw new ArgumentNullException(nameof(points));
            if (points.Length != site.Points) throw new ArgumentException("The site has as many points as there is work for.", nameof(points));

            this.lamp = lamp;
        }

        /// <summary>
        /// How many drones a site can take: with fewer the plates get on more slowly, but with more they would lock each other
        /// in. Every point has to have room for one while all the others are at work too.
        /// </summary>
        /// <param name="most">As many as there should be where there is room for them.</param>
        public static int Fitting(WorkPoint[] points, int most)
        {
            for (int drones = most; drones > 1; drones--)
            {
                bool all = true;
                for (int i = 0; i < points.Length && all; i++) all = Finds(points, new List<WorkRoom> { points[i].Room(0) }, 0, drones - 1);
                if (all) return drones;
            }

            return 1;
        }

        // Whether so many more fit beside those that are taken, from a point on.
        static bool Finds(WorkPoint[] points, List<WorkRoom> taken, int from, int more)
        {
            if (more == 0) return true;

            for (int i = from; i < points.Length; i++)
            {
                WorkRoom room = points[i].Room(0);
                bool free = true;
                foreach (WorkRoom other in taken) free &= room.Keeps(Berth, other);
                if (!free) continue;

                taken.Add(room);
                if (Finds(points, taken, i + 1, more - 1)) return true;

                taken.RemoveAt(taken.Count - 1);
            }

            return false;
        }

        public SiteWork Site { get; }

        public IReadOnlyList<CrewDrone> Drones => drones;

        /// <summary>Sends one more drone to the site, at work already.</summary>
        /// <param name="pile">Where it hovers to take a plate from the pile.</param>
        /// <param name="pileFront">Where it looks then, of length 1.</param>
        /// <param name="home">The point it starts at.</param>
        /// <param name="ahead">How far into its first task it is, from 0 to 1: no two drones of the base work in step.</param>
        /// <param name="pace">How fast this one works, 1 for the usual.</param>
        public CrewDrone Add(Vector3 pile, Vector3 pileFront, int home, float ahead, float pace)
        {
            var drone = new CrewDrone(this, drones.Count, pile, pileFront, home, pace);
            drones.Add(drone);
            ways.Add(new Vector3[MostLooks]);
            arrives.Add(0);
            drone.Begin(ahead);
            return drone;
        }

        internal ref readonly WorkPoint Point(int point) => ref points[point];

        /// <summary>Whether no other drone is at a plate, or bound for one, too near to weld there.</summary>
        internal bool HasRoom(int number, int point, int seam) => HasRoom(number, points[point].Room(seam));

        /// <summary>Whether no other drone is at the pile or bound for it.</summary>
        internal bool HasRoomAtPile(int number) => HasRoom(number, drones[number].AtPile);

        bool HasRoom(int number, in WorkRoom room)
        {
            for (int i = 0; i < drones.Count; i++)
            {
                if (i != number && !drones[i].Leaves(Berth, room)) return false;
            }

            return true;
        }

        /// <summary>Plans a drone's way so that it meets none of the others.</summary>
        /// <param name="room">Where it stays once it is there.</param>
        /// <returns>False if there is no such way at the moment; it is safe where it is.</returns>
        internal bool TryPlan(int number, Vector3 from, Vector3 fromFront, Vector3 to, Vector3 toFront, in WorkRoom room, out BuilderFlight flight)
        {
            float pace = drones[number].Pace;
            for (int i = 0; i < drones.Count; i++)
                if (i != number) arrives[i] = drones[i].LookAhead(ways[i], LookSeconds);

            Vector3 side = Vector3.Cross(Vector3.UnitY, to - from);
            if (side.LengthSquared() < 0.0001f) side = Vector3.Cross(Vector3.UnitY, fromFront);
            side = side.LengthSquared() < 0.0001f ? Vector3.UnitX : Vector3.Normalize(side);
            foreach (float hold in Holds)
            {
                foreach (Vector3 swing in Swings)
                {
                    Vector3 aside = side * swing.X + Vector3.UnitY * swing.Y - fromFront * swing.Z;
                    flight = new BuilderFlight(from, fromFront, to, toFront, lamp, aside, hold);
                    if (IsGentle(flight) && IsClear(number, flight, pace, room)) return true;
                }
            }

            flight = default;
            return false;
        }

        static bool IsGentle(in BuilderFlight flight)
        {
            Vector3 before = flight.From;
            for (float seconds = LookSeconds; seconds < flight.Seconds; seconds += LookSeconds)
            {
                Vector3 at = flight.At(seconds);
                if (Vector3.DistanceSquared(before, at) > MostSpeed * MostSpeed * LookSeconds * LookSeconds) return false;

                before = at;
            }

            return true;
        }

        bool IsClear(int number, in BuilderFlight flight, float pace, in WorkRoom room)
        {
            int own = (int)MathF.Ceiling(flight.Seconds / (pace * LookSeconds));
            for (int other = 0; other < drones.Count; other++)
            {
                if (other == number) continue;

                int comes = arrives[other];
                for (int look = 0; look < Math.Max(own, comes); look++)
                {
                    bool there = look >= own;
                    if (look < comes)
                    {
                        Vector3 meets = ways[other][look];
                        if (there ? !room.Keeps(Berth, meets) : Vector3.DistanceSquared(flight.At(look * LookSeconds * pace), meets) < Berth * Berth)
                            return false;
                    }
                    else if (!there && !drones[other].Stays(Berth, flight.At(look * LookSeconds * pace)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
