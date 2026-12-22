using System.IO;
using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// Renders Dodge Practice's own sounds (<see cref="DodgeSoundRecipes"/>) to WAV files in its Sounds folder and
    /// sets their import settings. The Dodge Practice builder renders them when any is missing; <c>Squadra &gt;
    /// Rebuild Dodge Practice Sounds</c> renders them all again, leaving the files that come out the same alone. The
    /// shield's sounds and the orders to abort are not rendered here but made by scripts of their own
    /// (<see cref="ShieldScript"/>, <see cref="OrderScript"/>).
    /// </summary>
    public static class DodgeSoundBuilder
    {
        public const string Folder = "Assets/Squadra/DodgePractice/Sounds";

        public const string ShieldImpact = "ShieldImpact";
        public const string ShieldRay = "ShieldRay";
        public const string ShieldHum = "ShieldHum";
        public const string ShieldLow = "ShieldLow";
        public const string ShieldDust = "ShieldDust";
        public const string Shimmer = "Shimmer";
        public const string MilestoneRun = "MilestoneRun";
        public const string RushRiser = "RushRiser";
        public const string RushCleared = "RushCleared";
        public const string LevelUp = "LevelUp";
        public const string ShieldBreak = "ShieldBreak";

        // Makes the shield's sounds, straight into the folder.
        const string ShieldScript = "Art/DodgePractice/shield-sounds/make_shield_sounds.py";

        // Has a voice speak the orders to abort, straight into the folder.
        const string OrderScript = "Art/DodgePractice/voice/speak_abort_orders.py";

        static readonly string[] ShieldSounds =
        {
            ShieldImpact, ShieldRay, ShieldHum, ShieldDust, ShieldLow, ShieldBreak,
        };

        static readonly string[] All =
        {
            ShieldImpact, ShieldRay, ShieldHum, ShieldDust, ShieldLow, ShieldBreak, Shimmer, MilestoneRun, RushRiser,
            RushCleared, LevelUp,
        };

        /// <summary>The words of the orders to abort, in the order of their recordings.</summary>
        public static readonly string[] AbortOrders =
        {
            "Shield's down! Abort and recharge.",
            "Shield's gone. Break off, now!",
            "That's a wrap, pilot. Get back to base.",
            "We're out of shield. Pull out!",
            "Disengage! Return to base.",
            "Shield at zero. Get out of there!",
            "No shield, no fight. Fall back and recharge.",
            "Cease fire! Dart, punch it for home.",
            "Run's over. Hit the thrusters and go!",
            "You took a beating, pilot. Go recharge.",
        };

        /// <summary>True when every sound has been rendered.</summary>
        public static bool HasSounds
        {
            get
            {
                foreach (string name in All)
                    if (!File.Exists(ClipPath(name)))
                        return false;
                for (int i = 0; i < AbortOrders.Length; i++)
                    if (!File.Exists(ClipPath(AbortOrder(i))))
                        return false;
                return true;
            }
        }

        [MenuItem("Squadra/Rebuild Dodge Practice Sounds")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);

            foreach (string name in ShieldSounds)
                WarnIfMissing(name, ShieldScript);
            for (int i = 0; i < AbortOrders.Length; i++)
                WarnIfMissing(AbortOrder(i), OrderScript);

            int written = 0;
            written += Write(Shimmer, DodgeSoundRecipes.Shimmer());
            written += Write(MilestoneRun, DodgeSoundRecipes.MilestoneRun());
            written += Write(RushRiser, DodgeSoundRecipes.RushRiser());
            written += Write(RushCleared, DodgeSoundRecipes.RushCleared());
            written += Write(LevelUp, DodgeSoundRecipes.LevelUp());
            AssetDatabase.Refresh();

            foreach (string name in All)
                SquadraSoundBuilder.Configure(ClipPath(name), AudioClipLoadType.DecompressOnLoad, 0.8f);
            for (int i = 0; i < AbortOrders.Length; i++)
                SquadraSoundBuilder.Configure(ClipPath(AbortOrder(i)), AudioClipLoadType.CompressedInMemory, 0.8f);

            Debug.Log("Squadra: rebuilt Dodge Practice's sounds in " + Folder + " (" + written + " files changed)");
        }

        /// <summary>The name of the sound of the order at <paramref name="index"/> in <see cref="AbortOrders"/>.</summary>
        public static string AbortOrder(int index)
        {
            return "AbortOrder" + (index + 1).ToString("00");
        }

        public static AudioClip Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath(name));
        }

        static void WarnIfMissing(string name, string script)
        {
            if (!File.Exists(ClipPath(name)))
                Debug.LogWarning("Squadra: " + ClipPath(name) + " is missing; run " + script + " to make it");
        }

        static string ClipPath(string name)
        {
            return Folder + "/" + name + ".wav";
        }

        static int Write(string name, float[][] channels)
        {
            return SquadraSoundBuilder.Write(ClipPath(name), SoundSynth.EncodeWav(channels));
        }
    }
}
