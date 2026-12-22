using Squadra.DodgePractice;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's heads-up display: the run's streak and Orbs, the Dodge level with its progress to the next,
    /// the practice challenge, how much energy the Dart's shield has left, beside each lane the keys that escape the threat coming down it or the call to
    /// stay centered for an Orb, and what each outcome earned. The lane hints are help for learning: from a long enough streak on they stay
    /// hidden, until a hit brings them back. The controls, drawn as keys, show at the bottom when practice starts
    /// and for a moment after each hit. An Orb flies from the Dart, where it was earned by a last-call dodge or a
    /// catch, to the Orb counter, which counts it on arrival. A hit flashes the edges of the screen.
    ///
    /// The streak punches up as it rises, turns teal from its first milestone and gold once it is long enough for
    /// the help to hide, and the session's best streak stands beside it. Each milestone the streak reaches is called
    /// out large above the Dart, and so, once a run, is beating the session's best; so are a rush, as it comes, and
    /// a rush cleared, when no milestone takes the place. Beside a crossfire's two lanes, the hints show only the keys
    /// that escape both. Everything it animates runs on the drill's own time, so it stands still while practice is
    /// paused.
    /// </summary>
    public sealed class DodgeHud : MonoBehaviour
    {
        const int FlightCount = 6;
        const string HintCueClass = "dodge-hint--cue";
        const string HintWindowClass = "dodge-hint--window";
        const string HintOrbClass = "dodge-hint--orb";
        const string FlashOnClass = "dodge-flash--on";
        const string ControlsOnClass = "dodge-controls--on";
        const string FeedbackOnClass = "dodge-feedback--on";
        const string CounterPulseClass = "dodge-orbs--pulse";
        const string StreakUpClass = "dodge-streak__value--up";
        const string StreakWarmClass = "dodge-streak__value--warm";
        const string StreakHotClass = "dodge-streak__value--hot";
        const string MilestoneOnClass = "dodge-milestone--on";
        const string MilestoneBestClass = "dodge-milestone--best";
        const string MilestoneRushClass = "dodge-milestone--rush";
        const string MilestoneLevelClass = "dodge-milestone--level";
        const string MilestoneDownClass = "dodge-milestone--down";
        const string ShieldLowClass = "dodge-meter--low";
        const string ShieldCriticalClass = "dodge-meter--critical";
        const string OrderOnClass = "dodge-order--on";

        // From this much of the shield's energy down, in percent, its meter warns, and then warns harder.
        const int LowShield = 50;
        const int CriticalShield = 25;

        [SerializeField] UIDocument document;
        [Tooltip("Seconds an earned Orb takes to fly to the counter.")]
        [SerializeField] float flightSeconds = 0.65f;
        [Tooltip("How high, in pixels of the 1920 x 1080 layout, an Orb's flight arcs.")]
        [SerializeField] float flightArc = 120f;
        [Tooltip("Seconds an outcome's text stays up.")]
        [SerializeField] float feedbackSeconds = 0.9f;
        [Tooltip("Seconds a hit's flash lasts.")]
        [SerializeField] float flashSeconds = 0.3f;
        [Tooltip("Seconds the counter pulses as an Orb arrives.")]
        [SerializeField] float pulseSeconds = 0.2f;
        [Tooltip("Seconds the controls show when practice starts.")]
        [SerializeField] float controlsAtStart = 5f;
        [Tooltip("Seconds the controls show after a hit.")]
        [SerializeField] float controlsAfterHit = 2.5f;
        [Tooltip("Seconds the streak stays punched up as it rises.")]
        [SerializeField] float streakPunchSeconds = 0.08f;
        [Tooltip("Seconds a streak milestone or a new best stays called out.")]
        [SerializeField] float milestoneSeconds = 1.3f;

        const int MoveCount = 4;
        static readonly string[] MoveKeys = { "W", "S", "A", "D" };
        static readonly string[] MoveNames = { "Lift", "Lower", "Roll left", "Roll right" };

        // For each set of escaping moves, one bit per move in the order W, S, A, D: its keys and its words,
        // made once so nothing is built per frame.
        static readonly string[] EscapeKeys = new string[1 << MoveCount];
        static readonly string[] EscapeWords = new string[1 << MoveCount];

        readonly VisualElement[] hints = new VisualElement[4];
        readonly Label[] hintKeys = new Label[4];
        readonly Label[] hintMoves = new Label[4];
        readonly int[] hintStates = { -1, -1, -1, -1 };
        readonly int[] hintEscapes = { -1, -1, -1, -1 };
        readonly VisualElement[] flights = new VisualElement[FlightCount];
        readonly Vector2[] flightStarts = new Vector2[FlightCount];
        readonly float[] flightAges = new float[FlightCount];
        readonly bool[] flying = new bool[FlightCount];

        DodgeRun run;
        DodgeStage stage;
        VisualElement root;
        Label streakValue;
        Label bestValue;
        Label milestone;
        Label orbValue;
        VisualElement orbCounter;
        VisualElement orbIcon;
        Label levelLabel;
        Label xpLabel;
        VisualElement xpFill;
        Label challengeLabel;
        VisualElement challengeMeter;
        VisualElement challengeFill;
        Label shieldLabel;
        VisualElement shieldMeter;
        VisualElement shieldFill;
        Label order;
        Label feedback;
        VisualElement flash;
        VisualElement controls;
        int shownStreak = -1;
        int shownBest = -1;
        int shownOrbs = -1;
        int shownLevel = -1;
        int shownXp = -1;
        int shownCredits = -1;
        int shownShield = -1;
        float feedbackAge = float.PositiveInfinity;
        float flashAge = float.PositiveInfinity;
        float pulseAge = float.PositiveInfinity;
        float streakPunchAge = float.PositiveInfinity;
        float milestoneAge = float.PositiveInfinity;
        float controlsAge;
        float controlsShownFor;

        static DodgeHud()
        {
            for (int set = 0; set < EscapeKeys.Length; set++)
            {
                string keys = string.Empty;
                string words = string.Empty;
                int count = 0;
                for (int move = 0; move < MoveCount; move++)
                {
                    if ((set & (1 << move)) == 0) continue;
                    keys += (count > 0 ? " " : string.Empty) + MoveKeys[move];
                    words += (count > 0 ? " or " : string.Empty) + (count > 0 ? MoveNames[move].ToLowerInvariant() : MoveNames[move]);
                    count++;
                }

                EscapeKeys[set] = keys;
                EscapeWords[set] = count == MoveCount ? "Any move" : set == 0b1100 ? "Roll left or right" : words;
            }
        }

        /// <summary>Orbs on their way to the counter, earned but not counted on screen yet.</summary>
        public int FlyingOrbs { get; private set; }

        /// <summary>The Orb count the screen shows: the run's Orbs that have arrived at the counter.</summary>
        public int ShownOrbs => run != null ? run.Orbs - FlyingOrbs : 0;

        /// <summary>The outcome text on screen, empty when none is.</summary>
        public string FeedbackText => feedback != null && feedback.ClassListContains(FeedbackOnClass) ? feedback.text : string.Empty;

        /// <summary>Finds the display's parts and shows <paramref name="practice"/>. False when the layout is missing.</summary>
        public bool Bind(DodgeRun practice, DodgeStage drawn)
        {
            run = practice;
            stage = drawn;
            root = document != null ? document.rootVisualElement?.Q("dodgeHud") : null;
            if (root == null)
            {
                Debug.LogError("Squadra: Dodge Practice's display has no layout. Run Squadra > Build Dodge Practice Scene.", this);
                return false;
            }

            streakValue = root.Q<Label>("streakValue");
            bestValue = root.Q<Label>("bestValue");
            milestone = root.Q<Label>("milestone");
            orbValue = root.Q<Label>("orbValue");
            orbCounter = root.Q("orbCounter");
            orbIcon = root.Q("orbIcon");
            levelLabel = root.Q<Label>("levelLabel");
            xpLabel = root.Q<Label>("xpLabel");
            xpFill = root.Q("xpFill");
            challengeLabel = root.Q<Label>("challengeLabel");
            challengeMeter = root.Q("challengeMeter");
            challengeFill = root.Q("challengeFill");
            shieldLabel = root.Q<Label>("shieldLabel");
            shieldMeter = root.Q("shieldMeter");
            shieldFill = root.Q("shieldFill");
            order = root.Q<Label>("order");
            feedback = root.Q<Label>("feedback");
            flash = root.Q("flash");
            controls = root.Q("controls");
            for (int i = 0; i < hints.Length; i++)
            {
                hints[i] = root.Q("hint" + (DodgeLane)i);
                hintKeys[i] = hints[i]?.Q<Label>(className: "dodge-hint__key");
                hintMoves[i] = hints[i]?.Q<Label>(className: "dodge-hint__move");
            }

            VisualElement flightLayer = root.Q("flights");
            for (int i = 0; i < flights.Length; i++)
            {
                var flight = new VisualElement { pickingMode = PickingMode.Ignore };
                flight.AddToClassList("dodge-orb");
                flight.AddToClassList("dodge-orb--flying");
                flight.style.display = DisplayStyle.None;
                flightLayer.Add(flight);
                flights[i] = flight;
            }

            controlsAge = 0f;
            controlsShownFor = controlsAtStart;
            controls?.AddToClassList(ControlsOnClass);
            Refresh();
            return true;
        }

        /// <summary>Shows what an outcome earned, and sends an earned Orb on its way to the counter.</summary>
        public void Show(DodgeOutcome outcome)
        {
            if (root == null) return;

            switch (outcome.Result)
            {
                case DodgeResult.Dodged:
                    Say("+" + outcome.Xp + " XP", "dodge-feedback--dodge");
                    break;
                case DodgeResult.LastCallDodged:
                    Say("Last call +" + outcome.Xp + " XP", "dodge-feedback--orb");
                    Fly(stage.DartPoint);
                    break;
                case DodgeResult.Caught:
                    Say("Orb caught +" + outcome.Xp + " XP", "dodge-feedback--orb");
                    Fly(stage.DartPoint);
                    break;
                case DodgeResult.Hit:
                    milestoneAge = float.PositiveInfinity;
                    milestone?.RemoveFromClassList(MilestoneOnClass);
                    flashAge = 0f;
                    flash.AddToClassList(FlashOnClass);
                    if (outcome.BrokeShield)
                    {
                        RunOver();
                        CallOut("Shield down", MilestoneDownClass);
                        break;
                    }

                    Say("Hit! Streak reset", "dodge-feedback--hit");
                    controlsAge = 0f;
                    controlsShownFor = controlsAfterHit;
                    controls?.AddToClassList(ControlsOnClass);
                    break;
            }

            Celebrate(outcome);
        }

        /// <summary>The callout on screen, a streak milestone, a new best or a rush, empty when none is.</summary>
        public string CalloutText => milestone != null && milestone.ClassListContains(MilestoneOnClass) ? milestone.text : string.Empty;

        // Calls out a streak milestone, or beating the session's best, as an outcome reaches it; otherwise a rush it
        // cleared.
        void Celebrate(DodgeOutcome outcome)
        {
            if (outcome.NewBest) CallOut("New best streak", MilestoneBestClass);
            else if (outcome.Milestone > 0) CallOut("Streak " + outcome.Milestone, null);
            else if (outcome.RushCleared) CallOut("Rush cleared", MilestoneRushClass);
        }

        /// <summary>A rush is coming: called out where the milestones are.</summary>
        public void RushStarting()
        {
            CallOut("Rush", MilestoneRushClass);
        }

        /// <summary>
        /// A Dodge level reached, with the name of the orbit point it brings: called out where the milestones are,
        /// over a milestone or a cleared rush the same outcome reached.
        /// </summary>
        public void LevelUp(int level, string orbitPoint)
        {
            CallOut(string.IsNullOrEmpty(orbitPoint) ? "Level " + level : "Level " + level + " \u00B7 " + orbitPoint, MilestoneLevelClass);
        }

        /// <summary>
        /// The run is over: what the display was still saying and showing about flying it would be in the way of how it ends.
        /// </summary>
        public void RunOver()
        {
            feedback?.RemoveFromClassList(FeedbackOnClass);
            controls?.RemoveFromClassList(ControlsOnClass);
        }

        /// <summary>Takes the whole display off the screen, for good: there is no run to show.</summary>
        public void Hide()
        {
            if (root != null) root.style.display = DisplayStyle.None;
        }

        /// <summary>The order to abort practice, shown while it is spoken.</summary>
        public void ShowOrder(string text)
        {
            if (order == null) return;

            order.text = text;
            order.AddToClassList(OrderOnClass);
        }

        /// <summary>Takes the order off the screen.</summary>
        public void HideOrder()
        {
            order?.RemoveFromClassList(OrderOnClass);
        }

        void CallOut(string text, string look)
        {
            if (milestone == null) return;

            milestone.text = text;
            milestone.EnableInClassList(MilestoneBestClass, look == MilestoneBestClass);
            milestone.EnableInClassList(MilestoneRushClass, look == MilestoneRushClass);
            milestone.EnableInClassList(MilestoneLevelClass, look == MilestoneLevelClass);
            milestone.EnableInClassList(MilestoneDownClass, look == MilestoneDownClass);
            milestone.AddToClassList(MilestoneOnClass);
            milestoneAge = 0f;
        }

        /// <summary>Moves the display on by <paramref name="deltaTime"/> of the drill's time (none while paused) and shows the run as it stands.</summary>
        public void Tick(float deltaTime)
        {
            if (root == null) return;

            for (int i = 0; i < flights.Length; i++)
                if (flying[i])
                    Advance(i, deltaTime);

            feedbackAge += deltaTime;
            if (feedbackAge >= feedbackSeconds) feedback.RemoveFromClassList(FeedbackOnClass);
            flashAge += deltaTime;
            if (flashAge >= flashSeconds) flash.RemoveFromClassList(FlashOnClass);
            pulseAge += deltaTime;
            if (pulseAge >= pulseSeconds) orbCounter.RemoveFromClassList(CounterPulseClass);
            controlsAge += deltaTime;
            if (controlsAge >= controlsShownFor) controls?.RemoveFromClassList(ControlsOnClass);
            streakPunchAge += deltaTime;
            if (streakPunchAge >= streakPunchSeconds) streakValue.RemoveFromClassList(StreakUpClass);
            milestoneAge += deltaTime;
            if (milestoneAge >= milestoneSeconds) milestone?.RemoveFromClassList(MilestoneOnClass);

            Refresh();
            PlaceHints();
        }

        void Say(string text, string kind)
        {
            feedback.text = text;
            feedback.RemoveFromClassList("dodge-feedback--dodge");
            feedback.RemoveFromClassList("dodge-feedback--orb");
            feedback.RemoveFromClassList("dodge-feedback--hit");
            feedback.AddToClassList(kind);
            feedback.AddToClassList(FeedbackOnClass);
            feedbackAge = 0f;
        }

        // ------------------------------------------------------------------ Orb flights

        void Fly(Vector3 from)
        {
            FlyingOrbs++;
            for (int i = 0; i < flights.Length; i++)
            {
                if (flying[i]) continue;

                flying[i] = true;
                flightAges[i] = 0f;
                flightStarts[i] = ToPanel(from);
                flights[i].style.display = DisplayStyle.Flex;
                Advance(i, 0f);
                return;
            }

            Arrive(); // more at once than there are flights: counted at once
        }

        void Advance(int index, float deltaTime)
        {
            flightAges[index] += deltaTime;
            float t = Mathf.Clamp01(flightAges[index] / flightSeconds);
            if (t >= 1f)
            {
                flying[index] = false;
                flights[index].style.display = DisplayStyle.None;
                Arrive();
                return;
            }

            // Eased toward the counter, rising in an arc on the way.
            Rect target = orbIcon.worldBound;
            Vector2 end = root.WorldToLocal(target.center);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            Vector2 position = Vector2.LerpUnclamped(flightStarts[index], end, eased);
            position.y -= Mathf.Sin(t * Mathf.PI) * flightArc;
            VisualElement flight = flights[index];
            flight.style.left = position.x;
            flight.style.top = position.y;
            float size = Mathf.Lerp(1.4f, 1f, eased);
            flight.style.scale = new Scale(new Vector2(size, size));
        }

        void Arrive()
        {
            FlyingOrbs--;
            pulseAge = 0f;
            orbCounter.AddToClassList(CounterPulseClass);
        }

        // ------------------------------------------------------------------ the numbers and hints

        void Refresh()
        {
            if (run.Streak != shownStreak)
            {
                // Up from where it was, it punches up; a hit's reset only drops back.
                if (run.Streak > shownStreak && shownStreak >= 0)
                {
                    streakValue.AddToClassList(StreakUpClass);
                    streakPunchAge = 0f;
                }

                shownStreak = run.Streak;
                streakValue.text = shownStreak.ToString();
                int step = run.Tuning.StreakMilestone;
                streakValue.EnableInClassList(StreakWarmClass, step > 0 && shownStreak >= step);
                streakValue.EnableInClassList(StreakHotClass, !run.ShowsHelp);
            }

            int best = run.Progress.BestStreak;
            if (best != shownBest && bestValue != null)
            {
                shownBest = best;
                bestValue.text = best > 0 ? "Best " + best : string.Empty;
            }

            int orbs = ShownOrbs;
            if (orbs != shownOrbs)
            {
                shownOrbs = orbs;
                orbValue.text = orbs.ToString();
            }

            DodgeProgress progress = run.Progress;
            if (progress.Level != shownLevel || progress.CurrentXp != shownXp)
            {
                shownLevel = progress.Level;
                shownXp = progress.CurrentXp;
                DodgeLevel level = run.Level;
                levelLabel.text = "Dodge level " + level.Number;
                xpLabel.text = level.IsLast ? level.CurrentXp + " XP" : level.CurrentXp + " / " + level.XpNeededToNextLevel + " XP";
                xpFill.style.width = Length.Percent((float)(level.Progress * 100d));
            }

            int energy = run.ShieldEnergy;
            if (energy != shownShield && shieldLabel != null)
            {
                shownShield = energy;
                shieldLabel.text = energy + "%";
                shieldFill.style.width = Length.Percent(energy);
                shieldMeter.EnableInClassList(ShieldLowClass, energy <= LowShield && energy > CriticalShield);
                shieldMeter.EnableInClassList(ShieldCriticalClass, energy <= CriticalShield);
            }

            if (progress.ChallengeCredits != shownCredits)
            {
                shownCredits = progress.ChallengeCredits;
                int target = run.Tuning.ChallengeTarget;
                challengeLabel.text = shownCredits >= target
                    ? "Complete " + shownCredits + " / " + target
                    : shownCredits + " / " + target;
                challengeMeter.EnableInClassList("dodge-meter--complete", shownCredits >= target);
                challengeFill.style.width = Length.Percent(Mathf.Clamp01((float)shownCredits / target) * 100f);
            }
        }

        // Each hint stands beside its lane and shows what is coming down it: for a threat, the keys that
        // escape it, and its crossfire partner too. From a long enough streak on, they all stay hidden.
        void PlaceHints()
        {
            bool helping = run.ShowsHelp;
            for (int lane = 0; lane < hints.Length; lane++)
            {
                VisualElement hint = hints[lane];
                if (hint == null) continue;

                Vector2 at = ToPanel(stage.HintPoint((DodgeLane)lane));
                hint.style.left = at.x;
                hint.style.top = at.y;

                Incoming incoming = helping ? FirstIn((DodgeLane)lane) : null;
                int escapes = incoming != null && incoming.IsThreat ? EscapesOf(incoming) : 0;
                if (escapes != hintEscapes[lane] && escapes != 0)
                {
                    hintEscapes[lane] = escapes;
                    hintKeys[lane].text = EscapeKeys[escapes];
                    hintMoves[lane].text = EscapeWords[escapes];
                }

                // 0 quiet, 1 a threat on its way, 2 one in its last call, 3 an Orb on its way.
                int state = incoming == null ? 0 : !incoming.IsThreat ? 3 : incoming.InLastCallAt(run.Time) ? 2 : 1;
                if (state == hintStates[lane]) continue;

                hintStates[lane] = state;
                hint.EnableInClassList(HintCueClass, state == 1);
                hint.EnableInClassList(HintWindowClass, state == 2);
                hint.EnableInClassList(HintOrbClass, state == 3);
            }
        }

        // The first launch in flight down a lane, the next to reach the Dart along it. Indexed rather than
        // enumerated: an interface's enumerator would allocate every frame.
        Incoming FirstIn(DodgeLane lane)
        {
            for (int i = 0; i < run.InFlight.Count; i++)
                if (run.InFlight[i].Lane == lane)
                    return run.InFlight[i];
            return null;
        }

        static int EscapesOf(Incoming incoming)
        {
            int set = 0;
            Incoming partner = incoming.Partner;
            for (int move = 0; move < MoveCount; move++)
            {
                DodgeManoeuvre manoeuvre = DodgeControls.Moves[move];
                if (incoming.EscapedBy(manoeuvre) && (partner == null || partner.EscapedBy(manoeuvre)))
                    set |= 1 << move;
            }

            return set;
        }

        Vector2 ToPanel(Vector3 world)
        {
            IPanel panel = root.panel;
            Camera camera = stage.View;
            if (panel == null || camera == null) return Vector2.zero;

            Vector2 onPanel = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, camera);
            return root.WorldToLocal(onPanel);
        }
    }
}
