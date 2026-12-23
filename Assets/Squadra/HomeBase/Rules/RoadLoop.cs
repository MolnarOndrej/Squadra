using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// A round trip on a road with two lanes: out on the right-hand one, round a half circle at the end, back on the
    /// other, and round again.
    /// </summary>
    public readonly struct RoadLoop
    {
        readonly Vector2 start;
        readonly Vector2 along;
        readonly Vector2 right;
        readonly float road;
        readonly float lane;

        /// <param name="lane">How far the middle of a lane lies from the middle of the road.</param>
        public RoadLoop(Vector2 start, Vector2 end, float lane)
        {
            road = Vector2.Distance(start, end);
            if (road <= 0f) throw new ArgumentException("A road needs two ends.", nameof(end));
            if (lane <= 0f) throw new ArgumentOutOfRangeException(nameof(lane));

            this.start = start;
            this.lane = lane;
            along = (end - start) / road;
            right = new Vector2(along.Y, -along.X);
        }

        /// <summary>The whole round.</summary>
        public float Length => 2f * (road + MathF.PI * lane);

        /// <param name="distance">How far along the round; past its end it goes on from the start.</param>
        /// <param name="way">Which way it goes there, one unit long.</param>
        /// <param name="share">How far along the road that is, from 0 at its start to 1 at its end.</param>
        public void At(float distance, out Vector2 point, out Vector2 way, out float share)
        {
            float bend = MathF.PI * lane;
            float at = distance % Length;
            if (at < 0f) at += Length;

            bool back = at >= road + bend;
            if (back) at -= road + bend;
            // The way back is the way out seen from the other end.
            Vector2 from = back ? start + along * road : start;
            Vector2 ahead = back ? -along : along;
            Vector2 side = back ? -right : right;
            if (at <= road)
            {
                point = from + ahead * at + side * lane;
                way = ahead;
                share = back ? 1f - at / road : at / road;
                return;
            }

            float angle = (at - road) / lane;
            point = from + ahead * (road + MathF.Sin(angle) * lane) + side * (MathF.Cos(angle) * lane);
            way = ahead * MathF.Cos(angle) - side * MathF.Sin(angle);
            share = back ? 0f : 1f;
        }
    }
}
