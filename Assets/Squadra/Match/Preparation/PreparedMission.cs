using System;
using System.Collections.Generic;
using Squadra.Simulation;

namespace Squadra.Preparation
{
    /// <summary>
    /// A read-only mission ready to play, with its identity, starting worlds and looks. Every attempt
    /// uses <see cref="CreateConfig"/> to start from a fresh configuration.
    /// </summary>
    public sealed class PreparedMission
    {
        readonly List<Faction> players;
        readonly List<PreparedWorld> worlds;
        readonly Dictionary<string, int> indices = new Dictionary<string, int>(StringComparer.Ordinal);

        internal PreparedMission(string id, string name, bool epicMusic, List<Faction> players, Faction human,
            List<PreparedWorld> worlds, WorldAssignment assignment)
        {
            Id = id;
            Name = name;
            EpicMusic = epicMusic;
            this.players = players;
            Human = human;
            this.worlds = worlds;
            Assignment = assignment;
            foreach (PreparedWorld world in worlds)
                indices.Add(world.NodeId, world.Index);
        }

        /// <summary>The mission's ID: the campaign entry's ID and the file's name.</summary>
        public string Id { get; }

        /// <summary>The name the author gave the mission.</summary>
        public string Name { get; }
        public bool EpicMusic { get; }

        /// <summary>Everyone taking part, in the order of the file's player list. Results keep this order after the human.</summary>
        public IReadOnlyList<Faction> Players => players;

        /// <summary>The player at the controls.</summary>
        public Faction Human { get; }

        /// <summary>The worlds in match index order, which is the order of the file's node list.</summary>
        public IReadOnlyList<PreparedWorld> Worlds => worlds;

        /// <summary>The look of every world, by mission and node ID.</summary>
        public WorldAssignment Assignment { get; }

        /// <summary>The match index of a node ID, or -1 for a node this mission does not have.</summary>
        public int IndexOf(string nodeId)
        {
            return nodeId != null && indices.TryGetValue(nodeId, out int index) ? index : -1;
        }

        /// <summary>
        /// A new match configuration with this mission's players and worlds. The match rules (fleet speed,
        /// capture, battles) keep their defaults for the caller to set.
        /// </summary>
        public MatchConfig CreateConfig()
        {
            var config = new MatchConfig { Human = Human };
            foreach (Faction player in players)
                config.Players.Add(new MatchPlayer(player));

            foreach (PreparedWorld world in worlds)
            {
                switch (world.Kind)
                {
                    case NodeKind.Planet:
                        config.Nodes.Add(NodeConfig.Planet(world.Position, world.Owner, world.Darts));
                        break;
                    case NodeKind.Moon:
                        config.Nodes.Add(NodeConfig.Moon(world.Position, world.Owner, world.Darts));
                        break;
                    default:
                        config.Nodes.Add(NodeConfig.Asteroid(world.Position, world.Owner, world.Darts));
                        break;
                }
            }

            return config;
        }
    }
}
