using System;
using Squadra.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// Runs the menu scene: the main menu with its quick-play card, the mission map, Settings and the
    /// confirmation dialog over them. It moves between screens, keeps keyboard focus on something sensible,
    /// turns Escape into the same action as the on-screen Back buttons, and loads a mission when the map or
    /// the card launches one, or the Sandbox scene when Sandbox is pressed.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour, IDialogHost
    {
        /// <summary>Name of the menu scene in the build.</summary>
        public const string SceneName = "MainMenu";

        /// <summary>Name of the Sandbox scene in the build.</summary>
        const string SandboxSceneName = "Sandbox";

        const string HiddenClass = "hidden";
        const string ActiveScreenClass = "screen--active";
        const string FadeClass = "fade--on";
        const string PopupClass = "unity-base-dropdown";
        const long LaunchFadeMilliseconds = 350;

        [SerializeField] UIDocument document;
        [SerializeField] MissionMap map;
        [SerializeField] MenuAudio sounds;

        VisualElement root;
        VisualElement menuRoot;
        VisualElement fade;
        VisualElement[] screens;
        Button singlePlayerButton;
        Button sandboxButton;
        Button settingsButton;
        Button quitButton;
        Button mapBackButton;
        Button lastColumnButton;
        Button mapOpener;
        QuickPlayCard quickPlay;
        MenuDialog dialog;
        SettingsScreen settings;

        MenuScreen screen;
        bool loading;
        bool popupWasOpen;
        MenuNavigation navigation;

        public MenuScreen CurrentScreen => screen;

        /// <summary>
        /// True while the keyboard is the input in use, false while the mouse is. The focused control is
        /// highlighted either way; the mouse moves the focus to the control it points at.
        /// </summary>
        public bool KeyboardMode => navigation != null && navigation.Keyboard;
        public bool DialogOpen => dialog != null && dialog.IsOpen;

        /// <summary>True from the moment a mission or the sandbox is launched until its scene replaces the menu.</summary>
        public bool IsLoading => loading;

        /// <summary>
        /// Loads the menu straight onto the mission map. This is the entry point for other scenes, such
        /// as the results screen's Back to Menu button.
        /// </summary>
        public static void OpenCampaignMap()
        {
            CampaignSession.RequestMap();
            SceneManager.LoadScene(SceneName);
        }

        /// <summary>
        /// Loads the menu on its main screen, as the sandbox's Quit to Menu does. No campaign state is
        /// touched.
        /// </summary>
        public static void Open()
        {
            SceneManager.LoadScene(SceneName);
        }

        // ------------------------------------------------------------------ player actions

        public void OpenMap() => Show(MenuScreen.Map);

        public void OpenSettings() => Show(MenuScreen.Settings);

        public void AskToQuit()
        {
            ShowDialog("Quit Squadra?", _ => "Campaign progress is kept only while the game is running.",
                QuitApplication, null, MenuIconKind.Power, ActionColor.Coral);
        }

        /// <summary>
        /// What Escape, a Back button and a dialog's Cancel do: dismiss the dialog if one is open,
        /// otherwise return to the main menu. Plays the back cue when it has an effect.
        /// </summary>
        public void Back()
        {
            if (loading) return;

            if (DialogOpen)
            {
                dialog.Cancel(true);
                return;
            }

            if (screen == MenuScreen.Main) return;

            sounds.Back();
            Show(MenuScreen.Main);
        }

        /// <summary>What a dialog's Confirm button does.</summary>
        public void ConfirmDialog()
        {
            if (DialogOpen) dialog.Confirm();
        }

        /// <summary>
        /// Launches a mission by its place in the catalog, if the campaign allows it. Further calls are
        /// ignored while the scene loads.
        /// </summary>
        public void Launch(int missionIndex)
        {
            if (loading || DialogOpen) return;
            if (!CampaignSession.TryBeginMission(map.Catalog, missionIndex, out string scenePath)) return;

            LoadScene(scenePath);
        }

        /// <summary>
        /// Starts a fresh sandbox run. It is no campaign mission: the campaign, its progress and the
        /// mission map's state are left as they are. Further calls are ignored while the scene loads.
        /// </summary>
        public void OpenSandbox()
        {
            if (loading || DialogOpen || screen != MenuScreen.Main) return;

            LoadScene(SandboxSceneName);
        }

        void LoadScene(string scene)
        {
            loading = true;
            sounds.Select();

            // Fade out under the selection cue; the cover also keeps the pointer off the menu.
            fade.pickingMode = PickingMode.Position;
            fade.AddToClassList(FadeClass);
            root.schedule.Execute(() => SceneManager.LoadSceneAsync(scene)).StartingIn(LaunchFadeMilliseconds);
        }

        // ------------------------------------------------------------------ dialog

        /// <summary>
        /// Opens the confirmation dialog over the current screen. Only the dialog can be used until it
        /// closes, and Cancel has the focus. <paramref name="message"/> gets the seconds left when
        /// <paramref name="timeout"/> is set; running out of time cancels.
        /// </summary>
        public void ShowDialog(string title, Func<int, string> message, Action onConfirm, Action onCancel,
            MenuIconKind icon, ActionColor color, float timeout = 0f)
        {
            dialog.Show(title, message, onConfirm, onCancel, timeout, icon, color);
        }

        void OnDialogOpened()
        {
            screens[(int)screen].SetEnabled(false);
            MenuFocus.Soon(root, dialog.CancelButton);
        }

        void OnDialogClosed(Focusable returnTo)
        {
            screens[(int)screen].SetEnabled(true);

            // Back to whatever opened the dialog, unless that control is gone (a closed dropdown list).
            var opener = returnTo as VisualElement;
            MenuFocus.Soon(root, opener != null && opener.panel != null && screens[(int)screen].Contains(opener)
                ? opener
                : DefaultFocus(screen));
        }

        /// <summary>Closes the game. In the editor it stops play mode instead.</summary>
        public static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ screens

        void Show(MenuScreen target)
        {
            MenuScreen previous = screen;
            if (previous == MenuScreen.Map && target != MenuScreen.Map) map.Close();

            screen = target;
            for (int i = 0; i < screens.Length; i++)
            {
                screens[i].RemoveFromClassList(ActiveScreenClass);
                screens[i].EnableInClassList(HiddenClass, i != (int)target);
            }

            if (target == MenuScreen.Map) map.Open();
            if (target == MenuScreen.Settings) settings.Open();

            // The fade-in starts a frame later, once the screen has been laid out transparent.
            VisualElement shown = screens[(int)target];
            shown.schedule.Execute(() =>
            {
                if (screen == target) shown.AddToClassList(ActiveScreenClass);
            }).StartingIn(20);

            // Returning to the main menu puts the focus back on the button that was used to leave it.
            Focusable focus = target != MenuScreen.Main ? DefaultFocus(target)
                : previous == MenuScreen.Settings ? settingsButton
                : previous == MenuScreen.Map && mapOpener != null ? mapOpener
                : singlePlayerButton;
            MenuFocus.Soon(root, focus);
        }

        Focusable DefaultFocus(MenuScreen target)
        {
            switch (target)
            {
                case MenuScreen.Map: return map.DefaultFocus() ?? mapBackButton;
                case MenuScreen.Settings: return settings.DefaultFocus;
                default: return singlePlayerButton;
            }
        }

        // ------------------------------------------------------------------ lifecycle

        void Awake()
        {
            // The menu runs at normal speed whatever the game speed; a mission left behind takes its
            // pause with it.
            GameSettings.Clock.EndRun();
            CampaignSession.EndMission();
            MusicPlayer.PlayMenu();

            // Every assigned mission is prepared before the menu takes input, so the map knows which can
            // be played. Missions already prepared this session are kept as they are.
            MissionLibrary.Prepare(map.Catalog);
        }

        void Start()
        {
            root = document.rootVisualElement;
            menuRoot = root.Q("menuRoot");
            fade = root.Q("fade");
            screens = new[] { root.Q("mainScreen"), root.Q("mapScreen"), root.Q("settingsScreen") };

            // Another wallpaper each time the menu opens, at launch and on the way back from a mission.
            root.Q<MenuWallpaper>("wallpaper").ShowNext();

            // The version set in the Player settings (Project Settings > Player > Version).
            root.Q<Label>("versionLabel").text = "Version: " + Application.version;

            singlePlayerButton = root.Q<Button>("singlePlayerButton");
            sandboxButton = root.Q<Button>("sandboxButton");
            settingsButton = root.Q<Button>("settingsButton");
            quitButton = root.Q<Button>("quitButton");
            mapBackButton = root.Q<Button>("mapBackButton");
            Button multiPlayerButton = root.Q<Button>("multiPlayerButton");
            multiPlayerButton.SetEnabled(false);
            lastColumnButton = singlePlayerButton;
            quickPlay = new QuickPlayCard(screens[(int)MenuScreen.Main], Launch, () =>
            {
                sounds.Select();
                mapOpener = quickPlay.MapButton;
                OpenMap();
            });
            quickPlay.Refresh(map.Catalog);

            singlePlayerButton.clicked += () =>
            {
                sounds.Select();
                mapOpener = singlePlayerButton;
                OpenMap();
            };
            sandboxButton.clicked += OpenSandbox;
            settingsButton.clicked += () =>
            {
                sounds.Select();
                OpenSettings();
            };
            quitButton.clicked += () =>
            {
                sounds.Select();
                AskToQuit();
            };
            mapBackButton.clicked += Back;
            root.Q<Button>("settingsBackButton").clicked += Back;
            dialog = new MenuDialog(root.Q("dialog"), sounds, OnDialogOpened, OnDialogClosed);

            navigation = new MenuNavigation(sounds);
            navigation.Attach(root, menuRoot);
            navigation.SetKeyboard(false);
            DeclareMainLayout(multiPlayerButton);
            navigation.AddLine(MenuAxis.Row, true, dialog.CancelButton, dialog.ConfirmButton);
            map.Bind(screens[(int)MenuScreen.Map], sounds, navigation, Launch);
            settings = new SettingsScreen(screens[(int)MenuScreen.Settings], this, sounds, navigation);

            Show(CampaignSession.ConsumeMapRequest() ? MenuScreen.Map : MenuScreen.Main);
            root.schedule.Execute(() => fade.RemoveFromClassList(FadeClass)).StartingIn(50);
        }

        // Up and Down walk the column of buttons, wrapping around. With the quick-play card shown, the
        // column and the card's two buttons form a row: Right from the column goes to Play mission, Left from
        // Play mission back to the column button that last had the focus. Without the card, Left and Right
        // stay put, as Up and Down do on the card.
        void DeclareMainLayout(Button multiPlayerButton)
        {
            VisualElement column = singlePlayerButton.parent;
            navigation.AddLine(MenuAxis.Column, true, singlePlayerButton, sandboxButton, multiPlayerButton, settingsButton,
                quitButton);
            navigation.AddLine(MenuAxis.Row, false, column, quickPlay.PlayButton, quickPlay.MapButton);
            navigation.AddGroup(column, () => lastColumnButton);
            column.RegisterCallback<FocusInEvent>(focus =>
            {
                if (focus.target is Button button) lastColumnButton = button;
            });
        }

        void Update()
        {
            if (root == null) return;

            // Escape also closes an open dropdown list; that press must not leave the screen as well.
            bool popupOpen = root.panel != null && root.panel.visualTree.Q(className: PopupClass) != null;
            Keyboard keyboard = Keyboard.current;
            navigation.NoticeKeys();
            // W, A, S and D reach the screens as navigation moves, through the UI actions of the
            // project-wide input actions, so they need nothing here.
            if (keyboard != null && !loading && keyboard.escapeKey.wasPressedThisFrame && !popupOpen && !popupWasOpen)
                Back();

            popupWasOpen = popupOpen;
            dialog.Tick();
        }
    }
}
