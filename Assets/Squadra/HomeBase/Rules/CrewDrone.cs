using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// One builder drone of a <see cref="SiteCrew"/> at its work: what its <see cref="BuilderShift"/> has it do, how far it is
    /// with that, and where that puts it. Advance all drones of a site by the same time: each has planned its way by where
    /// the others will be.
    /// </summary>
    public sealed class CrewDrone
    {
        const float TakeSeconds = 0.9f;
        const float WaitSeconds = 1.5f;
        // Where no way is clear, it looks again after this long, and does something else after so many times.
        const float AgainSeconds = 0.5f;
        const int MostTries = 4;
        // How closely it follows its torch.
        const float FollowRate = 2.2f;

        readonly SiteCrew crew;
        readonly BuilderShift shift;
        readonly int number;
        readonly Vector3 pile;
        readonly Vector3 pileFront;
        BuilderFlight flight;
        bool underWay;
        int tries;
        float clock;
        float work;
        Vector3 front;
        Vector3 to;
        Vector3 toFront;
        Vector3 follows;
        // The room it takes until it sets off, where it goes, and where it goes after that.
        WorkRoom here;
        WorkRoom goal;
        WorkRoom later;

        internal CrewDrone(SiteCrew crew, int number, Vector3 pile, Vector3 pileFront, int home, float pace)
        {
            if (!(pace > 0f)) throw new ArgumentOutOfRangeException(nameof(pace));

            this.crew = crew;
            this.number = number;
            this.pile = pile;
            this.pileFront = pileFront;
            Pace = pace;
            shift = new BuilderShift(crew.Site, home, crew, number);
        }

        internal float Pace { get; }

        internal WorkRoom AtPile => new WorkRoom(pile);

        public BuilderTask Task => shift.Task;

        /// <summary>The point its task is about, -1 without one.</summary>
        public int Point => shift.Point;

        /// <summary>Which edge of the plate it welds (<see cref="PlateSeam"/>).</summary>
        public int Seam => shift.Seam;

        /// <summary>Goes up by one with every new task.</summary>
        public int Tasks { get; private set; }

        /// <summary>Goes up by one with every weld it has closed, the last one at <see cref="LastWeld"/>.</summary>
        public int Welds { get; private set; }

        public int LastWeld { get; private set; } = -1;

        /// <summary>Its middle, in the space of its site.</summary>
        public Vector3 Position { get; private set; }

        /// <summary>Where its task begins and where it takes it.</summary>
        public Vector3 From { get; private set; }

        public Vector3 To => to;

        /// <summary>How much of its flight there has gone, from 0 to 1.</summary>
        public float Share => underWay ? flight.ShareAt(clock) : 0f;

        /// <summary>Seconds it has been at its work there; less than 0 before it has arrived.</summary>
        public float Busy => underWay ? clock - flight.Seconds : -1f;

        internal void Begin(float ahead)
        {
            // Every other one starts out with a plate already.
            if (number % 2 == 0) shift.BeginWithPlate();
            else shift.Next();
            // With nothing to do it waits over the pile, and over whoever is there.
            Position = pile + Vector3.UnitY * (SiteCrew.Berth * (number + 1));
            front = pileFront;
            TakeUp();
            Position = to;
            front = toFront;
            flight = BuilderFlight.Still(to);
            underWay = true;
            here = goal;
            clock = ahead * work;
        }

        /// <param name="seconds">The site's time, which runs faster while its place is highlighted and stands still while its drones answer.</param>
        /// <param name="step">Real time.</param>
        public void Advance(float seconds, float step)
        {
            clock += seconds * Pace;
            if (!underWay)
            {
                if (clock >= AgainSeconds) TryAgain();
            }
            else
            {
                // It may have begun past that moment, as the base opened.
                if (Task == BuilderTask.Place && Busy >= WeldRun.Held && !crew.Site.IsPlaced(Point)) Close();
                if (Busy >= work)
                {
                    if (Task == BuilderTask.Weld) Close();
                    shift.Next();
                    TakeUp();
                }
            }

            Move(step);
        }

        void TryAgain()
        {
            if (++tries < MostTries)
            {
                SetOff();
                return;
            }

            shift.Another();
            TakeUp();
        }

        void Close()
        {
            shift.Fix();
            LastWeld = Point;
            Welds++;
        }

        void TakeUp()
        {
            Tasks++;
            tries = 0;
            From = Position;
            here = new WorkRoom(Position);
            switch (Task)
            {
                case BuilderTask.Fetch:
                    to = pile;
                    toFront = pileFront;
                    work = TakeSeconds;
                    goal = new WorkRoom(pile);
                    later = crew.Point(Point).Room(0);
                    break;
                case BuilderTask.Wait:
                    to = Position;
                    toFront = front;
                    work = WaitSeconds;
                    goal = later = here;
                    break;
                default:
                    WorkPoint point = crew.Point(Point);
                    to = point.Stand;
                    toFront = point.Front;
                    work = WeldRun.Seconds;
                    goal = later = point.Room(Seam);
                    break;
            }

            SetOff();
        }

        void SetOff()
        {
            clock = 0f;
            underWay = true;
            if (Task == BuilderTask.Wait) flight = BuilderFlight.Still(Position);
            else underWay = crew.TryPlan(number, Position, front, to, toFront, goal, out flight);
            if (!underWay) return;

            here = goal;
            front = toFront;
            follows = Vector3.Zero;
        }

        void Move(float step)
        {
            if (!underWay) return;

            Position = flight.At(clock);
            if (Busy < 0f || (Task != BuilderTask.Place && Task != BuilderTask.Weld)) return;

            // Once the plate holds, it goes along with its torch.
            WeldRun.Arc(Busy, out float along);
            Vector3 wanted = Busy > WeldRun.Held || Task == BuilderTask.Weld ? crew.Point(Point).Follow(Seam, along) : Vector3.Zero;
            follows = Vector3.Lerp(follows, wanted, 1f - MathF.Exp(-FollowRate * step));
            Position += follows;
        }

        /// <summary>Whether it leaves a room free, both now and with what it is going to do.</summary>
        internal bool Leaves(float berth, in WorkRoom room) =>
            here.Keeps(berth, room) && goal.Keeps(berth, room) && later.Keeps(berth, room);

        /// <summary>Whether it keeps off a point where it is at work.</summary>
        internal bool Stays(float berth, Vector3 from) => here.Keeps(berth, from);

        /// <summary>Where it will be on its way, every so many seconds of the site's time from now on.</summary>
        /// <returns>How many of them it takes to arrive.</returns>
        internal int LookAhead(Vector3[] way, float seconds)
        {
            if (!underWay) return 0;

            int look = 0;
            for (; look < way.Length; look++)
            {
                float then = clock + look * seconds * Pace;
                if (then >= flight.Seconds) break;

                way[look] = flight.At(then);
            }

            return look;
        }
    }
}
