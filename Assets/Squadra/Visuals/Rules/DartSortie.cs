using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How one Dart fights: from its post it flies at an enemy with its guns on it, breaks away hard before they
    /// meet, swings back round to its post and comes in again. It decides where to go and what to face, and a
    /// <see cref="DartPilot"/> flies it there. Positions are offsets from the world the battle is fought at, which
    /// it flies around. Only what is shown: the match decides who falls. It also takes a Dart into its orbit, after a
    /// fight or when it lands.
    /// </summary>
    public struct DartSortie
    {
        public const float MusterSpeed = 2.3f;
        public const float StrikeSpeed = 2f;
        const float BreakSpeed = 2.1f;
        const float RegroupSpeed = 1.9f;
        const float CatchUpSpeed = 2.7f;
        const float HomeSpeed = 0.85f;
        const float SlowestMuster = 1.1f;
        const float PastPost = 1.3f;
        const float PassSpeed = 1.45f;

        // How far away an enemy may be to fire at it, and how far off the nose.
        const float Range = 2.6f;
        const float OnTarget = 0.985f;

        // How far from its post it strays, so that a battle stays where the fleets met.
        const float Leash = 1.5f;

        // How hard it swings round to join those it has passed.
        const float TightSwing = 0.42f;
        const float WideSwing = 0.6f;

        // Bolts take a while to get there. Guns are held ahead of an enemy that crosses.
        const float BoltSpeed = 5.5f;

        /// <summary>Where it starts out from and comes back to.</summary>
        public Vector2 Post;

        /// <summary>How close to an enemy it goes before it breaks away.</summary>
        public float Nerve;

        /// <summary>How fast it goes round its world while it circles, in radians per second.</summary>
        public float Round;

        /// <summary>The side it passes an enemy on and breaks away to, -1 or 1.</summary>
        public float Side;

        /// <summary>In how many seconds the fight begins. Nobody gets to a post long before.</summary>
        public float Due;

        public SortiePhase Phase { get; private set; }

        /// <summary>Seconds since the phase began. Below zero it has yet to begin.</summary>
        public float Time { get; private set; }

        /// <summary>The velocity it is to have, and what to hold its nose on, if anything.</summary>
        public Vector2 Wanted { get; private set; }
        public Vector2 Face { get; private set; }

        /// <summary>True while its guns bear on the enemy.</summary>
        public bool Bears { get; private set; }

        /// <summary>True for one on its way back whose guns come to bear on another enemy: it goes for that one at once.</summary>
        public readonly bool Tempts(in DartPilot me, Vector2 foe)
        {
            if (Phase != SortiePhase.Regroup && (Phase != SortiePhase.Break || Time < 0.3f)) return false;
            if (Vector2.DistanceSquared(foe, Post) > Leash * Leash) return false;
            Vector2 way = foe - me.Position;
            float distance = way.Length();
            return distance > Nerve + 0.25f && distance < Range && Vector2.Dot(way, me.Nose) > 0.94f * distance;
        }

        /// <summary>True when it needs an enemy to fly at.</summary>
        public readonly bool Ready => Phase == SortiePhase.Strike ? false : Phase != SortiePhase.Circle && Time >= 0f && ready;
        bool ready;
        bool through;
        float swing;

        public void Begin(SortiePhase phase, float wait = 0f)
        {
            Phase = phase;
            Time = -wait;
            ready = false;
            through = false;
            swing = 0f;
        }

        /// <param name="clear">How far from the world it keeps.</param>
        /// <param name="front">The direction the enemy comes from, or is at.</param>
        /// <param name="foe">The enemy it flies at, if it has one.</param>
        public void Decide(in DartPilot me, float clear, Vector2 front, bool hasFoe, Vector2 foe, Vector2 foeVelocity,
            float seconds)
        {
            Time += seconds;
            Due = MathF.Max(0f, Due - seconds);
            Face = default;
            Bears = false;
            Vector2 lead = foe + foeVelocity * (Vector2.Distance(foe, me.Position) / BoltSpeed) - me.Position;
            float distance = lead.Length();
            if (hasFoe && distance > 1e-3f)
                Bears = distance < Range && Vector2.Dot(lead / distance, me.Nose) > OnTarget;

            switch (Phase)
            {
                case SortiePhase.Circle:
                    {
                        // Round at the height it has: a little inwards, or it would drift out of the bend.
                        Wanted = new Vector2(-me.Position.Y, me.Position.X) * Round - me.Position * (0.22f * Round * Round);
                        if (Time >= 0f) Begin(SortiePhase.Muster);
                        break;
                    }
                case SortiePhase.Muster:
                    {
                        Vector2 way = Post - me.Position;
                        float left = way.Length();
                        // Nobody waits at a post. A fight between fleets that stand still first looks arranged.
                        through |= left < 0.35f;
                        ready = through || left < 1.2f;
                        if (through)
                        {
                            Wanted = front * PastPost;
                            if (Vector2.Dot(way, front) < -0.7f) Begin(SortiePhase.Regroup);
                            break;
                        }
                        // Straight on for one that starts out over its world, or beyond it: it is out from there soonest.
                        Vector2 course = me.Position.Length() < clear && left > 1e-3f ? way / left : Around(me.Position, Post, clear, me.Velocity);
                        // One that faces the other way turns nearly on the spot, or its turn would take it over its world.
                        float turned = Math.Clamp(0.6f + 0.6f * Vector2.Dot(course, me.Nose), 0.3f, 1f);
                        Wanted = course * (turned * Math.Clamp(left / MathF.Max(Due, 0.1f), SlowestMuster, MusterSpeed));
                        break;
                    }
                case SortiePhase.Strike:
                    {
                        if (!hasFoe)
                        {
                            Begin(SortiePhase.Regroup);
                            goto case SortiePhase.Regroup;
                        }
                        Vector2 across = distance > 1e-3f ? new Vector2(-lead.Y, lead.X) / distance : default;
                        Wanted = Around(me.Position, me.Position + lead + across * (0.3f * Nerve * Side), clear, me.Velocity) * StrikeSpeed;
                        if (distance < Nerve || Time > 1.8f || Astray(me)) Begin(SortiePhase.Break);
                        break;
                    }
                case SortiePhase.Break:
                    {
                        // Keep turning the same way until the post is ahead.
                        Vector2 back = Around(me.Position, Post, clear, me.Velocity);
                        Vector2 nose = me.Nose;
                        Vector2 turn = nose + new Vector2(-nose.Y, nose.X) * (2f * Side);
                        Wanted = Around(me.Position, me.Position + turn * 0.4f, clear, me.Velocity) * BreakSpeed;
                        if (Time > 0.12f && Vector2.Dot(back, nose) > 0.35f || Time > 1.1f || Astray(me)) Begin(SortiePhase.Regroup);
                        break;
                    }
                case SortiePhase.Regroup:
                    {
                        Wanted = Around(me.Position, Post, clear, me.Velocity) * RegroupSpeed;
                        ready = Vector2.Distance(me.Position, Post) < 0.6f || Time > 0.8f && !Astray(me);
                        break;
                    }
            }
        }

        readonly bool Astray(in DartPilot me) => Vector2.DistanceSquared(me.Position, Post) > Leash * Leash;

        /// <summary>
        /// Has it turn onto its way round the world after a fight. It is <see cref="Ready"/> once it flies that way,
        /// slowly enough to join those in orbit.
        /// </summary>
        /// <param name="radius">How far out the orbit is.</param>
        /// <param name="way">The way the orbit goes round: 1 counter-clockwise, -1 clockwise.</param>
        public void ComeHome(in DartPilot me, float clear, float radius, float way, float seconds)
        {
            Time += seconds;
            Face = default;
            Bears = false;
            float away = me.Position.Length();
            float speed = me.Velocity.Length();
            // At first it only flies on, so that a fleet does not turn round as one.
            Vector2 course = Time < 0f ? Around(me.Position, me.Position + me.Nose, clear, me.Velocity)
                : Along(me.Position, radius, way);
            Wanted = course * (Time < 0f ? MathF.Min(speed, RegroupSpeed) : HomeSpeed + Math.Clamp(away - radius - 0.5f, 0f, 1f));
            ready = away > clear && speed < 1.2f * HomeSpeed && Vector2.Dot(me.Velocity, course) > 0.9f * speed && MathF.Abs(me.Turn) < 1.5f;
        }

        /// <summary>
        /// Has it fly round the world against the way of the orbit. Near its place it swings round, and it is
        /// <see cref="Ready"/> to join the others once it flies their way.
        /// </summary>
        /// <param name="radius">How far from the world it flies.</param>
        /// <param name="way">The way the orbit goes round: 1 counter-clockwise, -1 clockwise.</param>
        /// <param name="near">True once its place is near.</param>
        /// <param name="inward">Which way it swings: toward the world, where the orbit is seen in front of it, or away.</param>
        public void PassBy(in DartPilot me, float radius, float way, bool near, bool inward, float seconds)
        {
            Time += seconds;
            Face = default;
            Bears = false;
            Wanted = Along(me.Position, radius, -way) * PassSpeed;
            if (!near) return;
            Vector2 nose = me.Nose;
            Vector2 left = new Vector2(-nose.Y, nose.X);
            Vector2 flow = new Vector2(-me.Position.Y, me.Position.X) * (way / MathF.Max(me.Position.Length(), 1e-3f));
            ready = Vector2.Dot(nose, flow) > 0.4f;
            // Against a clockwise orbit it has the world on its left. Once it swings it does not change its mind.
            if (swing == 0f) swing = inward ? -way * TightSwing : way * WideSwing;
            Wanted = Vector2.Normalize(nose + left * swing) * PassSpeed;
        }

        // The way to go round the world at a distance from it, and to get there first.
        static Vector2 Along(Vector2 from, float radius, float way)
        {
            float away = MathF.Max(from.Length(), 1e-3f);
            Vector2 outward = from / away;
            return Vector2.Normalize(new Vector2(-outward.Y, outward.X) * way + outward * Math.Clamp(1.6f * (radius - away), -2.5f, 0.9f));
        }

        /// <summary>Has it keep a place beside another Dart, which leads, instead of deciding for itself.</summary>
        /// <param name="aside">Its place, ahead of the leader and to its left.</param>
        public void Keep(in DartPilot me, in DartPilot lead, in DartSortie leads, Vector2 aside, float clear)
        {
            Phase = leads.Phase;
            Time = leads.Time;
            Side = leads.Side;
            ready = false;
            Face = default;
            Bears = leads.Bears;
            Vector2 nose = lead.Nose;
            Vector2 way = lead.Position + nose * aside.X + new Vector2(-nose.Y, nose.X) * aside.Y - me.Position;
            float left = way.Length();
            if (left > 0.8f)
            {
                Wanted = Around(me.Position, me.Position + way, clear, me.Velocity) * CatchUpSpeed;
                Bears = false;
                return;
            }
            Wanted = lead.Velocity + way * 2.4f;
        }

        /// <summary>The way to go to get somewhere without flying over the world, of length 1.</summary>
        public static Vector2 Around(Vector2 from, Vector2 to, float clear, Vector2 going)
        {
            Vector2 way = to - from;
            float length = way.Length();
            if (length < 1e-5f) return default;
            way /= length;
            float away = from.Length();
            float ahead = Math.Clamp(-Vector2.Dot(from, way), 0f, length);
            if (away < 1e-4f || (from + way * ahead).LengthSquared() >= clear * clear) return way;

            // Along the edge, the shorter way round. One on its way round does not turn back at the last moment.
            Vector2 outward = from / away;
            var round = new Vector2(-outward.Y, outward.X);
            float side = Vector2.Dot(way, round);
            float moves = Vector2.Dot(going, round);
            if (MathF.Abs(side) < 0.35f && MathF.Abs(moves) > 0.2f) side = moves;
            if (side < 0f) round = -round;
            float close = MathF.Min(1f, clear / away);
            Vector2 edge = round * close - outward * MathF.Sqrt(1f - close * close);
            if (away < clear) edge = Vector2.Normalize(edge + outward * (6f * (clear - away)));
            return edge;
        }
    }
}
