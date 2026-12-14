using System.IO;
using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// Renders Dodge Practice's own sounds (<see cref="DodgeSoundRecipes"/>) to WAV files in its Sounds folder and
    /// sets their import settings. The Dodge Practice builder renders them when any is missing; <c>Squadra &gt;
    /// Rebuild Dodge Practice Sounds</c> renders them all again, leaving the files that come out the same alone.
    /// </summary>
    public static class DodgeSoundBuilder
    {
        public const string Folder = "Assets/Squadra/DodgePractice/Sounds";

        public const string EngineHum = "EngineHum";
        public const string ShieldImpact = "ShieldImpact";
        public const string HitThump = "HitThump";
        public const string Shimmer = "Shimmer";
        public const string MilestoneRun = "MilestoneRun";
        public const string RushRiser = "RushRiser";
        public const string RushCleared = "RushCleared";

        static readonly string[] All = { EngineHum, ShieldImpact, HitThump, Shimmer, MilestoneRun, RushRiser, RushCleared };

        /// <summary>True when every sound has been rendered.</summary>
        public static bool HasSounds
        {
            get
            {
                foreach (string name in All)
                    if (!File.Exists(ClipPath(name)))
                        return false;
                return true;
            }
        }

        [MenuItem("Squadra/Rebuild Dodge Practice Sounds")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh(); // the source recordings are imported before they are read

            int written = Write(EngineHum, DodgeSoundRecipes.EngineHum());
            if (SquadraSoundBuilder.TryLoadSource(DodgeSoundRecipes.ShieldSource, out Recording forceField))
                written += Write(ShieldImpact, DodgeSoundRecipes.ShieldImpact(forceField));
            written += Write(HitThump, DodgeSoundRecipes.HitThump());
            written += Write(Shimmer, DodgeSoundRecipes.Shimmer());
            written += Write(MilestoneRun, DodgeSoundRecipes.MilestoneRun());
            written += Write(RushRiser, DodgeSoundRecipes.RushRiser());
            written += Write(RushCleared, DodgeSoundRecipes.RushCleared());
            AssetDatabase.Refresh();

            foreach (string name in All)
            {
                if (name == EngineHum) KeepWhole(ClipPath(name));
                else SquadraSoundBuilder.Configure(ClipPath(name), AudioClipLoadType.DecompressOnLoad, 0.8f);
            }

            Debug.Log("Squadra: rebuilt Dodge Practice's sounds in " + Folder + " (" + written + " files changed)");
        }

        public static AudioClip Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath(name));
        }

        static string ClipPath(string name)
        {
            return Folder + "/" + name + ".wav";
        }

        static int Write(string name, float[][] channels)
        {
            return SquadraSoundBuilder.Write(ClipPath(name), SoundSynth.EncodeWav(channels));
        }

        // The hum's loop stays plain samples: a compressed one can open a gap where its end meets its start.
        static void KeepWhole(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.DecompressOnLoad && settings.compressionFormat == AudioCompressionFormat.PCM)
                return;

            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
