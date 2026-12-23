using System.Collections.Generic;
using Squadra.DodgePractice;
using Squadra.Pause;
using Squadra.Training;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace Squadra
{
    /// <summary>
    /// Plays the Dodge Practice scene: a fresh <see cref="DodgeRun"/> on every entry, on the session's progress
    /// (<see cref="DodgeSession"/>), drawn by the <see cref="DodgeStage"/>, shown on the <see cref="DodgeHud"/> and
    /// heard through <see cref="DodgeSounds"/>. WASD and the arrow keys go to the run as presses and releases; the
    /// run decides what they do.
    ///
    /// The drill keeps its own pace: it runs on real time whatever the Game Speed in Settings, and never starts the
    /// game clock's run. The Pause Menu button and Escape open the shared <see cref="PauseMenu"/>, without Restart:
    /// a run lasts until the Dart's shield is gone, and a fresh one begins from the end screen or by leaving practice and
    /// entering it again. Paused, manoeuvres, threats, launches, Orb
    /// flights and sounds stand still, the music plays at half its level and the arrow keys belong to the menu;
    /// Resume carries on from the same moment. Back to Base ends the run, lets the Dart be seen flying away and opens the
    /// base; what the run earned toward the Dodge level and the challenge stays with the session.
    ///
    /// A last-call dodge slows the whole drill for a moment, its threats, moves, effects and the display's
    /// animations alike, the earned Orb's flight to the counter included, and lets it speed back up: the near
    /// miss is seen, and the screen's grade cools and drains with it (<see cref="DodgeGrade"/>). A hit stops it dead
    /// for an instant and jolts the grade, so the impact lands. Either way
    /// the run's own clock keeps every rule as it is; only real time is stretched.
    ///
    /// The hit that breaks the shield ends the run: its time goes on for the ending to play out
    /// (<see cref="DodgeEnding"/>), and once the Dart has flown away the end screen (<see cref="DodgeEndScreen"/>) offers
    /// to practice again or to leave. The pause menu can hold the ending too, but not the end screen, which has the same
    /// ways out. Failing grounds the player for a while (<see cref="Grounding"/>), in real time from the moment the
    /// shield broke, and no run starts before they may fly another Dart: the end screen counts the wait down, and entering
    /// practice meanwhile brings up only that screen, over a range with no Dart in it.
    ///
    /// A rush is called out and heard as it comes, and while it lasts the world takes on the rush's look, eased in
    /// and out on the drill's time: the dust draws out, the view widens and the grade closes a cool edge in. It
    /// eases out once the rush's last threat has passed.
    ///
    /// The drill flies on the home base's range: training drones fire its launches (<see cref="TrainingDrones"/>), each
    /// Dodge level is a point of the base's orbit round its world (<see cref="DodgeOrbit"/>), and the base's traffic
    /// grows with the level (<see cref="DodgeTraffic"/>). A run starts at its level's orbit point; reaching a level
    /// calls it out, with the point's name and a fanfare, and the world glides on to the next.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgePracticeRun : MonoBehaviour, IPausableRun
    {
        static readonly Key[] KeyOf =
        {
            Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.LeftArrow, Key.DownArrow, Key.RightArrow,
        };

        [SerializeField] DodgePracticeTuning tuning;
        [SerializeField] DodgeStage stage;
        [SerializeField] DodgeEffects effects;
        [SerializeField] DodgeScenery scenery;
        [SerializeField] DodgeOrbit orbit;
        [SerializeField] TrainingDrones drones;
        [SerializeField] DodgeTraffic traffic;
        [SerializeField] DodgeHud hud;
        [SerializeField] DodgeSounds sounds;
        [SerializeField] DodgeGrade grade;
        [SerializeField] DodgeEnding ending;
        [SerializeField] DodgeEndScreen endScreen;
        [SerializeField] PauseMenu pauseMenu;
        [Tooltip("Seeds the launches: the same seed gives the same lanes and Orbs. 0 draws a new seed for every run.")]
        [SerializeField] int seed;
        [Tooltip("How fast the drill runs at the slowest of a last-call dodge's slow motion; 1 leaves it out.")]
        [SerializeField, Range(0.05f, 1f)] float lastCallSlowdown = 0.3f;
        [Tooltip("Real seconds a last-call dodge's slow motion lasts, easing back to full speed.")]
        [SerializeField] float lastCallSlowSeconds = 0.45f;
        [Tooltip("Real seconds the drill stands still as a hit lands; 0 leaves it out.")]
        [SerializeField] float hitStopSeconds = 0.07f;
        [Tooltip("Seconds of the drill a rush's look takes to come in, and to go once its last threat has passed.")]
        [SerializeField] float rushLookSeconds = 0.8f;

        DodgeRun run;
        bool menuOpen;
        bool running;
        bool quitting; // the player has quit, and the Dart flies away before the menu opens
        bool leaving;
        float slowLeft;
        float stopLeft;
        float rushLook;
        int level;
        float shieldLeft = 1f; // the shield's energy after the last hit, 1 for a whole one
        double lasted;
        bool ended;
        bool grounded;

        /// <summary>The run being played.</summary>
        public DodgeRun Run => run;

        public DodgeStage Stage => stage;

        public DodgeHud Hud => hud;

        public DodgeSounds Sounds => sounds;

        /// <summary>True while the pause menu holds the run.</summary>
        public bool MenuOpen => menuOpen;

        /// <summary>False once the run has ended or is on its way out: there is nothing left to pause.</summary>
        public bool CanPause => running && !quitting && !leaving && !ended;

        bool IPausableRun.OffersRestart => false;

        bool IPausableRun.LeadsToBase => true;

        bool IPausableRun.HasResultsBackdrop => false;

        void Awake()
        {
            if (tuning == null || stage == null || hud == null || sounds == null)
            {
                Debug.LogError("Squadra: Dodge Practice is missing its tuning, stage, display or sounds. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            DodgeTuning rules = tuning.ToRules();
            IReadOnlyList<string> problems = rules.Problems();
            foreach (string problem in problems)
                Debug.LogWarning("Squadra: Dodge Practice's tuning: " + problem, tuning);

            int launchSeed = seed != 0 ? seed : Random.Range(1, int.MaxValue);
            run = new DodgeRun(rules, DodgeSession.ProgressWith(rules.XpPerLevel), new RandomLaunches(launchSeed));
            stage.Build(rules);
            if (scenery != null) scenery.Build(stage);
            if (traffic != null) traffic.Build(stage);
            if (drones != null) drones.Build(stage, run);
            level = run.Level.Number;
            if (orbit != null) orbit.Build(level);
            run.ManoeuvreStarted += OnManoeuvre;
            run.PressDropped += OnPressDropped;
            run.Launched += OnLaunched;
            run.Resolved += OnResolved;
            run.RushStarting += OnRushStarting;
            hud.Bind(run, stage);
            if (pauseMenu == null)
                Debug.LogError("Squadra: Dodge Practice has no pause menu. Run Squadra > Build Dodge Practice Scene.", this);

            MusicPlayer.PlayMission(epicMusic: false);
            running = true;
            if (DodgeSession.Grounding.SecondsLeft(TrainingClock.Now) > 0) StayGrounded();
        }

        // By now the screen's layout is there, which it need not be as this wakes.
        void Start()
        {
            if (grounded) ShowEndScreen(null);
        }

        void OnManoeuvre(DodgeManoeuvre manoeuvre)
        {
            sounds.Manoeuvre(manoeuvre);
            stage.Manoeuvre(manoeuvre);
        }

        // Seen from where its drone fires it on.
        void OnLaunched(Incoming incoming)
        {
            stage.Launch(incoming, drones != null ? drones.ShotStart(incoming) : (float)incoming.SpawnDistance);
        }

        void OnPressDropped(DodgeManoeuvre manoeuvre)
        {
            sounds.Dropped();
        }

        void OnRushStarting()
        {
            hud.RushStarting();
            sounds.RushStarting();
        }

        void OnResolved(DodgeOutcome outcome)
        {
            stage.Resolve(outcome);
            hud.Show(outcome);
            if (outcome.EarnedOrb) sounds.OrbEarned();
            if (outcome.Milestone > 0 || outcome.NewBest) sounds.Milestone();
            if (outcome.RushCleared) sounds.RushCleared();
            if (run.Level.Number > level) LevelUp(run.Level.Number);
            if (outcome.Result == DodgeResult.Hit)
            {
                float strength = DodgeShots.StrengthOf(outcome.Incoming);
                float left = (float)outcome.ShieldEnergy / DodgeTuning.FullShield;
                sounds.Hit(outcome.Incoming.Lane, strength);
                if (ShieldWear.TurnedUnsteady(shieldLeft, left)) sounds.ShieldTurnedLow(strength);
                shieldLeft = left;
                stopLeft = hitStopSeconds;
                if (grade != null) grade.Hit();
                if (outcome.BrokeShield) ShieldBroke();
            }
            else if (outcome.Result == DodgeResult.Dodged) sounds.Dodged(outcome.Incoming.Lane);
            else if (outcome.Result == DodgeResult.LastCallDodged)
            {
                sounds.NearMiss(outcome.Incoming.Lane);
                slowLeft = lastCallSlowSeconds;
            }
        }

        // The last of the shield is gone, and the run with it.
        void ShieldBroke()
        {
            lasted = run.Time;
            // From here on rather than from the end screen, so leaving during the ending does not get round the wait.
            DodgeSession.Grounding.Begin(TrainingClock.Now, run.Tuning.GroundedSeconds);
            sounds.ShieldBroke();
            if (drones != null) drones.CallOff();
            if (ending != null) ending.Begin(stage, hud, sounds);
        }

        // The Dart is away: what the run came to, and the ways on from here.
        void End()
        {
            ended = true;
            ShowEndScreen(run);
        }

        // Without the screen there would be no way on, so practice is left.
        void ShowEndScreen(DodgeRun finished)
        {
            if (endScreen == null || !endScreen.Show(finished, lasted, DodgeSession.Grounding, PracticeAgain, BackToMenu)) BackToMenu();
        }

        // Entered while the player is still grounded: there is no Dart to fly, so the run never begins.
        void StayGrounded()
        {
            grounded = true;
            ended = true;
            stage.StayAway();
            hud.Hide();
        }

        // A fresh run on the session's progress, as entering practice again gives.
        void PracticeAgain()
        {
            if (leaving) return;

            leaving = true;
            Scene scene = gameObject.scene;
#if UNITY_EDITOR
            // Until practice is among the build's scenes, only the editor plays it, and has its own way to load it.
            if (scene.buildIndex < 0 || scene.buildIndex >= SceneManager.sceneCountInBuildSettings)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(scene.name);
        }

        // A level reached: called out with the orbit point it brings, and the world glides there.
        void LevelUp(int reached)
        {
            level = reached;
            hud.LevelUp(level, orbit != null ? orbit.NameAt(level) : null);
            sounds.LevelUp();
            if (orbit != null) orbit.Glide(level);
        }

        void Update()
        {
            ReadKeys();

            // Under the pause menu the drill's time stands still and nothing it shows moves.
            float realTime = menuOpen ? 0f : Time.unscaledDeltaTime;
            float rate = menuOpen || stopLeft > 0f ? 0f : SlowMotion();
            stopLeft = Mathf.Max(0f, stopLeft - realTime);
            slowLeft = Mathf.Max(0f, slowLeft - realTime);
            float deltaTime = realTime * rate;
            if (!grounded) run.Advance(deltaTime);
            stage.Show(run);
            if (drones != null) drones.Show(run);
            // The world flies past at the pace new threats are launched at.
            float pace = 1f;
            if (scenery != null)
            {
                scenery.Advance(deltaTime, (float)(run.NextSpeed / run.Tuning.BaseSpeed));
                pace = scenery.Pace;
            }

            float rushTarget = RushUnderWay() ? 1f : 0f;
            rushLook = Mathf.MoveTowards(rushLook, rushTarget, rushLookSeconds > 0f ? deltaTime / rushLookSeconds : 1f);
            if (orbit != null) orbit.Advance(deltaTime);
            if (traffic != null) traffic.Advance(deltaTime, level);

            // The stage draws the next frame at this pace: the view widens with it.
            stage.WorldPace = pace;
            stage.Rush = rushLook;
            if (effects != null) effects.Flow(deltaTime, rate, pace, rushLook);
            // The grade follows the slow motion as it eases back, and a hit's jolt runs on real time, through the
            // hit-stop; both hold still under the pause menu.
            if (grade != null)
                grade.Show(realTime, lastCallSlowdown < 1f ? (1f - SlowMotion()) / (1f - lastCallSlowdown) : 0f, rushLook);
            sounds.Flow(deltaTime, rushLook, run.Streak);
            hud.Tick(deltaTime);
            if (ending == null || ended) return;

            ending.Advance(deltaTime);
            // Whoever quit goes to the base from here, not to the end screen.
            if (ending.Finished && !quitting) End();
        }

        // True while a rush is coming or under way: announced, or with threats it launched still on their way.
        // Indexed rather than enumerated: an interface's enumerator would allocate every frame.
        bool RushUnderWay()
        {
            if (run.Rushing) return true;

            IReadOnlyList<Incoming> inFlight = run.InFlight;
            for (int i = 0; i < inFlight.Count; i++)
                if (inFlight[i].Rush > 0)
                    return true;
            return false;
        }

        // How fast the drill runs now: slowed after a last-call dodge, easing back to full speed.
        float SlowMotion()
        {
            if (slowLeft <= 0f || lastCallSlowSeconds <= 0f) return 1f;

            float through = 1f - slowLeft / lastCallSlowSeconds;
            return Mathf.Lerp(lastCallSlowdown, 1f, through * through);
        }

        // A press reaches the run at the start of the frame after it happened. Under the pause menu the keys are the
        // menu's: a key that goes down there is only held, and must come up before it can start a manoeuvre.
        void ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            for (int i = 0; i < KeyOf.Length; i++)
            {
                var key = (DodgeKey)i;
                KeyControl control = keyboard[KeyOf[i]];
                if (control.wasPressedThisFrame)
                {
                    if (menuOpen || !CanPause) run.Hold(key);
                    else run.Press(key);
                }

                if (control.wasReleasedThisFrame) run.Release(key);
            }
        }

        void OnDestroy()
        {
            // However the scene goes, the music carries on at its own level.
            if (menuOpen) MusicPlayer.SetPaused(false);
            menuOpen = false;
            running = false;
        }

        // ------------------------------------------------------------------ the pause menu

        bool IPausableRun.SetPaused(bool value)
        {
            if (value == menuOpen) return false;
            if (value && !CanPause) return false;

            menuOpen = value;
            MusicPlayer.SetPaused(value);
            sounds.SetPaused(value);
            return true;
        }

        // Never offered: practice starts over by leaving it and entering again.
        void IPausableRun.Restart()
        {
        }

        public QuitPrompt QuitPromptFor(QuitDestination destination)
        {
            return QuitPrompt.ForPractice(destination);
        }

        // The drill carries on without the pause menu for the Dart to be seen flying away. Quitting while the shield's
        // breaking plays out skips to the same.
        float IPausableRun.PlayOut()
        {
            if (ending == null || !CanPause) return 0f;

            ((IPausableRun)this).SetPaused(false);
            quitting = true;
            if (!run.Over)
            {
                run.Leave();
                stage.CallOff();
                if (drones != null) drones.CallOff();
                hud.RunOver();
            }

            return ending.LeaveNow(stage, hud, sounds);
        }

        /// <summary>Ends the run and opens the base. What it earned is already the session's.</summary>
        public void BackToMenu()
        {
            if (leaving) return;

            leaving = true;
            MusicPlayer.SetPaused(false);
            BaseArrival.ReturnFrom(gameObject.scene.path);
        }

        /// <summary>Closes the game from practice.</summary>
        public void QuitToDesktop()
        {
            leaving = true;
            MainMenu.QuitApplication();
        }
    }
}
