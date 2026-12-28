using System;
using System.Collections.Generic;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// What the player can choose about the camera in Settings: how fast the keys and the screen edges move
    /// the view, how far a step of the wheel or of + and - zooms, and how hard impacts shake it. The standard
    /// of each is the camera as it was tuned.
    /// </summary>
    public static class CameraPreferences
    {
        /// <summary>The lowest sensitivity. Above zero: the keys must still move the view and the wheel still zoom.</summary>
        public const double LeastSensitivity = 0.25;

        /// <summary>The sensitivity of a new profile: movement and zoom as they are tuned.</summary>
        public const double StandardSensitivity = 1;

        /// <summary>The highest sensitivity is the standard: the player can slow the camera down, not speed it up.</summary>
        public const double MostSensitivity = StandardSensitivity;

        /// <summary>The screen shake of a new profile, and of a saved value the game does not know.</summary>
        public const ScreenShake DefaultShake = ScreenShake.Standard;

        static readonly ScreenShake[] Order = { ScreenShake.Off, ScreenShake.Standard, ScreenShake.Immersive };

        /// <summary>Every screen shake the player can choose, in menu order.</summary>
        public static IReadOnlyList<ScreenShake> Shakes => Order;

        /// <summary>The sensitivity nearest to <paramref name="sensitivity"/> that the player can choose.</summary>
        public static double ClampSensitivity(double sensitivity)
        {
            if (double.IsNaN(sensitivity)) return StandardSensitivity;
            return Math.Max(LeastSensitivity, Math.Min(MostSensitivity, sensitivity));
        }

        /// <summary>
        /// The factor on every shake as it was tuned: none at Off, the shake itself at Standard and
        /// <paramref name="immersive"/> times it at Immersive.
        /// </summary>
        public static double ShakeStrength(ScreenShake shake, double immersive)
        {
            switch (shake)
            {
                case ScreenShake.Off: return 0;
                case ScreenShake.Immersive: return immersive;
                default: return 1;
            }
        }

        /// <summary>The name the Settings screen shows.</summary>
        public static string NameOf(ScreenShake shake)
        {
            switch (shake)
            {
                case ScreenShake.Off: return "Off";
                case ScreenShake.Immersive: return "Immersive";
                default: return "Standard";
            }
        }

        /// <summary>
        /// The text the choice is saved as. It names the choice rather than its position or strength, so
        /// reordering or retuning them never turns a saved choice into another.
        /// </summary>
        public static string KeyOf(ScreenShake shake)
        {
            switch (shake)
            {
                case ScreenShake.Off: return "off";
                case ScreenShake.Immersive: return "immersive";
                default: return "standard";
            }
        }

        /// <summary>The choice a saved text stands for: Standard when nothing was saved or the text is unknown.</summary>
        public static ScreenShake FromKey(string key)
        {
            foreach (ScreenShake shake in Order)
                if (KeyOf(shake) == key)
                    return shake;
            return DefaultShake;
        }
    }
}
