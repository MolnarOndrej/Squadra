using Squadra.DodgePractice;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The drill's tuning as the author edits it in the Inspector: the pulse and the spots it reaches, the cue and
    /// the last call, the pace and its waves, salvos, bars, crossfires, incoming Orbs, what hits take from the shield,
    /// how long a failed run grounds the player, rewards and the streak's milestones. Distances are in Dart lengths and speeds in Dart lengths
    /// per second. A run reads it when it starts, so an edit made while playing applies from the next entry into
    /// practice; an asset edited in Play Mode keeps the edit.
    /// </summary>
    [CreateAssetMenu(menuName = "Squadra/Dodge Practice Tuning", fileName = "PracticeTuning")]
    public sealed class DodgePracticeTuning : ScriptableObject
    {
        [Header("Pulse")]
        [Tooltip("How far Lift and Lower move the Dart from the middle.")]
        [SerializeField] float liftTravel = 0.5f;
        [Tooltip("How far the rolls slide the Dart to the side. A roll always turns it 90 degrees.")]
        [SerializeField] float slideTravel = 0.55f;
        [Tooltip("Seconds from a press to the full manoeuvre.")]
        [SerializeField] float riseSeconds = 0.15f;
        [Tooltip("Seconds the Dart stays fully moved.")]
        [SerializeField] float holdSeconds = 0.2f;
        [Tooltip("Seconds the Dart takes to come back to the middle, level.")]
        [SerializeField] float returnSeconds = 0.25f;
        [Tooltip("How far into a manoeuvre, from 0 to 1, the Dart has to be to count as at its spot.")]
        [SerializeField, Range(0.05f, 1f)] float reachAmount = 0.5f;
        [Tooltip("Seconds before a new move can start in which a press waits for it instead of being dropped. A new "
            + "move can start once the Dart is back past the reach amount on its way to the middle.")]
        [SerializeField] float pressBufferSeconds = 0.12f;

        [Header("Cue and last call")]
        [Tooltip("Seconds from a threat's appearance to the opening of its last call: the time to read its cue.")]
        [SerializeField] float cueLeadSeconds = 1.2f;
        [Tooltip("Seconds the last call lasts at base speed: the moment just before a threat arrives in which a move "
            + "that escapes it still reaches its spot and earns an Orb. It shrinks as threats speed up.")]
        [SerializeField] float lastCallSeconds = 0.12f;

        [Header("Pace")]
        [Tooltip("The speed of a threat launched with no streak, and of the first after a hit.")]
        [SerializeField] float baseSpeed = 5f;
        [Tooltip("The fastest a threat is ever launched.")]
        [SerializeField] float maxSpeed = 10f;
        [Tooltip("How much faster each point of streak launches threats.")]
        [SerializeField] float speedPerStreak = 0.25f;
        [Tooltip("Seconds between launches with no streak, before the first and after a hit.")]
        [SerializeField] float startGap = 2f;
        [Tooltip("The shortest time ever planned between launches.")]
        [SerializeField] float minGap = 0.9f;
        [Tooltip("How much each point of streak shortens the time between launches.")]
        [SerializeField] float gapPerStreak = 0.05f;
        [Tooltip("Seconds left free after the Dart is back from the latest valid response before the next launch asks for one.")]
        [SerializeField] float responseMargin = 0.15f;

        [Header("Waves")]
        [Tooltip("Launches in a calm stretch, between rushes.")]
        [SerializeField] int calmLaunches = 6;
        [Tooltip("Launches in a rush: closer together, faster, and threats only. 0 turns the waves off, for a steady pace.")]
        [SerializeField] int rushLaunches = 5;
        [Tooltip("Seconds a calm stretch adds to the streak's time between launches.")]
        [SerializeField] float calmGapExtra = 0.3f;
        [Tooltip("Seconds a rush takes off the streak's time between launches, down to the shortest.")]
        [SerializeField] float rushGapCut = 0.8f;
        [Tooltip("How much faster than the streak's speed a rush launches its threats, up to the fastest.")]
        [SerializeField] float rushSpeedUp = 1f;
        [Tooltip("Dodge experience for clearing a rush: none of its threats hit the Dart.")]
        [SerializeField] int rushXp = 50;
        [Tooltip("The Dodge level from which the pace comes in waves; below it the pace is steady.")]
        [SerializeField] int rushFromLevel = 5;

        [Header("Training drones")]
        [Tooltip("The Dodge levels from which each drone of a run's standing count flies, rising from 1. Empty turns "
            + "the drones off: launches then come along every lane.")]
        [SerializeField] int[] droneLevels = { 1, 3, 5, 7 };
        [Tooltip("The streaks from each of which one more drone flies, for the run until a hit; at most one drone a lane.")]
        [SerializeField] int[] droneStreaks = { 10, 25 };
        [Tooltip("Launches a drone sends along its lane before it moves to another, when one is free.")]
        [SerializeField] int droneVolleys = 3;
        [Tooltip("Seconds a drone flies to its lane, from another or into the drill, or out of the drill.")]
        [SerializeField] float droneMoveSeconds = 1.2f;

        [Header("Shield")]
        [Tooltip("How much of the shield a bolt or a salvo takes as it hits, in percent of a whole shield. The run ends "
            + "once nothing is left; 0 here and for the wide ray makes the drill endless.")]
        [SerializeField, Range(0, 100)] int boltDrain = 10;
        [Tooltip("How much of the shield a wide ray takes as it hits, in percent of a whole shield.")]
        [SerializeField, Range(0, 100)] int barDrain = 25;

        [Header("Failing")]
        [Tooltip("Seconds the player is grounded once a run has failed, before practice can be repeated; 0 lets it be "
            + "repeated at once.")]
        [SerializeField] float groundedSeconds = 300f;

        [Header("Salvos, Orbs and rewards")]
        [Tooltip("The chance that a threat is a salvo, with one way out, rather than a bolt.")]
        [SerializeField, Range(0f, 1f)] float salvoChance = 0.35f;
        [Tooltip("The chance that a threat from ahead that is not a salvo is a bar, escaped by a roll, rather than a bolt.")]
        [SerializeField, Range(0f, 1f)] float barChance = 0.6f;
        [Tooltip("The chance that a launch sends an Orb instead of a threat.")]
        [SerializeField, Range(0f, 1f)] float orbChance = 0.12f;
        [Tooltip("The chance that a threat launched in a calm stretch comes as a crossfire: two threats along two lanes at "
            + "once, which one move escapes.")]
        [SerializeField, Range(0f, 1f)] float crossfireChance = 0.25f;
        [Tooltip("The streak from which a calm stretch can send a crossfire.")]
        [SerializeField] int crossfireFromStreak = 10;
        [Tooltip("How far off an incoming Orb's line the Dart may be, as a share of a move's travel from 0 to 1, and still catch it. "
            + "A move along its line, such as a roll for one from the side, does not count. Keep it under the reach amount.")]
        [SerializeField, Range(0f, 0.99f)] float catchTolerance = 0.1f;
        [Tooltip("Dodge experience for every threat that misses the Dart.")]
        [SerializeField] int dodgeXp = 10;
        [Tooltip("The bonus dodge experience every Orb brings.")]
        [SerializeField] int orbXp = 25;
        [Tooltip("The dodge experience each level takes to reach the next, from the first; the level after the last "
            + "of them is the last.")]
        [SerializeField] int[] xpPerLevel = { 100, 150, 200, 250, 300, 400, 500, 600, 700, 800 };
        [Tooltip("The Orbs the practice challenge asks for.")]
        [SerializeField] int challengeTarget = 10;

        [Header("Help")]
        [Tooltip("From this streak on, the key hints beside the lanes stay hidden; a hit brings them back.")]
        [SerializeField] int helpUntilStreak = 20;

        [Header("Streak")]
        [Tooltip("How many points of streak apart the milestones the display calls out stand: 10 makes them 10, 20, 30 "
            + "and on; 0 calls out none.")]
        [SerializeField] int streakMilestone = 10;

        /// <summary>The rules' tuning, as the asset holds it now.</summary>
        public DodgeTuning ToRules()
        {
            return new DodgeTuning
            {
                LiftTravel = liftTravel,
                SlideTravel = slideTravel,
                RiseSeconds = riseSeconds,
                HoldSeconds = holdSeconds,
                ReturnSeconds = returnSeconds,
                ReachAmount = reachAmount,
                PressBufferSeconds = pressBufferSeconds,
                CueLeadSeconds = cueLeadSeconds,
                LastCallSeconds = lastCallSeconds,
                BaseSpeed = baseSpeed,
                MaxSpeed = maxSpeed,
                SpeedPerStreak = speedPerStreak,
                StartGap = startGap,
                MinGap = minGap,
                GapPerStreak = gapPerStreak,
                ResponseMargin = responseMargin,
                CalmLaunches = calmLaunches,
                RushLaunches = rushLaunches,
                CalmGapExtra = calmGapExtra,
                RushGapCut = rushGapCut,
                RushSpeedUp = rushSpeedUp,
                RushXp = rushXp,
                RushFromLevel = rushFromLevel,
                DroneLevels = droneLevels != null ? (int[])droneLevels.Clone() : null,
                DroneStreaks = droneStreaks != null ? (int[])droneStreaks.Clone() : null,
                DroneVolleys = droneVolleys,
                DroneMoveSeconds = droneMoveSeconds,
                BoltDrain = boltDrain,
                BarDrain = barDrain,
                GroundedSeconds = groundedSeconds,
                CrossfireChance = crossfireChance,
                CrossfireFromStreak = crossfireFromStreak,
                SalvoChance = salvoChance,
                BarChance = barChance,
                OrbChance = orbChance,
                CatchTolerance = catchTolerance,
                DodgeXp = dodgeXp,
                OrbXp = orbXp,
                XpPerLevel = xpPerLevel != null ? (int[])xpPerLevel.Clone() : null,
                ChallengeTarget = challengeTarget,
                HelpUntilStreak = helpUntilStreak,
                StreakMilestone = streakMilestone,
            };
        }
    }
}
