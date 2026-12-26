using Squadra.Simulation;
using Squadra.Visuals;
using TMPro;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Draws the Darts of the sandbox's samples, standing still: the fleet stationed at each world on its
    /// orbit, the two fronts of a battle, and fleets held on their way with their counts.
    /// Places, headings, swarms and colors come from what the mission's fleet layer draws with
    /// (<see cref="DartFormations"/>, <see cref="DartSwarm"/> and the shared
    /// <see cref="FleetStyle"/>), and the Darts' bodies are drawn the same way, by a <see cref="DartPlanes"/>
    /// with the style's mesh and material. Only the movement is left out: Darts do not
    /// orbit, settle, lunge or fire. Each frame is drawn between <see cref="Begin"/> and <see cref="End"/>.
    /// </summary>
    sealed class SandboxDarts
    {
        // Match the mission fleet layer's body order.
        const int BodiesSortingOrder = 9;

        readonly DartPlanes bodies;
        readonly DartRanks ranks = new DartRanks();
        readonly TextMeshPro[] labels;
        readonly bool[] shown;

        /// <summary>Creates the dots and labels of <paramref name="fleets"/> fleets, under <paramref name="parent"/>.</summary>
        public SandboxDarts(Transform parent, TextMeshPro labelTemplate, int fleets)
        {
            bodies = new DartPlanes(parent, BodiesSortingOrder);
            ranks.Prepare();

            labels = new TextMeshPro[fleets];
            shown = new bool[fleets];
            for (int i = 0; i < fleets; i++)
            {
                if (labelTemplate != null) labels[i] = Object.Instantiate(labelTemplate, parent);
            }
        }

        /// <summary>Starts a frame drawn with the Dart mesh and material <paramref name="style"/> has now.</summary>
        public void Begin(FleetStyle style)
        {
            bodies.Begin(style);
            System.Array.Clear(shown, 0, shown.Length);
        }

        /// <summary>
        /// The Darts at a world in <paramref name="state"/>: on its orbit or, in a battle, in the stationed
        /// front facing the attackers' front across the gap, where <paramref name="frontAngle"/> points.
        /// </summary>
        public void Garrison(WorldView world, WorldState state, float frontAngle, DartDisplay display, FleetStyle style)
        {
            if (world.GlobeRadius > 0f) bodies.HideBehind(world.Position, world.GlobeRadius);
            int defenders = DartFormations.StationedDots(state.Darts, display);
            float clearance = 0f;
            WorldOrbit orbit = world.Orbit;
            float laid = state.Fighting ? 0f : 1f;
            for (int side = 0; side < (state.Fighting ? 2 : 1); side++)
            {
                bool stationed = side == 0;
                Color paint = Palette.Of(stationed ? state.Occupant : state.Arriving).linear;
                int count = stationed ? defenders : DartFormations.StationedDots(state.ArrivingDarts, display);
                for (int i = 0; i < count; i++)
                {
                    float angle, radius, speed = 0f;
                    bool low;
                    if (state.Fighting)
                        DartFormations.FormationPlace(world, i, count, defenders, frontAngle, stationed, style,
                            out angle, out radius, out low);
                    else
                    {
                        DartFormations.StartingPlace(i, count, out int number, out int spot);
                        OrbitLane lane = DartFormations.Lane(world, number, count, 0f, 0f, display.OrbitSpeed, style);
                        angle = DartFormations.StartingAngle(lane, number, spot, count, out float along, out float across)
                            + lane.Spread * along;
                        radius = DartFormations.LaneRadius(lane, number, count, angle, across);
                        speed = lane.Speed;
                        low = lane.Low;
                    }
                    Vector2 place = DartFormations.Polar(angle, radius);
                    clearance = Mathf.Max(clearance, DartFormations.Clearance(orbit, place, laid, !state.Fighting));
                    float heading = orbit.Heading(DartFormations.Heading(angle, stationed,
                        state.Fighting ? 1f : 0f, speed), laid);
                    bodies.Add(world.Position + DartFormations.Seen(orbit, place, laid),
                        DartFormations.Pose(orbit, heading, laid), style.DartLength, paint, low,
                        DartFormations.Behind(orbit, place, laid), default, 0f);
                }
            }
            world.PlaceCount(clearance);
        }

        public void Transit(int slot, WorldView source, WorldView target, WorldState targetState, Fleet fleet,
            DartDisplay display, FleetStyle style)
        {
            int dots = DartFormations.TravellingDots(fleet.Darts, display);
            var swarm = new DartSwarm(fleet, dots, source, target, targetState, display, ranks, style);
            swarm.Draw(bodies, fleet.Faction, style);

            TextMeshPro label = labels[slot];
            if (label != null)
            {
                FleetLayer.ShowCount(label, fleet.Faction, fleet.Darts);
                label.transform.position = swarm.LabelPosition;
                if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
            }

            shown[slot] = true;
        }

        /// <summary>Finishes the frame: the labels of fleets not drawn in it are hidden.</summary>
        public void End()
        {
            bodies.End();
            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i]) continue;
                if (labels[i] != null && labels[i].gameObject.activeSelf) labels[i].gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            bodies.Dispose();
            ranks.Dispose();
        }
    }
}
