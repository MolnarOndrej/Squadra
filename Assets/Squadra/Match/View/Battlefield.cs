using System;
using System.Collections.Generic;
using Squadra.Preparation;
using Squadra.Simulation;
using Squadra.Viewpoint;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Squadra
{
    /// <summary>
    /// Builds a prepared mission's worlds in the scene: one copy of the world template per world, at its
    /// game position and radius, with the surface and name its look was given, in front of the space
    /// backdrop the mission was given. It also works out the area the worlds take, with what is drawn
    /// around them, for the camera to show, the bands the HUD covers, and where the camera opens for a
    /// mission or a Sandbox run. It decides no rule and rolls no look of its own.
    /// </summary>
    static class Battlefield
    {
        // Room around a world for what is drawn beside it: the Darts on its orbit, the texts that float up
        // above it, and the count and caption below it, which are wider than a small world.
        const float SideRoom = 0.4f;
        const float CaptionHalfWidth = 2.6f;
        const float TopRoom = 1.0f;
        const float BottomRoom = 1.5f;

        /// <summary>
        /// The shares of the screen's height kept clear for the HUD's top bar and its hint line. The
        /// Sandbox keeps the same bands, where its menu sits.
        /// </summary>
        public static readonly CoveredEdges HudBands = new CoveredEdges(0.16, 0.09, 0, 0);

        /// <summary>
        /// The mission's worlds, by match index. Throws when the looks have no surface for a world, which
        /// preparation rules out: an unknown variant is never quietly replaced by another.
        /// </summary>
        public static WorldView[] Build(PreparedMission mission, WorldView template, WorldLooks looks)
        {
            var worlds = new WorldView[mission.Worlds.Count];
            foreach (PreparedWorld world in mission.Worlds)
            {
                if (looks == null || !looks.TryGetSurface(world.Kind, world.Look.VariantId, out Material surface))
                {
                    throw new InvalidOperationException("There is no " + world.Kind + " surface \"" + world.Look.VariantId
                        + "\" for node " + world.NodeId + " of " + mission.Id + ".");
                }

                WorldView view = Object.Instantiate(template, template.transform.parent);
                view.name = world.Look.Name + " (" + world.NodeId + ")";
                view.Setup(world.Look.Name, new Vector2(world.Position.X, world.Position.Y), world.Radius, surface);
                view.gameObject.SetActive(true);
                worlds[world.Index] = view;
            }

            return worlds;
        }

        /// <summary>
        /// Puts the mission's space backdrop behind the battlefield. Throws when the looks have no such
        /// backdrop, which preparation rules out.
        /// </summary>
        public static void ShowBackdrop(PreparedMission mission, Backdrop backdrop, WorldLooks looks)
        {
            string id = mission.Assignment.BackdropId;
            if (looks == null || !looks.TryGetBackdrop(id, out Material material))
                throw new InvalidOperationException("There is no space backdrop \"" + id + "\" for " + mission.Id + ".");

            backdrop.Show(material);
        }

        /// <summary>
        /// The area the worlds take: every world with room for what is drawn around it. Worlds stay where
        /// the mission put them; only the view is fitted to them.
        /// </summary>
        public static Rect Frame(IReadOnlyList<WorldView> worlds)
        {
            if (worlds.Count == 0) return new Rect(0f, 0f, 0f, 0f);

            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            foreach (WorldView world in worlds)
            {
                Vector2 center = world.Position;
                float orbit = world.OrbitRadius;
                float side = Mathf.Max(orbit + SideRoom, CaptionHalfWidth);
                xMin = Mathf.Min(xMin, center.x - side);
                xMax = Mathf.Max(xMax, center.x + side);
                yMin = Mathf.Min(yMin, center.y - orbit - BottomRoom);
                yMax = Mathf.Max(yMax, center.y + orbit + TopRoom);
            }

            return new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        /// <summary>
        /// Opens the camera on the worlds' <see cref="Frame"/>, clear of <paramref name="coveredEdges"/>,
        /// at the starting view on one of the worlds <paramref name="player"/> owns as
        /// <paramref name="match"/> starts. <paramref name="worlds"/> are by match index.
        /// </summary>
        public static void OpenCamera(CameraRig rig, IReadOnlyList<WorldView> worlds, Match match, Faction player,
            CoveredEdges coveredEdges)
        {
            var startingWorlds = new List<Vector2>();
            for (int i = 0; i < worlds.Count; i++)
            {
                if (match.Nodes[i].Owner == player) startingWorlds.Add(worlds[i].Position);
            }

            rig.Open(Frame(worlds), coveredEdges, startingWorlds);
        }
    }
}
