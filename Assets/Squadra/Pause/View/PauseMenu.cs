using System;
using Squadra.Menus;
using Squadra.Pause;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The pause menu of a mission, a sandbox run or Dodge Practice: Paused above Resume, Restart (for a run
    /// that offers it), Settings, the way out (Back to Base or Quit to Menu) and Quit to Desktop, the shared
    /// Settings screen, and the confirmation dialog. The Pause Menu button and Escape open it even over a result.
    /// Escape backs out of it one step at a time. It asks the run
    /// (<see cref="IPausableRun"/>: the mission's game controller, the sandbox run or the practice run) to freeze and
    /// release itself, for the text of a quit confirmation, or none, and to carry out a confirmed restart or quit, which
    /// it may first play its way out for, seen without the menu;
    /// <see cref="PauseFlow"/> decides where each press leads. The menu's scrim dims the battlefield and
    /// its controls in all scenes that use this menu; Settings sits on the menus' wallpaper, as it does in
    /// the main menu.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour, IDialogHost
    {
        const string HiddenClass = "hidden";
        const string ActiveScreenClass = "screen--active";
        const string FadeClass = "fade--on";
        const string ScrimOnClass = "pause-scrim--on";
        const string ScrimInstantClass = "pause-scrim--instant";
        const string WallpaperOnClass = "pause-wallpaper--on";
        const string PopupClass = "unity-base-dropdown";
        const long LeaveFadeMilliseconds = 350;

        [SerializeField] UIDocument document;
        [SerializeField] MenuAudio sounds;
        [Tooltip("The run this menu pauses: the mission's game controller, the sandbox run or the practice run.")]
        [SerializeField] MonoBehaviour game;

        // Replaced in Start by one that knows whether the run offers Restart.
        PauseFlow flow = new PauseFlow();

        IPausableRun run;

        VisualElement root;
        VisualElement menuScreen;
        VisualElement settingsScreen;
        VisualElement fade;
        VisualElement scrim;
        VisualElement wallpaper;
        VisualElement toolbar;
        Label heading;
        MenuTooltip tooltips;
        Button[] buttons;
        SettingsScreen settings;
        MenuDialog dialog;

        bool popupWasOpen;
        bool playingOut;
        MenuNavigation navigation;

        /// <summary>The pause screen in front, or <see cref="PauseScreen.Closed"/> while the mission runs.</summary>
        public PauseScreen Screen => flow.Screen;

        /// <summary>True from the moment the menu opens until the mission is resumed.</summary>
        public bool IsOpen => flow.IsOpen;

        /// <summary>True once a quit has been confirmed and the mission is on its way out.</summary>
        public bool Leaving => flow.Leaving;

        public bool DialogOpen => dialog != null && dialog.IsOpen;
        public string DialogTitle => dialog != null ? dialog.Title : string.Empty;
        public string DialogMessage => dialog != null ? dialog.Message : string.Empty;
        public string HeadingText => heading != null ? heading.text : string.Empty;

        /// <summary>
        /// True while the keyboard is the input in use, false while the mouse is. The focused control is
        /// highlighted either way; the mouse moves the focus to the control it points at.
        /// </summary>
        public bool KeyboardMode => navigation != null && navigation.Keyboard;

        /// <summary>The root menu action that has the keyboard focus, or null when none has.</summary>
        public PauseAction? FocusedAction
        {
            get
            {
                Focusable focused = root?.focusController?.focusedElement;
                if (focused == null || buttons == null) return null;
                for (int i = 0; i < buttons.Length; i++)
                    if (focused == buttons[i]) return (PauseAction)i;
                return null;
            }
        }

        /// <summary>True while the dialog's Cancel button has the keyboard focus.</summary>
        public bool CancelFocused => DialogOpen && root.focusController?.focusedElement == dialog.CancelButton;

        /// <summary>True when one of the battlefield toolbar's controls takes the pointer.</summary>
        public bool IsPointerOverToolbar()
        {
            IPanel panel = toolbar?.panel;
            Pointer pointer = Pointer.current;
            if (panel == null || pointer == null || !toolbar.enabledInHierarchy) return false;

            Vector2 screen = pointer.position.ReadValue();
            Vector2 local = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, UnityEngine.Screen.height - screen.y));
            VisualElement picked = panel.Pick(local);
            return picked != null && toolbar.Contains(picked);
        }

        /// <summary>True when the screen can be seen right now. A screen under an open dialog cannot.</summary>
        public bool IsShowing(PauseScreen screen)
        {
            VisualElement element = screen == PauseScreen.Menu ? menuScreen
                : screen == PauseScreen.Settings ? settingsScreen
                : null;
            return element != null && IsOpen && !element.ClassListContains(HiddenClass);
        }

        // ------------------------------------------------------------------ player actions

        /// <summary>
        /// What one press of Escape does: opens the pause menu, or takes one step back out of it. Returns
        /// the step taken. <paramref name="usedByControl"/> is true when a control such as an open
        /// dropdown list has already used the press.
        /// </summary>
        public EscapeStep PressEscape(bool usedByControl = false)
        {
            if (root == null) return EscapeStep.None;
            if (!flow.IsOpen && !run.CanPause) return EscapeStep.None;

            EscapeStep step = flow.Escape(usedByControl, DialogOpen);
            switch (step)
            {
                case EscapeStep.Open:
                    ShowOpenMenu(true);
                    break;
                case EscapeStep.Resume:
                    sounds.Back();
                    Close();
                    break;
                case EscapeStep.LeaveSettings:
                    sounds.Back();
                    Refresh();
                    MenuFocus.Soon(root, ButtonOf(PauseAction.Settings));
                    break;
                case EscapeStep.CancelDialog:
                    dialog.Cancel(true);
                    break;
            }

            return step;
        }

        void OpenFromButton()
        {
            if (!run.CanPause || !flow.Open()) return;

            sounds.Select();
            ShowOpenMenu(false);
        }

        void ShowOpenMenu(bool keyboard)
        {
            run.SetPaused(true);
            navigation.SetKeyboard(keyboard);
            Refresh();
            MenuFocus.Soon(root, ButtonOf(PauseFlow.InitialFocus));
        }

        /// <summary>
        /// What activating one of the root menu's buttons does. Returns false, and does nothing, unless
        /// the root menu is the screen in use.
        /// </summary>
        public bool Activate(PauseAction action)
        {
            if (root == null || flow.Leaving || DialogOpen || flow.Screen != PauseScreen.Menu) return false;
            if (!flow.Offers(action)) return false;

            switch (action)
            {
                case PauseAction.Resume:
                    if (!flow.Resume()) return false;
                    sounds.Select();
                    Close();
                    return true;
                case PauseAction.Restart:
                    ShowDialog("Restart?", _ => "The current run will start over.", Restart, null,
                        MenuIconKind.Restart, ActionColor.Teal);
                    return true;
                case PauseAction.Settings:
                    if (!flow.OpenSettings()) return false;
                    sounds.Select();
                    settings.Open();
                    Refresh();
                    MenuFocus.Soon(root, settings.DefaultFocus);
                    return true;
                case PauseAction.QuitToMenu:
                    AskToQuit(QuitDestination.Menu);
                    return true;
                default:
                    AskToQuit(QuitDestination.Desktop);
                    return true;
            }
        }

        /// <summary>
        /// What the Settings screen's Back button does: returns to the root pause menu. The mission
        /// stays paused. With a dialog open it cancels the dialog instead, like Escape.
        /// </summary>
        public void Back()
        {
            if (root == null || flow.Leaving) return;

            if (DialogOpen)
            {
                dialog.Cancel(true);
                return;
            }

            if (!flow.LeaveSettings()) return;

            sounds.Back();
            Refresh();
            MenuFocus.Soon(root, ButtonOf(PauseAction.Settings));
        }

        /// <summary>What a dialog's Confirm button does.</summary>
        public void ConfirmDialog()
        {
            if (DialogOpen) dialog.Confirm();
        }

        /// <summary>What a dialog's Cancel button does.</summary>
        public void CancelDialog()
        {
            if (DialogOpen) dialog.Cancel(true);
        }

        /// <summary>Shows one of the Settings categories: 0 General, 1 Graphics, 2 Sound, 3 Camera.</summary>
        public void ShowSettingsTab(int index)
        {
            if (flow.Screen == PauseScreen.Settings && !DialogOpen && !flow.Leaving) settings.ShowTab(index);
        }

        // ------------------------------------------------------------------ confirmation

        /// <summary>
        /// Opens the confirmation dialog in place of the current pause screen: the screen is put away
        /// until the dialog closes, so only the dialog can be used and nothing shows through it. Cancel
        /// has the focus.
        /// </summary>
        public void ShowDialog(string title, Func<int, string> message, Action onConfirm, Action onCancel,
            MenuIconKind icon, ActionColor color, float timeout = 0f)
        {
            if (root == null || !flow.IsOpen || flow.Leaving) return;

            dialog.Show(title, message, onConfirm, onCancel, timeout, icon, color);
        }

        void Restart()
        {
            if (!flow.Resume()) return;

            run.Restart();
            Close();
        }

        void AskToQuit(QuitDestination destination)
        {
            QuitPrompt prompt = run.QuitPromptFor(destination);
            if (!prompt.Asks)
            {
                // Under the selection cue a confirmation would have played.
                sounds.Select();
                Quit(destination);
                return;
            }

            // Each question keeps the icon and color of the button that asked it.
            bool desktop = destination == QuitDestination.Desktop;
            ShowDialog(prompt.Title, _ => prompt.Message, () => Quit(destination), null,
                desktop ? MenuIconKind.Power : MenuIconKind.Exit, desktop ? ActionColor.Coral : ActionColor.Violet);
        }

        // Runs once per mission at most: the flow refuses a second confirmation.
        void Quit(QuitDestination destination)
        {
            if (!flow.ConfirmQuit(destination)) return;

            Refresh();
            if (destination == QuitDestination.Desktop)
            {
                run.QuitToDesktop();
                return;
            }

            // The cover also keeps the pointer off the menu.
            fade.pickingMode = PickingMode.Position;
            long playsOut = (long)(run.PlayOut() * 1000f);
            playingOut = playsOut > 0;
            RefreshScrim();

            // The fade takes the last of a run's way out; without one it starts at once, under the selection cue.
            if (playsOut > LeaveFadeMilliseconds) root.schedule.Execute(FadeOut).StartingIn(playsOut - LeaveFadeMilliseconds);
            else FadeOut();
        }

        void FadeOut()
        {
            fade.AddToClassList(FadeClass);
            root.schedule.Execute(run.BackToMenu).StartingIn(LeaveFadeMilliseconds);
        }

        void OnDialogOpened()
        {
            Refresh();
            MenuFocus.Soon(root, dialog.CancelButton);
        }

        void OnDialogClosed(Focusable returnTo)
        {
            Refresh();
            if (!flow.IsOpen || flow.Leaving) return;

            // Back to whatever opened the dialog, unless that control is gone (a closed dropdown list).
            VisualElement screen = flow.Screen == PauseScreen.Settings ? settingsScreen : menuScreen;
            var opener = returnTo as VisualElement;
            if (opener != null && opener.panel != null && screen.Contains(opener)) MenuFocus.Soon(root, opener);
            else if (flow.Screen == PauseScreen.Settings) MenuFocus.Soon(root, settings.DefaultFocus);
            else MenuFocus.Soon(root, ButtonOf(PauseFlow.InitialFocus));
        }

        // ------------------------------------------------------------------ screens

        void Close()
        {
            Refresh();
            run.SetPaused(false);
        }

        // Shows what the flow says is in front. A dialog replaces the screen it was opened from.
        void Refresh()
        {
            bool open = flow.IsOpen;
            bool screens = open && !flow.Leaving && !DialogOpen;
            RefreshToolbar();
            RefreshScrim();
            root.EnableInClassList(HiddenClass, !open);
            ShowScreen(menuScreen, screens && flow.Screen == PauseScreen.Menu);
            ShowScreen(settingsScreen, screens && flow.Screen == PauseScreen.Settings);

            // A page keeps the wallpaper behind it while one of its dialogs is open.
            wallpaper.EnableInClassList(WallpaperOnClass, open && !flow.Leaving && flow.Screen == PauseScreen.Settings);
        }

        void RefreshToolbar()
        {
            bool enabled = !flow.IsOpen && run.CanPause;
            if (toolbar.enabledSelf == enabled) return;

            toolbar.SetEnabled(enabled);
            if (!enabled) tooltips.Dismiss();
        }

        void RefreshScrim()
        {
            // Swap covers directly, including when a result starts during the pause fade-out.
            scrim.EnableInClassList(ScrimInstantClass, run.HasResultsBackdrop);
            scrim.EnableInClassList(ScrimOnClass, flow.IsOpen && !playingOut);
        }

        static void ShowScreen(VisualElement screen, bool show)
        {
            if (show != screen.ClassListContains(HiddenClass)) return; // already as asked

            screen.EnableInClassList(HiddenClass, !show);
            screen.RemoveFromClassList(ActiveScreenClass);
            if (!show) return;

            // The fade-in starts a frame later, once the screen has been laid out transparent.
            screen.schedule.Execute(() =>
            {
                if (!screen.ClassListContains(HiddenClass)) screen.AddToClassList(ActiveScreenClass);
            }).StartingIn(20);
        }

        Button ButtonOf(PauseAction action)
        {
            return buttons[(int)action];
        }

        static string ButtonName(PauseAction action)
        {
            return action switch
            {
                PauseAction.Resume => "resumeButton",
                PauseAction.Restart => "restartButton",
                PauseAction.Settings => "pauseSettingsButton",
                PauseAction.QuitToMenu => "quitToMenuButton",
                PauseAction.QuitToDesktop => "quitToDesktopButton",
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            };
        }

        // ------------------------------------------------------------------ lifecycle

        void Start()
        {
            VisualElement tree = document != null ? document.rootVisualElement : null;
            VisualElement pauseRoot = tree?.Q("pauseRoot");
            scrim = tree?.Q("pauseScrim");
            toolbar = tree?.Q("battlefieldToolbar");
            Button openButton = toolbar?.Q<Button>("openPauseMenuButton");
            run = game as IPausableRun;
            if (pauseRoot == null || scrim == null || openButton == null || sounds == null || run == null)
            {
                Debug.LogError("Squadra: the pause menu needs its document, its sounds and the run it pauses "
                    + "(the game controller, the sandbox run or the practice run).", this);
                return;
            }

            // This document lies over the whole panel, on top of the results document, without taking
            // any room in the panel's layout.
            tree.pickingMode = PickingMode.Ignore;
            tree.style.position = Position.Absolute;
            tree.style.left = 0f;
            tree.style.top = 0f;
            tree.style.right = 0f;
            tree.style.bottom = 0f;

            root = pauseRoot;
            menuScreen = root.Q("pauseScreen");
            settingsScreen = root.Q("settingsScreen");
            wallpaper = root.Q("pauseWallpaper");
            fade = root.Q("pauseFade");
            heading = root.Q<Label>("pauseHeading");
            // Draw above the battlefield controls and listen across all documents on the same panel.
            tooltips = new MenuTooltip(toolbar.parent, tree.panel?.visualTree);
            openButton.clicked += OpenFromButton;

            // An action the run does not offer is not shown, reached or used.
            flow = new PauseFlow(run.OffersRestart);
            buttons = new Button[PauseFlow.Actions.Count];
            var offered = new Button[flow.Offered.Count];
            for (int i = 0, shown = 0; i < buttons.Length; i++)
            {
                PauseAction action = PauseFlow.Actions[i];
                buttons[i] = root.Q<Button>(ButtonName(action));
                buttons[i].clicked += () => Activate(action);
                bool offers = flow.Offers(action);
                buttons[i].EnableInClassList(HiddenClass, !offers);
                if (offers) offered[shown++] = buttons[i];
            }

            if (run.LeadsToBase) root.Q<MenuButton>(ButtonName(PauseAction.QuitToMenu)).Caption = QuitPrompt.BackToBase;

            root.Q<Button>("settingsBackButton").clicked += Back;
            dialog = new MenuDialog(root.Q("dialog"), sounds, OnDialogOpened, OnDialogClosed);

            // As in the main menu: the focused control is highlighted, and pointing at a control gives
            // it the focus.
            navigation = new MenuNavigation(sounds);
            navigation.Attach(root, root);
            navigation.SetKeyboard(false);
            navigation.AddLine(MenuAxis.Column, true, offered);
            navigation.AddLine(MenuAxis.Row, true, dialog.CancelButton, dialog.ConfirmButton);
            settings = new SettingsScreen(settingsScreen, this, sounds, navigation);
            Refresh();
        }

        void OnDestroy()
        {
            tooltips?.Release();
        }

        void Update()
        {
            if (root == null) return;

            RefreshToolbar();
            RefreshScrim();

            // Escape also closes an open dropdown list; that press must not leave the screen as well.
            bool popupOpen = root.panel != null && root.panel.visualTree.Q(className: PopupClass) != null;
            if (flow.IsOpen) navigation.NoticeKeys();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) PressEscape(popupOpen || popupWasOpen);

            popupWasOpen = popupOpen;
            dialog.Tick();
        }
    }
}
