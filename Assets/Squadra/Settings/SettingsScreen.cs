using System.Collections.Generic;
using Squadra.Menus;
using Squadra.Pause;
using Squadra.Viewpoint;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The Settings screen: General (language, game speed), Graphics (display mode, resolution, VSync), Sound
    /// (master, music and effects volume, Mute in Background) and Camera (movement and zoom sensitivity,
    /// screen shake). Every control applies its change at once and saves it when the player finishes with the
    /// control. A display change is only previewed until the player confirms it. The main menu and the pause menu each show their own copy of the screen
    /// over the same preferences; the host supplies the confirmation dialog and decides where Back leads.
    /// </summary>
    sealed class SettingsScreen
    {
        const string SelectedTabClass = "tab--selected";
        const float DisplayConfirmSeconds = 12f;

        readonly IDialogHost host;
        readonly MenuAudio sounds;
        readonly Button[] tabs;
        readonly VisualElement[] panels;
        readonly Button backButton;
        readonly DropdownField gameSpeedField;
        readonly DropdownField displayModeField;
        readonly DropdownField resolutionField;
        readonly Toggle vsyncToggle;
        readonly Slider masterSlider;
        readonly Slider musicSlider;
        readonly Slider sfxSlider;
        readonly Toggle muteToggle;
        readonly Slider moveSensitivitySlider;
        readonly Slider zoomSensitivitySlider;
        readonly DropdownField screenShakeField;
        readonly VisualElement[] fields;

        List<DisplayMode> modes = new List<DisplayMode>();
        List<Vector2Int> sizes = new List<Vector2Int>();
        int tab;

        /// <param name="navigation">The host document's navigation, which this screen declares its layout to.</param>
        public SettingsScreen(VisualElement screen, IDialogHost host, MenuAudio sounds, MenuNavigation navigation)
        {
            this.host = host;
            this.sounds = sounds;

            tabs = new[]
            {
                screen.Q<Button>("generalTab"), screen.Q<Button>("graphicsTab"), screen.Q<Button>("soundTab"),
                screen.Q<Button>("cameraTab"),
            };
            panels = new[]
            {
                screen.Q("generalPanel"), screen.Q("graphicsPanel"), screen.Q("soundPanel"), screen.Q("cameraPanel"),
            };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].clicked += () => ShowTab(index);
            }

            // General: English is the only language so far.
            var language = screen.Q<DropdownField>("languageField");
            language.choices = new List<string> { "English" };
            language.index = 0;

            gameSpeedField = screen.Q<DropdownField>("gameSpeedField");
            var speedNames = new List<string>();
            foreach (GameSpeed speed in GameClock.Speeds)
                speedNames.Add(GameClock.NameOf(speed));
            gameSpeedField.choices = speedNames;
            gameSpeedField.formatSelectedValueCallback = ShownGameSpeed;
            gameSpeedField.RegisterValueChangedCallback(_ => OnGameSpeedPicked());

            displayModeField = screen.Q<DropdownField>("displayModeField");
            resolutionField = screen.Q<DropdownField>("resolutionField");
            vsyncToggle = screen.Q<Toggle>("vsyncToggle");
            displayModeField.RegisterValueChangedCallback(_ => OnDisplayModePicked());
            resolutionField.RegisterValueChangedCallback(_ => OnResolutionPicked());
            vsyncToggle.RegisterValueChangedCallback(change =>
            {
                GameSettings.VSync = change.newValue;
                GameSettings.Save();
                sounds.Select();
            });
            screen.Q("displayModeRow").EnableInClassList("hidden", !GameSettings.DisplaySupported);
            screen.Q("resolutionRow").EnableInClassList("hidden", !GameSettings.DisplaySupported);
            screen.Q("vsyncRow").EnableInClassList("hidden", !GameSettings.VSyncSupported);

            masterSlider = BindPercent(screen, "master", value => GameSettings.MasterVolume = value);
            musicSlider = BindPercent(screen, "music", value => GameSettings.MusicVolume = value, minimumTickLevel: 0.7f);
            sfxSlider = BindPercent(screen, "sfx", value => GameSettings.SfxVolume = value);

            muteToggle = screen.Q<Toggle>("muteInBackgroundToggle");
            muteToggle.RegisterValueChangedCallback(change =>
            {
                GameSettings.MuteInBackground = change.newValue;
                GameSettings.Save();
                sounds.Select();
            });

            moveSensitivitySlider = BindSensitivity(screen, "moveSensitivity", value => GameSettings.MoveSensitivity = value);
            zoomSensitivitySlider = BindSensitivity(screen, "zoomSensitivity", value => GameSettings.ZoomSensitivity = value);

            screenShakeField = screen.Q<DropdownField>("screenShakeField");
            var shakeNames = new List<string>();
            foreach (ScreenShake shake in CameraPreferences.Shakes)
                shakeNames.Add(CameraPreferences.NameOf(shake));
            screenShakeField.choices = shakeNames;
            screenShakeField.RegisterValueChangedCallback(_ => OnScreenShakePicked());

            fields = new VisualElement[]
            {
                language, gameSpeedField, displayModeField, resolutionField, vsyncToggle, masterSlider, musicSlider, sfxSlider,
                muteToggle, moveSensitivitySlider, zoomSensitivitySlider, screenShakeField,
            };
            backButton = screen.Q<Button>("settingsBackButton");
            DeclareLayout(navigation);
            SelectTab(0);
        }

        /// <summary>The tab that should get keyboard focus when the screen opens.</summary>
        public Focusable DefaultFocus => tabs[tab];

        /// <summary>Call when the screen appears: shows the current preferences.</summary>
        public void Open()
        {
            ShowGameSpeed();
            ShowDisplay();
            vsyncToggle.SetValueWithoutNotify(GameSettings.VSync);
            ShowPercent(masterSlider, GameSettings.MasterVolume);
            ShowPercent(musicSlider, GameSettings.MusicVolume);
            ShowPercent(sfxSlider, GameSettings.SfxVolume);
            muteToggle.SetValueWithoutNotify(GameSettings.MuteInBackground);
            ShowPercent(moveSensitivitySlider, GameSettings.MoveSensitivity);
            ShowPercent(zoomSensitivitySlider, GameSettings.ZoomSensitivity);
            screenShakeField.SetValueWithoutNotify(CameraPreferences.NameOf(GameSettings.ScreenShake));
        }

        /// <summary>The category that is showing: 0 General, 1 Graphics, 2 Sound, 3 Camera.</summary>
        public int Tab => tab;

        /// <summary>What activating a category's tab does. The one already showing changes nothing: no cue.</summary>
        public void ShowTab(int index)
        {
            if (index < 0 || index >= tabs.Length || index == tab) return;

            sounds.Select();
            SelectTab(index);
        }

        void SelectTab(int index)
        {
            tab = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].EnableInClassList(SelectedTabClass, i == index);
                panels[i].EnableInClassList("hidden", i != index);
            }
        }

        // ------------------------------------------------------------------ keyboard

        // Up and Down walk one column: Back above the panel, the tab bar, then the rows of the category
        // showing, wrapping around at both ends. The tab bar counts as one place, so Up and Down from any tab
        // leave it, and coming back to it lands on the selected tab. Left and Right walk the tabs,
        // wrapping, and change a focused slider's value; on the other rows and on Back they do nothing.
        void DeclareLayout(MenuNavigation navigation)
        {
            VisualElement tabBar = tabs[0].parent;
            navigation.AddLine(MenuAxis.Row, true, tabs);
            navigation.AddLine(MenuAxis.Column, true, () => Column(tabBar));
            navigation.AddGroup(tabBar, () => tabs[tab]);
            navigation.KeepAcross(masterSlider);
            navigation.KeepAcross(musicSlider);
            navigation.KeepAcross(sfxSlider);
            navigation.KeepAcross(moveSensitivitySlider);
            navigation.KeepAcross(zoomSensitivitySlider);
        }

        // Back, the tab bar and the rows of the category showing. Hidden rows cannot take the focus and
        // are passed over.
        List<VisualElement> Column(VisualElement tabBar)
        {
            var column = new List<VisualElement> { backButton, tabBar };
            foreach (VisualElement field in fields)
                if (panels[tab].Contains(field)) column.Add(field);
            return column;
        }

        // ------------------------------------------------------------------ game speed

        // While a sandbox run plays at a speed of its own, the field holds no choice and only shows the
        // saved one. Picking any speed is then a change, the saved one included, so the player can
        // always go back to the saved speed and end the sandbox's.
        void ShowGameSpeed()
        {
            GameClock clock = GameSettings.Clock;
            gameSpeedField.SetValueWithoutNotify(clock.Override.HasValue ? "" : GameClock.NameOf(clock.Preference));
        }

        static string ShownGameSpeed(string value)
        {
            return string.IsNullOrEmpty(value) ? GameClock.NameOf(GameSettings.GameSpeed) : value;
        }

        void OnGameSpeedPicked()
        {
            int index = gameSpeedField.index;
            if (index < 0 || index >= GameClock.Speeds.Count) return;

            GameSettings.GameSpeed = GameClock.Speeds[index];
            GameSettings.Save();
            ShowGameSpeed();
            sounds.Select();
        }

        // ------------------------------------------------------------------ display

        void ShowDisplay()
        {
            modes = GameSettings.SupportedDisplayModes();
            var modeNames = new List<string>();
            foreach (DisplayMode mode in modes)
                modeNames.Add(NameOf(mode));
            displayModeField.choices = modeNames;
            displayModeField.SetValueWithoutNotify(NameOf(GameSettings.DisplayMode));

            sizes = GameSettings.SupportedResolutions(GameSettings.DisplayMode);
            if (!sizes.Contains(GameSettings.Resolution)) sizes.Add(GameSettings.Resolution);
            var sizeNames = new List<string>();
            foreach (Vector2Int size in sizes)
                sizeNames.Add(NameOf(size));
            resolutionField.choices = sizeNames;
            resolutionField.SetValueWithoutNotify(NameOf(GameSettings.Resolution));
        }

        void OnDisplayModePicked()
        {
            int index = displayModeField.index;
            if (index < 0 || index >= modes.Count) return;
            Preview(modes[index], GameSettings.PreferredResolution(modes[index]));
        }

        void OnResolutionPicked()
        {
            int index = resolutionField.index;
            if (index < 0 || index >= sizes.Count) return;
            Preview(GameSettings.DisplayMode, sizes[index]);
        }

        // Switches the display, then asks the player to keep it. Without a confirmation in time the
        // previous display comes back, so a mode the monitor cannot show never traps the player.
        void Preview(DisplayMode mode, Vector2Int size)
        {
            DisplayMode previousMode = GameSettings.DisplayMode;
            Vector2Int previousSize = GameSettings.Resolution;
            if (mode == previousMode && size == previousSize) return;

            GameSettings.ApplyDisplay(mode, size);
            ShowDisplay();
            host.ShowDialog("Keep This Display?",
                seconds => NameOf(mode) + ", " + NameOf(size) + "\nReverting in " + seconds
                    + (seconds == 1 ? " second" : " seconds"),
                GameSettings.SaveDisplay,
                () =>
                {
                    GameSettings.ApplyDisplay(previousMode, previousSize);
                    ShowDisplay();
                },
                MenuIconKind.Settings, ActionColor.Gold, DisplayConfirmSeconds);
        }

        static string NameOf(DisplayMode mode)
        {
            switch (mode)
            {
                case DisplayMode.BorderlessFullscreen: return "Borderless Fullscreen";
                case DisplayMode.ExclusiveFullscreen: return "Exclusive Fullscreen";
                default: return "Windowed";
            }
        }

        static string NameOf(Vector2Int size)
        {
            return size.x + " x " + size.y;
        }

        // ------------------------------------------------------------------ camera

        // The range is set before the slider is bound, so that setting it never counts as the player's change.
        Slider BindSensitivity(VisualElement screen, string name, System.Action<float> apply)
        {
            var slider = screen.Q<Slider>(name + "Slider");
            slider.lowValue = (float)CameraPreferences.LeastSensitivity * 100f;
            slider.highValue = (float)CameraPreferences.MostSensitivity * 100f;
            return BindPercent(screen, name, apply);
        }

        void OnScreenShakePicked()
        {
            int index = screenShakeField.index;
            if (index < 0 || index >= CameraPreferences.Shakes.Count) return;

            GameSettings.ScreenShake = CameraPreferences.Shakes[index];
            GameSettings.Save();
            sounds.Select();
        }

        // ------------------------------------------------------------------ sliders

        // A slider in percent, with its value beside it. A drag or hold applies, and ticks, while it moves
        // and is saved when it ends. Single key presses save at once.
        Slider BindPercent(VisualElement screen, string name, System.Action<float> apply, float minimumTickLevel = 1f)
        {
            var slider = screen.Q<Slider>(name + "Slider");
            var readout = screen.Q<Label>(name + "Value");
            bool dragging = false;
            bool changedByRepeat = false;
            var keys = new SliderKeyNavigation(slider, SaveRepeatedChanges);

            slider.RegisterValueChangedCallback(change =>
            {
                float share = change.newValue / 100f;
                apply(share);
                sounds.SliderTick(Mathf.Lerp(minimumTickLevel, 1f, share));
                readout.text = Mathf.RoundToInt(change.newValue) + "%";
                if (keys.IsReplaying) changedByRepeat = true;
                else if (!dragging)
                {
                    changedByRepeat = false;
                    GameSettings.Save();
                }
            });
            slider.RegisterCallback<PointerDownEvent>(_ => dragging = true, TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => Release(), TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerUpEvent>(_ => Release(), TrickleDown.TrickleDown);
            slider.userData = readout;
            return slider;

            void SaveRepeatedChanges()
            {
                if (!changedByRepeat) return;
                changedByRepeat = false;
                GameSettings.Save();
            }

            void Release()
            {
                if (!dragging) return;

                dragging = false;
                GameSettings.Save();
            }
        }

        static void ShowPercent(Slider slider, float share)
        {
            slider.SetValueWithoutNotify(share * 100f);
            ((Label)slider.userData).text = Mathf.RoundToInt(share * 100f) + "%";
        }
    }
}
