using System;
using System.Globalization;
using Squadra.DodgePractice;
using Squadra.Menus;
using Squadra.Simulation;
using Squadra.Training;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// What Dodge Practice shows once the Dart has flown away: that practice has failed, what the run came to, how long
    /// the player is grounded, and the Practice Again and Back to Menu actions, in the look of the mission results.
    /// Practice Again stays locked until they may fly another Dart, and then the panel says so and gives it the focus. The
    /// panel takes no input before it has been up for a moment, so a key meant for the drill cannot pick an action, and
    /// calls back once, after a short fade.
    /// </summary>
    public sealed class DodgeEndScreen : MonoBehaviour
    {
        const string HiddenClass = "hidden";
        const string ShownClass = "results--shown";
        const string FadeClass = "fade--on";
        const string ClearedClass = "dodge-end--cleared";

        [SerializeField] UIDocument document;
        [Tooltip("Optional. Plays the menu's hover, select and back cues.")]
        [SerializeField] MenuAudio sounds;
        [Tooltip("Seconds the panel is up before it takes input.")]
        [SerializeField] float readySeconds = 0.6f;
        [Tooltip("Seconds the screen fades to black before the action picked is carried out.")]
        [SerializeField] float fadeSeconds = 0.35f;

        VisualElement root;
        VisualElement panel;
        VisualElement fade;
        Button againButton;
        Button menuButton;
        Label waitTime;
        VisualElement waitFill;
        MenuNavigation navigation;
        Grounding grounding;
        Action again;
        Action backToMenu;
        Action picked;
        float age;
        float fadeAge;
        int shownSecondsLeft;
        bool entered;
        bool ready;

        /// <summary>True once the panel is up.</summary>
        public bool Visible { get; private set; }

        /// <summary>True once the panel takes input.</summary>
        public bool Ready => ready;

        /// <summary>True while the player is grounded, so practice cannot be repeated yet.</summary>
        public bool Waiting => shownSecondsLeft > 0;

        /// <summary>
        /// Puts up what <paramref name="run"/>, which lasted <paramref name="seconds"/>, came to, or, with no run, only
        /// that the player is still grounded; and how long <paramref name="wait"/> has left, in real time.
        /// <paramref name="onAgain"/> or <paramref name="onMenu"/> is called once, for the action the player picks.
        /// False when the layout is missing, so nothing can be picked.
        /// </summary>
        public bool Show(DodgeRun run, double seconds, Grounding wait, Action onAgain, Action onMenu)
        {
            root = document != null ? document.rootVisualElement?.Q("dodgeEnd") : null;
            if (root == null)
            {
                Debug.LogError("Squadra: Dodge Practice's end screen has no layout. Run Squadra > Build Dodge Practice Scene.", this);
                return false;
            }

            grounding = wait;
            again = onAgain;
            backToMenu = onMenu;
            panel = root.Q("dodgeEndPanel");
            fade = root.Q("dodgeEndFade");
            againButton = root.Q<Button>("againButton");
            menuButton = root.Q<Button>("menuButton");
            waitTime = root.Q<Label>("waitTime");
            waitFill = root.Q("waitFill");
            if (run != null)
            {
                root.Q<Label>("streakResult").text = run.LongestStreak.ToString(CultureInfo.InvariantCulture);
                root.Q<Label>("orbsResult").text = run.Orbs.ToString(CultureInfo.InvariantCulture);
                root.Q<Label>("xpResult").text = "+" + run.Xp.ToString(CultureInfo.InvariantCulture);
                root.Q<Label>("timeResult").text = MatchClock.Format(seconds);
            }
            else
            {
                root.Q<Label>("endHeading").text = "Practice Closed";
                root.Q("endStats").AddToClassList(HiddenClass);
            }

            // With nothing to wait for, the panel shows no meter and Practice Again is open from the start.
            shownSecondsLeft = grounding.SecondsLeft(TrainingClock.Now);
            root.Q("waitMeter").EnableInClassList(HiddenClass, !Waiting);
            againButton.SetEnabled(!Waiting);
            if (Waiting)
            {
                root.Q<Label>("endMessage").text = "You can try again when the next Dart is ready.";
                ShowWait();
            }

            againButton.clicked += () => Pick(again, false);
            menuButton.clicked += () => Pick(backToMenu, true);

            navigation = new MenuNavigation(sounds)
            {
                Accepting = () => ready && picked == null,
                WhenLost = FirstAction,
                PressMovesFocus = target => target is Button,
            };
            navigation.Attach(root, root);
            navigation.AddLine(MenuAxis.Row, true, againButton, menuButton);
            navigation.SetKeyboard(false);
            root.RemoveFromClassList(HiddenClass);
            Visible = true;
            return true;
        }

        // Where the focus goes unasked: practicing again, once it can be.
        Button FirstAction() => Waiting ? menuButton : againButton;

        // The time left and how much of the wait has passed, written only as the second shown changes.
        void ShowWait()
        {
            waitTime.text = MatchClock.Format(shownSecondsLeft);
            waitFill.style.width = Length.Percent((float)grounding.Passed(TrainingClock.Now) * 100f);
        }

        void CountDown()
        {
            int left = grounding.SecondsLeft(TrainingClock.Now);
            if (left == shownSecondsLeft) return;

            shownSecondsLeft = left;
            ShowWait();
            if (!Waiting) Cleared();
        }

        // The player may fly again: the panel says so and practice can be repeated.
        void Cleared()
        {
            root.AddToClassList(ClearedClass);
            root.Q<Label>("endHeading").text = "Cleared to Fly";
            root.Q<Label>("endMessage").text = "A Dart is ready for you.";
            waitTime.text = "Ready";
            againButton.SetEnabled(true);
            if (ready) FirstAction().Focus();
        }

        void Pick(Action action, bool back)
        {
            if (!ready || picked != null) return;

            picked = action;
            if (sounds != null)
            {
                if (back) sounds.Back();
                else sounds.Select();
            }

            // The cover also keeps the pointer off the buttons.
            fade.pickingMode = PickingMode.Position;
            fade.AddToClassList(FadeClass);
        }

        void Update()
        {
            if (!Visible) return;

            // The entrance starts a frame after the panel has been laid out transparent.
            if (!entered && age > 0f)
            {
                entered = true;
                panel.AddToClassList(ShownClass);
            }

            age += Time.unscaledDeltaTime;
            if (!ready && age >= readySeconds)
            {
                ready = true;
                navigation.SetKeyboard(true);
                FirstAction().Focus();
            }

            if (picked == null)
            {
                if (Waiting) CountDown();
                if (ready) navigation.NoticeKeys();
                return;
            }

            fadeAge += Time.unscaledDeltaTime;
            if (fadeAge < fadeSeconds) return;

            Visible = false;
            picked();
        }
    }
}
