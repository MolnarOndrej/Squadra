using Squadra.Simulation;
using TMPro;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Draws the Darts of the sandbox's samples, standing still: the fleet stationed at each world on its
    /// orbit, the two fronts of a battle, and fleets held on their way with their counts.
    /// Places, headings, swarms and colors come from what the mission's fleet layer draws with
    /// (<see cref="DartFormations"/>, <see cref="DartSwarm"/> and the shared
    /// <see cref="FleetStyle"/>), and the Darts' bodies are drawn the same way, by a <see cref="DartBatch"/>
    /// with the style's mesh and material, beneath the trails. Only the movement is left out: Darts do not
    /// orbit, settle, lunge or fire. Each frame is drawn between <see cref="Begin"/> and <see cref="End"/>.
    /// </summary>
    sealed class SandboxDarts
    {
        // The moment every sample is drawn at. Nothing moves, so it is always the same picture.
        const float Moment = 0f;

        // Drawn where the mission scene draws its fleets: the bodies just beneath the trails.
        const int DotsSortingOrder = 10;
        const int BodiesSortingOrder = DotsSortingOrder - 1;

        readonly DotBatch batch;
        readonly DartBatch bodies;
        readonly TextMeshPro[] labels;
        readonly bool[] shown;

        /// <summary>Creates the dots and labels of <paramref name="fleets"/> fleets, under <paramref name="parent"/>.</summary>
        public SandboxDarts(Transform parent, Material dotMaterial, TextMeshPro labelTemplate,
            int fleets)
        {
            var go = new GameObject("Dots");
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = dotMaterial;
            renderer.sortingOrder = DotsSortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            batch = new DotBatch(filter);

            var bodiesObject = new GameObject("Dart Bodies");
            bodiesObject.transform.SetParent(parent, false);
            var bodiesRenderer = bodiesObject.AddComponent<MeshRenderer>();
            bodiesRenderer.sortingOrder = BodiesSortingOrder;
            bodiesRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bodiesRenderer.receiveShadows = false;
            bodies = new DartBatch(bodiesObject.AddComponent<MeshFilter>(), bodiesRenderer);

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
            batch.Begin();
            bodies.Begin(style);
            System.Array.Clear(shown, 0, shown.Length);
        }

        /// <summary>
        /// The Darts at a world in <paramref name="state"/>: on its orbit or, in a battle, in the stationed
        /// front facing the attackers' front across the gap, where <paramref name="frontAngle"/> points.
        /// </summary>
        public void Garrison(WorldView world, WorldState state, float frontAngle, DartDisplay display, FleetStyle style)
        {
            Vector4 stationed = style.StationedTint(Palette.Of(state.Occupant));
            float formed = state.Fighting ? 1f : 0f;
            int count = DartFormations.StationedDots(state.Darts, display);
            for (int i = 0; i < count; i++)
            {
                float angle, radius;
                if (state.Fighting)
                    DartFormations.FormationPlace(world, i, count, frontAngle, true, style, out angle, out radius);
                else
                    DartFormations.OrbitPlace(world, i, Moment, display.OrbitSpeed, 0f, style, out angle, out radius);
                bodies.Add(world.Position + DartFormations.Polar(angle, radius),
                    DartFormations.Heading(angle, i, true, formed, display.OrbitSpeed), style.DotSize, stationed);
            }

            if (!state.Fighting) return;

            Vector4 arriving = style.MovingTint(Palette.Of(state.Arriving));
            int attackers = DartFormations.StationedDots(state.ArrivingDarts, display);
            for (int i = 0; i < attackers; i++)
            {
                DartFormations.FormationPlace(world, i, attackers, frontAngle, false, style,
                    out float angle, out float radius);
                bodies.Add(world.Position + DartFormations.Polar(angle, radius),
                    DartFormations.Heading(angle, i, false, 1f, display.OrbitSpeed), style.DotSize, arriving);
            }
        }

        /// <summary>
        /// Fleet number <paramref name="slot"/>, of <paramref name="darts"/> Darts of <paramref name="faction"/>,
        /// <paramref name="progress"/> of the way from <paramref name="source"/> to <paramref name="target"/>
        /// on a flight of <paramref name="duration"/> seconds. It stops short of the target's orbit when it
        /// would form up outside it, as the target's <paramref name="targetState"/> decides.
        /// </summary>
        public void Transit(int slot, WorldView source, WorldView target, WorldState targetState, Faction faction,
            int darts, float progress, double duration, DartDisplay display, FleetStyle style)
        {
            int dots = DartFormations.TravellingDots(darts, display);

            // Seeded like the match's fleets, whose ids count from one.
            var swarm = new DartSwarm(slot + 1, dots, source, target, style)
            {
                Standoff = DartSwarm.FormsUpOutside(faction, targetState) ? 1f : 0f,
            };

            double elapsed = progress * duration;
            swarm.Place(progress, elapsed, duration - elapsed, Moment, style, out Vector2 center, out float formation);
            swarm.Draw(bodies, batch, faction, style);

            TextMeshPro label = labels[slot];
            if (label != null)
            {
                FleetLayer.ShowCount(label, faction, darts);
                label.transform.position = swarm.LabelPosition(center, formation, style);
                if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
            }

            shown[slot] = true;
        }

        /// <summary>Finishes the frame: the labels of fleets not drawn in it are hidden.</summary>
        public void End()
        {
            bodies.End();
            batch.End();
            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i]) continue;
                if (labels[i] != null && labels[i].gameObject.activeSelf) labels[i].gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            bodies.Dispose();
            batch.Dispose();
        }
    }
}
