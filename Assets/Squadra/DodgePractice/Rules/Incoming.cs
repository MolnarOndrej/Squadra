namespace Squadra.DodgePractice
{
    /// <summary>
    /// A bolt, a bar, a salvo or an Orb on its way to the Dart along its lane, at the speed it was launched with, which
    /// it keeps. Its progress is its distance along the lane before the Dart, from where it appeared down to zero
    /// where it reaches the Dart, and below zero once it has passed. A threat of a crossfire knows its partner, and
    /// one launched in a rush knows which.
    /// </summary>
    public sealed class Incoming
    {
        internal Incoming(int id, DodgeLaunch launch, double speed, double launchTime, DodgeTuning tuning, int rush)
        {
            Rush = rush;
            Id = id;
            Lane = launch.Lane;
            Kind = launch.Kind;
            Gap = launch.Gap;
            Speed = speed;
            LaunchTime = launchTime;
            SpawnDistance = tuning.SpawnDistance(speed);
            CrossingTime = launchTime + SpawnDistance / speed;
            LastCallOpens = CrossingTime - tuning.LastCallLead(speed);
            LastCallCloses = CrossingTime - tuning.LatestEscapeLead;
        }

        /// <summary>Counts launches from 1 within a run.</summary>
        public int Id { get; }

        public DodgeLane Lane { get; }

        public IncomingKind Kind { get; }

        /// <summary>The one spot a salvo leaves open; <see cref="DodgeSpot.Center"/> for anything else.</summary>
        public DodgeSpot Gap { get; }

        /// <summary>True for a bolt, a bar or a salvo, something to dodge.</summary>
        public bool IsThreat => Kind != IncomingKind.Orb;

        /// <summary>Its speed along the lane, given at launch and kept.</summary>
        public double Speed { get; }

        public double LaunchTime { get; }

        /// <summary>How far along the lane before the Dart it appeared.</summary>
        public double SpawnDistance { get; }

        /// <summary>When its last call opens: from then on, a move that escapes it earns an Orb.</summary>
        public double LastCallOpens { get; }

        /// <summary>When its last call ends: the latest a move that escapes it can start and still reach its spot.</summary>
        public double LastCallCloses { get; }

        /// <summary>When it reaches the Dart, and its outcome is decided.</summary>
        public double CrossingTime { get; }

        /// <summary>True once a move that escapes it was started in its last call: it earns an Orb if it misses.</summary>
        public bool Qualified { get; internal set; }

        /// <summary>The other threat of its crossfire, launched with it; null when it came alone.</summary>
        public Incoming Partner { get; internal set; }

        /// <summary>The training drone that sent it, along the lane it holds; null without drones.</summary>
        public DodgeDrone Drone { get; internal set; }

        /// <summary>Which of the run's rushes launched it, counting from 1; 0 when a calm stretch did.</summary>
        public int Rush { get; }

        /// <summary>True for the last its rush launched: the rush is cleared if nothing it launched has hit.</summary>
        public bool EndsRush { get; internal set; }

        /// <summary>True once it has reached the Dart and its outcome is decided.</summary>
        public bool Resolved { get; internal set; }

        /// <summary>True when it passes through <paramref name="spot"/>; never for an Orb.</summary>
        public bool Covers(DodgeSpot spot)
        {
            return DodgeControls.Covers(Lane, Kind, Gap, spot);
        }

        /// <summary>True when <paramref name="manoeuvre"/> takes the Dart to a spot it leaves open.</summary>
        public bool EscapedBy(DodgeManoeuvre manoeuvre)
        {
            return IsThreat && manoeuvre != DodgeManoeuvre.None && !Covers(DodgeControls.SpotOf(manoeuvre));
        }

        /// <summary>Its distance along the lane before the Dart at <paramref name="time"/>, negative once past.</summary>
        public double DistanceAt(double time)
        {
            return SpawnDistance - Speed * (time - LaunchTime);
        }

        /// <summary>True during its last call, both edges included.</summary>
        public bool InLastCallAt(double time)
        {
            return time >= LastCallOpens && time <= LastCallCloses;
        }
    }
}
