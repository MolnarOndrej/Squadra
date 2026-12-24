using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Whether one Dart in flight can hit another at a moment, when it has to fire for that, and how good a shot that is. Both
    /// fly on known ways, so it can be told a moment ahead. The more pressing a shot is, the poorer a one will do.
    /// </summary>
    internal static class BattleAim
    {
        /// <summary>
        /// How pressing a shot is: from 0, as long as there is time for a good one, over 1, where a fair one will do, and 2, where
        /// a poor one will, to 3, where nearly any will.
        /// </summary>
        internal const float Fair = 1f;
        internal const float AtMost = 3f;

        // How fast a bolt flies that is to be somewhere at a time, and the fastest and the slowest that still pass for one.
        const float Speed = 5.5f;
        const float LowSpeed = 3.6f;
        static readonly Limit TopSpeed = new Limit(7.5f, 7.5f, 9.5f, 16f);

        // How near and how far off an enemy may be, how far off the nose as the bolt leaves, and how far off the nose the bolt may
        // go, as the cosines of the angles.
        static readonly Limit Nearest = new Limit(0.35f, 0.2f, 0.12f, 0.05f);
        static readonly Limit Furthest = new Limit(1.6f, 2.2f, 3f, 4.5f);
        static readonly Limit Before = new Limit(0.906f, 0.82f, 0.5f, 0f);
        static readonly Limit Swivels = new Limit(0.966f, 0.92f, 0.64f, 0f);

        // What speaks against a shot: to bend it off the nose, and to be off the best distance by a unit.
        const float PerBend = 4f;
        const float Best = 1f;
        const float PerUnitOff = 0.3f;

        // How fast the bolts of a last salvo are, and by how many units of distance one straight ahead is better than one abeam.
        const float SalvoSpeed = 12f;
        const float PerTurn = 3f;

        /// <summary>From how far off a shot may be fired.</summary>
        internal static float Reach(float pressing) => Furthest.At(pressing);

        /// <summary>
        /// What speaks against a shot that is to get to a target some seconds from now, and in how many it leaves. Infinity if it
        /// can't be done.
        /// </summary>
        /// <param name="there">Where the target is then.</param>
        internal static float Shot(FlownDart gun, FlownDart target, Vector2 there, float left, float pressing, out float fires)
        {
            fires = 0f;
            float furthest = Furthest.At(pressing);
            Vector2 way = there - gun.Pilot.Position;
            float far = way.Length();
            // It turns less than a quarter round until then.
            if (far > furthest + 1f || pressing < 2f && Vector2.Dot(way, gun.Pilot.Nose) < 0f) return float.PositiveInfinity;
            Vector2 nose = default, from = default;
            for (int i = 0; i < 2; i++)
            {
                fires = MathF.Max(0f, left - far / Speed);
                gun.Soon(fires, out from, out nose);
                way = there - from;
                far = way.Length();
            }
            float speed = far / (left - fires);
            float ahead = Vector2.Dot(way, nose) / MathF.Max(1e-3f, far);
            if (speed > TopSpeed.At(pressing) || speed < LowSpeed || ahead < Swivels.At(pressing)) return float.PositiveInfinity;
            target.Soon(fires, out Vector2 at, out _);
            Vector2 off = at - from;
            float apart = off.Length();
            if (apart < Nearest.At(pressing) || apart > furthest || Vector2.Dot(off, nose) < Before.At(pressing) * apart) return float.PositiveInfinity;
            return PerBend * (1f - ahead) + PerUnitOff * MathF.Abs(apart - Best);
        }

        /// <summary>What speaks against firing at a target at once, wherever it is, and how long the bolt takes.</summary>
        internal static float AtOnce(FlownDart gun, FlownDart target, out float takes)
        {
            Vector2 way = target.Pilot.Position - gun.Pilot.Position;
            float far = MathF.Max(1e-3f, way.Length());
            takes = far / SalvoSpeed;
            return far - PerTurn * Vector2.Dot(way, gun.Pilot.Nose) / far;
        }

        /// <summary>Whether a Dart beyond the world is to be seen beside it, seeing how far the outline of the world reaches.</summary>
        internal static bool InSight(Vector2 at, float outline) => at.LengthSquared() > outline * outline;

        /// <summary>Whether the world hides neither a target that is hit at a place nor the bolt on its way there.</summary>
        internal static bool Reaches(FlownDart gun, FlownDart target, Vector2 there, float outline)
        {
            if (!target.Beyond) return true;
            Vector2 way = there - gun.Pilot.Position;
            float along = Math.Clamp(-Vector2.Dot(gun.Pilot.Position, way) / MathF.Max(1e-6f, way.LengthSquared()), 0f, 1f);
            return InSight(there, outline) && InSight(gun.Pilot.Position + along * way, outline);
        }

        // Gives way as a shot gets more pressing.
        readonly struct Limit
        {
            readonly float good, fair, poor, any;

            internal Limit(float good, float fair, float poor, float any)
            {
                this.good = good;
                this.fair = fair;
                this.poor = poor;
                this.any = any;
            }

            internal float At(float pressing)
            {
                if (pressing < 1f) return good + (fair - good) * pressing;
                if (pressing < 2f) return fair + (poor - fair) * (pressing - 1f);
                return poor + (any - poor) * (pressing - 2f);
            }
        }
    }
}
