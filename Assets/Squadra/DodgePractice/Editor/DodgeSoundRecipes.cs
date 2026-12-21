using System;
using static Squadra.EditorTools.SoundSynth;

namespace Squadra.EditorTools
{
    /// <summary>
    /// Dodge Practice's own sounds, synthesized like the battlefield's (<see cref="SoundRecipes"/>) with the shared
    /// <see cref="SoundSynth"/>: the layers a hit, a last-call dodge and a milestone add to their sounds, and a
    /// rush's rising sweep and the chord that clears it, and the level-up's fanfare. Every recipe is
    /// deterministic, so rebuilding reproduces the same files.
    /// </summary>
    static class DodgeSoundRecipes
    {
        const double OutputPeak = 0.89; // about -1 dB
        const double MajorThird = 1.259921;
        const double Fifth = 1.498307;

        /// <summary>The force-field recording the shield's impact is made from.</summary>
        public const string ShieldSource = "forceField_000";

        /// <summary>
        /// A shot striking the Dart's shield: the force field's hum quickened into a short crackling flare, a bright
        /// zap and a spit of static. Layered over the hit's explosion.
        /// </summary>
        public static float[][] ShieldImpact(Recording forceField)
        {
            var rng = new Random(2202);
            float[] mix = Buffer(0.9);

            float[] body = Replay(forceField, 0.05, 0.7, t => 1.35 - 0.4 * Clamp01(t / 0.5));
            Svf(body, SynthFilter.High, t => 300, 0.7);
            Normalize(body, 1);
            Shape(body, t => Pluck(t, 0.004, 0.16));
            Mix(mix, body, 0, 0.8);

            Osc(mix, SynthWave.Square, 0, 0.12, t => Sweep(2400, 500, t / 0.1), t => 0.18 * Pluck(t, 0.001, 0.04));

            float[] crackle = Noise(rng, 0.3);
            Svf(crackle, SynthFilter.Band, t => Sweep(6000, 2000, t / 0.2), 1.5);
            Normalize(crackle, 1);
            Shape(crackle, t => Pluck(t, 0.002, 0.06));
            Mix(mix, crackle, 0, 0.3);

            return Finish(OutputPeak, Reverb(mix, 0.5, 0.6, 0.45, 0.18));
        }

        /// <summary>The weight of a hit: a low thump that drops in pitch, with a knock at its start.</summary>
        public static float[][] HitThump()
        {
            float[] mix = Buffer(0.6);
            Osc(mix, SynthWave.Sine, 0, 0.6, t => Sweep(90, 38, t / 0.25), t => Pluck(t, 0.002, 0.14));
            Osc(mix, SynthWave.Sine, 0, 0.05, t => 180, t => 0.25 * Pluck(t, 0.0005, 0.012));
            Drive(mix, 1.5);
            return Finish(OutputPeak, mix);
        }

        /// <summary>A last-call dodge's sparkle: high chimes climbing fast over a rising breath of air.</summary>
        public static float[][] Shimmer()
        {
            var rng = new Random(2203);
            float[] mix = Buffer(1.4);
            double[] notes = { 1567.98, 2093.0, 2637.02, 3135.96 }; // G6, C7, E7, G7
            for (int i = 0; i < notes.Length; i++)
                Bell(mix, 0.02 + i * 0.035, notes[i], 0.22, 0.28);

            float[] air = Noise(rng, 0.6);
            Svf(air, SynthFilter.Band, t => Sweep(3000, 10000, t / 0.35), 2.0);
            Normalize(air, 1);
            Shape(air, t => Hold(t, 0.05, 0.15, 0.3));
            Mix(mix, air, 0, 0.12);

            return Finish(OutputPeak, Reverb(mix, 1.2, 0.8, 0.3, 0.35));
        }

        /// <summary>A milestone's run: four quick chimes up a C major chord, the last ringing over a warm low C.</summary>
        public static float[][] MilestoneRun()
        {
            const double root = 1046.5; // C6
            const double gap = 0.065;
            double[] steps = { 1, MajorThird, Fifth, 2 };
            float[] mix = Buffer(1.8);
            for (int i = 0; i < steps.Length; i++)
                Bell(mix, 0.03 + i * gap, root * steps[i], 0.3 + 0.04 * i, i == steps.Length - 1 ? 0.5 : 0.25);

            double top = 0.03 + (steps.Length - 1) * gap;
            Osc(mix, SynthWave.Sine, top, 0.8, t => root / 4, t => 0.35 * Pluck(t, 0.01, 0.3));
            return Finish(OutputPeak, Reverb(mix, 1.5, 0.84, 0.3, 0.35));
        }

