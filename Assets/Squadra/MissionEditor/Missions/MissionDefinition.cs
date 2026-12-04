using System.Collections.Generic;

namespace Squadra.Missions
{
    /// <summary>
    /// A complete mission as its file describes it: identity, the distance scale, the players, the
    /// nodes. It is plain data with no rules of its own; it can hold a
    /// mission that is not valid, and <see cref="MissionValidator"/> says what is wrong with it. It is
    /// not the simulation's match state and knows nothing of factions or node indices.
    /// </summary>
    public sealed class MissionDefinition
    {
        public const int SchemaVersion = 3;
        internal const int VersionBeforeEpicMusic = 2;

        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public bool EpicMusic { get; set; }

        /// <summary>Game distance per unit of map distance.</summary>
        public double DistanceScale { get; set; } = 1d;

        public List<MissionPlayer> Players { get; } = new List<MissionPlayer>();
        public List<MissionNode> Nodes { get; } = new List<MissionNode>();

        public MissionNode FindNode(string id)
        {
            foreach (MissionNode node in Nodes)
                if (MissionRules.SameId(node.Id, id)) return node;
            return null;
        }

        public MissionPlayer FindPlayer(string id)
        {
            foreach (MissionPlayer player in Players)
                if (MissionRules.SameId(player.Id, id)) return player;
            return null;
        }

        /// <summary>A copy that shares nothing with this mission.</summary>
        public MissionDefinition Clone()
        {
            var copy = new MissionDefinition { Id = Id, Name = Name, EpicMusic = EpicMusic, DistanceScale = DistanceScale };
            foreach (MissionPlayer player in Players) copy.Players.Add(new MissionPlayer(player.Id, player.Color));
            foreach (MissionNode node in Nodes) copy.Nodes.Add(node.Clone());
            return copy;
        }
    }
}
