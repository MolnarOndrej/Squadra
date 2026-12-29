using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// When a fleet does what on its way. Its flights burn as they set out and coast with the drive dark. Then a fleet that
    /// comes to fight, or to a world that is not its own, lights up again for the charge and flies nose first all the way.
    /// One that comes home, and has the time for it, turns over instead, brakes tail first and turns nose first again, one
    /// flight after the other. Either way its speed changes only twice, and it never brakes just to speed up again.
    /// Times are seconds from when the fleet sets out.
    /// </summary>
    public sealed class FleetSchedule
    {
        // How long a flight speeds up as it sets out: longer if it is off to a fight, so that the fleet gets faster all the way
        // although its Darts close up meanwhile. And how long it does for its charge.
        const float SurgeSeconds = 1.2f;
        const float SurgeToFight = 1.5f;
        const float ChargeSeconds = 1.5f;

        // How fast a fleet is to be when the flights at a world take it over. One that is slower or faster on its way still
        // gets this much faster for a charge, and at most that much.
        const float Charging = 1.4f;
        const float LeastCharge = 1.12f;
        const float MostCharge = 1.5f;

        // One that has braked comes in at this share of the speed it flew at.
        const float Braked = 0.76f;
        const float BrakeSeconds = 0.75f;

        // The shortest and the longest time before it arrives in which it is taken over.
        const float ShortestLevel = 0.25f;
        const float LongestLevel = 1.6f;

        // One that turns over needs so long before that until it is under way, and so long to fly level again.
        const float UnderWay = 1.9f;
        const float LevelAfterFlips = 0.6f;

        // All its flights begin to turn over within so many seconds. A hull is seen edge-on for a quarter of that, so no
        // more than about a quarter of them are at the same time.
        const float FlipsWithin = 1.2f;

        /// <summary>In a flight they turn over one after the other as well, each so long after the one before it.</summary>
        public const float FlipsLate = 0.05f;
        const float LastTurnsOver = (FlightSeats.Most - 1) * FlipsLate;

        // One flight sets out so long after the other, but all of them within this share of the time they have.
        const float OneByOne = 0.1f;
        const float SetOutWithin = 0.08f;

        // Nobody is to be slower than this on the way, or than this share of the speed of the fleet, and nobody twice as fast as
        // that. Who has further to go than the others travels further behind instead.
        const float Dawdles = 0.64f;
        const float DawdlesBy = 0.65f;

        // About how far the middle of a fleet falls behind while its Darts turn to their course.
        const float FallsBehind = 0.5f;

        /// <summary>How long the fleet travels, and for how long before the end the flights at the world may take it over.</summary>
        public float Seconds { get; }
        public float LevelSeconds { get; }

        /// <summary>When they do, and how far the middle of the fleet has come by then and by the end.</summary>
        public float HandsOver => Seconds - LevelSeconds;
        public float Reaches { get; }
        public float Distance { get; }

        /// <summary>How fast it is then.</summary>
        public float Speed { get; }

        /// <summary>The slowest and the fastest that anybody is to be until then, once they are on their way.</summary>
        public float Slowest { get; }
        public float Fastest { get; }

        /// <summary>Whether its flights turn over and brake tail first.</summary>
        public bool TurnsOver { get; }

        /// <summary>How long after the one ahead of it a flight sets out.</summary>
        public float Follows { get; }

        /// <summary>How long a flight speeds up as it sets out.</summary>
        public float Surge { get; }

        /// <summary>How long a hull takes to turn over.</summary>
        public float FlipSeconds { get; }

        /// <summary>How long its speed changes before it arrives.</summary>
        public float Change { get; }

        readonly float flips;       // when the first flight turns over, and how long after it the next one does
        readonly float flipsAfter;

        /// <param name="seconds">How long it travels, more than zero.</param>
        /// <param name="distance">How far its middle comes in that time.</param>
        /// <param name="launches">Whether it sets out from an orbit, and isn't simply under way.</param>
        /// <param name="home">Whether it is on its way to a world of its own where there is no fight.</param>
        /// <param name="flipSeconds">How long a hull may take to turn over.</param>
        public FleetSchedule(float seconds, float distance, int flights, bool launches, bool home, float flipSeconds)
        {
            Seconds = seconds;
            Distance = distance;
            FlipSeconds = flipSeconds;
            Follows = !launches || flights < 2 ? 0f : MathF.Min(OneByOne, SetOutWithin * seconds / (flights - 1));
            flipsAfter = FlipsWithin / Math.Max(1, flights);
            float turning = 2f * flipSeconds + BrakeSeconds + (flights - 1) * flipsAfter + LastTurnsOver;
            float level = seconds - (launches ? UnderWay : 0.5f) - turning;
            TurnsOver = home && level >= LevelAfterFlips;
            LevelSeconds = TurnsOver ? MathF.Min(level, LongestLevel)
                : MathF.Min(0.35f * seconds, Math.Clamp(0.5f * seconds - 1.4f, ShortestLevel, LongestLevel));

            float goes = distance + (launches ? FallsBehind : 0f);
            float free = HandsOver - 0.5f * Follows * (flights - 1);
            Surge = launches ? MathF.Min(home ? SurgeSeconds : SurgeToFight, 0.45f * free) : 0f;
            Change = TurnsOver ? BrakeSeconds : MathF.Min(ChargeSeconds, 0.45f * free);
            if (TurnsOver)
            {
                flips = HandsOver - turning;
                // From its middle flight's point of view: so long at full speed, and so long at its speed after braking.
                float slow = 0.5f * Change + flipSeconds + 0.5f * (flights - 1) * flipsAfter + LastTurnsOver + LevelSeconds;
                Speed = Braked * goes / (free + LevelSeconds - 0.5f * Surge - slow + Braked * slow);
                Reaches = distance - Speed * LevelSeconds;
                Slowest = MathF.Max(Dawdles, DawdlesBy * Speed / Braked);
                Fastest = 2f * Slowest;
                return;
            }

            // It is taken over a little further off than it would be at that speed, so that the flights have room for the way
            // they choose.
            Reaches = distance - MathF.Min(1.4f, 0.8f * distance / seconds) * LevelSeconds;
            // The speed that takes it there if it gets this many times as fast in the end.
            float Cruise(float times) => (Reaches + goes - distance) / MathF.Max(1e-3f, free - 0.5f * Surge + 0.5f * Change * (times - 1f));
            float least = home ? 1f : LeastCharge;
            Speed = Math.Clamp(Charging, least * Cruise(least), MathF.Max(least * Cruise(least), MostCharge * Cruise(MostCharge)));
            float cruise = (Reaches + goes - distance - 0.5f * Change * Speed) / MathF.Max(1e-3f, free - 0.5f * Surge - 0.5f * Change);
            Slowest = MathF.Max(Dawdles, DawdlesBy * cruise);
            Fastest = home ? 2f * Slowest : MathF.Max(Slowest, MathF.Min(2f * Slowest, Speed));
        }

        /// <summary>When the speed of a flight begins to change before it arrives.</summary>
        public float Changes(int flight) => TurnsOver ? FlipsAt(flight) + FlipSeconds : HandsOver - Change;

        /// <summary>When a flight begins to turn over.</summary>
        public float FlipsAt(int flight) => flips + flight * flipsAfter;

        /// <summary>By when a flight is to have formed up.</summary>
        public float Forms(int flight) => TurnsOver ? Changes(flight) + Change : HandsOver - 0.1f;
    }
}