        /// <summary>
        /// A rush coming: a second of air and a detuned saw sweeping up two octaves, growing louder, cut off at
        /// its height as the rush's first threat appears.
        /// </summary>
        public static float[][] RushRiser()
        {
            var rng = new Random(2204);
            const double length = 1.1;
            Func<double, double> rising = t =>
            {
                double x = Clamp01(t / length);
                return x * x * Clamp01((length - t) / 0.02);
            };

            float[] mix = Buffer(length + 0.1);
            float[] air = Noise(rng, length);
            Svf(air, SynthFilter.Band, t => Sweep(300, 6000, t / length), 1.8);
            Normalize(air, 1);
            Shape(air, rising);
            Mix(mix, air, 0, 0.5);

            float[] tone = Buffer(length);
            foreach (double detune in new[] { 0.995, 1.005 })
                Osc(tone, SynthWave.Saw, 0, length, t => 110 * detune * Math.Pow(4, t / length), t => 0.5);
            Svf(tone, SynthFilter.Low, t => Sweep(400, 4000, t / length), 1.2);
            Normalize(tone, 1);
            Shape(tone, rising);
            Mix(mix, tone, 0, 0.35);

            return Finish(OutputPeak, Reverb(mix, 0.8, 0.7, 0.4, 0.2));
        }

        /// <summary>
        /// A level reached: a soft swell of air under a run of bells rising through a D major arpeggio, landing on a
        /// bright chord that rings out. Brighter and longer than a milestone's run, without the rush's pad.
        /// </summary>
        public static float[][] LevelUp()
        {
            var rng = new Random(2207);
            const double root = 587.33; // D5
            const double step = 0.085;
            float[] mix = Buffer(2.4);

            float[] air = Noise(rng, 1.1);
            Svf(air, SynthFilter.Band, t => Sweep(500, 3500, t / 0.5), 1.2);
            Normalize(air, 1);
            Shape(air, t => t < 0.45 ? Math.Pow(t / 0.45, 1.5) : Math.Exp(-(t - 0.45) / 0.25));
            Mix(mix, air, 0, 0.22);

            double[] run = { 0.5, 0.5 * MajorThird, 0.5 * Fifth, 1, MajorThird };
            for (int i = 0; i < run.Length; i++)
                Bell(mix, 0.02 + i * step, root * run[i], 0.16, 0.35);

            double chord = 0.02 + run.Length * step;
            foreach (double ratio in new[] { 1, MajorThird, Fifth, 2 })
                Bell(mix, chord, root * ratio, 0.2, 0.9);

            return Finish(OutputPeak, Reverb(mix, 1.5, 0.82, 0.3, 0.35));
        }

        /// <summary>A rush cleared: a bright C major chord struck as chimes over a pad that opens up.</summary>
        public static float[][] RushCleared()
        {
            var rng = new Random(2205);
            const double root = 523.25; // C5
            float[] mix = Buffer(2.2);
            foreach (double ratio in new[] { 1, MajorThird, Fifth, 2 })
                Bell(mix, 0.02, root * ratio, 0.26, 0.6);

            float[] pad = Buffer(1.6);
            foreach (double ratio in new[] { 0.5, 1, MajorThird, Fifth })
            {
                foreach (double detune in new[] { 0.996, 1.004 })
                    Osc(pad, SynthWave.Saw, 0, 1.6, t => root * ratio * detune, t => 1, rng.NextDouble());
            }

            Svf(pad, SynthFilter.Low, t => Sweep(800, 4500, t / 0.25), 1.0);
            Normalize(pad, 1);
            Shape(pad, t => Hold(t, 0.03, 0.35, 0.9));
            Mix(mix, pad, 0, 0.3);

            return Finish(OutputPeak, Reverb(mix, 1.8, 0.86, 0.25, 0.4));
        }
    }
}
