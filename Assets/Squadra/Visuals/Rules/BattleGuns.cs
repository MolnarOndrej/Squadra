using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Who fires in a battle besides those who shoot somebody down, which <see cref="BattleLosses"/> settles: only a Dart
    /// that has an enemy before its nose and near enough, and a flight together. Such a shot goes just past the enemy, so
    /// that whoever is hit falls.
    /// </summary>
    public sealed class BattleGuns
    {
        // How near and how far off an enemy may be, in the first charge and later, and how far off the nose a bolt may leave,
        // as the cosine of the angle.
        const float Nearest = 0.4f;
        const float Reach = 2.4f;
        const float FirstReach = 2.4f;
        const float First = 0.8f;
        const float Swivels = 0.94f;

        // How far beside the enemy the bolt goes.
        const float Past = 0.17f;

        readonly WorldFlights flights;
        DartFlight firing;
        int last;
        int turn;

        internal BattleGuns(WorldFlights flights) => this.flights = flights;

        public void Clear() => firing = null;

        /// <summary>
        /// Who is to fire next, or null: the next one of the flight that has just fired, or if none of it has an enemy ahead
        /// any more, somebody of another flight, by turns of the one side and the other.
        /// </summary>
        public FlownDart Next()
        {
            if (firing != null && firing.Count > 0)
            {
                FlownDart mate = Next(firing, last + 1);
                if (mate != null) return mate;
            }
            for (int side = 0; side < 2; side++)
            {
                bool defends = (firing == null || firing.Defends) == (side == 1);
                List<DartFlight> all = flights.Side(defends);
                for (int i = 0; i < all.Count; i++)
                {
                    DartFlight flight = all[(turn + i) % all.Count];
                    if (flight == firing) continue;
                    FlownDart gun = Next(flight, 0);
                    if (gun == null) continue;
                    firing = flight;
                    turn += i + 1;
                    return gun;
                }
            }
            firing = null;
            return null;
        }

        FlownDart Next(DartFlight flight, int from)
        {
            if (flight.Circles || flight.Count == 0) return null;
            for (int i = 0; i < flight.Count; i++)
            {
                int seat = (from + i) % flight.Count;
                FlownDart gun = flight.Members[seat];
                if (!float.IsPositiveInfinity(flights.Losses.FiresIn(gun)) || !Bears(gun, 0f, 5.5f, out _)) continue;
                last = seat;
                return gun;
            }
            return null;
        }

        /// <summary>Whether a Dart has an enemy to fire at right now, and where to aim.</summary>
        /// <param name="aside">On which side of the enemy the bolt is to pass: 1 to the left, -1 to the right.</param>
        public bool Bears(FlownDart gun, float aside, float speed, out BattleShot shot)
        {
            shot = default;
            if (gun.Flight == null || !gun.Here || gun.Beyond || gun.Flight.Circles) return false;
            Vector2 from = gun.Pilot.Position, nose = gun.Pilot.Nose;
            float reach = flights.IntoBattle < First ? FirstReach : Reach;
            float best = Swivels;
            foreach (DartFlight flight in flights.Side(!gun.Flight.Defends))
            {
                float near = reach + BattleLosses.Trails;
                if (flight.Circles || Vector2.DistanceSquared(flight.Position, from) > near * near) continue;
                foreach (FlownDart foe in flight.Members)
                {
                    Vector2 way = foe.Pilot.Position - from;
                    float ahead = Vector2.Dot(way, nose);
                    if (ahead < Nearest || ahead > reach || !foe.Here || foe.Beyond) continue;
                    float far = way.Length();
                    if (far > reach || ahead < best * far) continue;
                    // Where it is going to be as the bolt gets there.
                    float takes = far / speed;
                    way += takes * foe.Pilot.Velocity;
                    far = way.Length();
                    takes = far / speed;
                    ahead = Vector2.Dot(way, nose);
                    if (far < 0.5f * Nearest || ahead < best * far) continue;
                    best = ahead / far;
                    var left = new Vector2(-way.Y, way.X) / far;
                    shot = new BattleShot { Gun = gun, Target = foe, Aim = from + way + aside * Past * left, Takes = takes, Defends = gun.Flight.Defends };
                }
            }
            return shot.Gun != null;
        }
    }
}
