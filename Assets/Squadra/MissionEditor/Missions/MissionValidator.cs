using System;
using System.Collections.Generic;
using System.Text;

namespace Squadra.Missions
{
    /// <summary>
    /// The one judge of a mission definition, used for a file being opened, for the mission being
    /// edited and before every save. Errors are things the format forbids. Warnings describe a layout
    /// with multiple nodes at the same position. Playability is checked during mission preparation.
    /// </summary>
    public static class MissionValidator
    {
        public static MissionValidation Validate(MissionDefinition mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));

            var issues = new List<MissionIssue>();
            CheckMission(mission, issues);
            CheckPlayers(mission, issues);
            CheckNodes(mission, issues);

            // A layout is only worth describing once the mission itself is sound.
            if (issues.Count == 0) AddCoincidentNodes(mission, issues);
            return new MissionValidation(issues);
        }

        // ------------------------------------------------------------------ errors

        static void CheckMission(MissionDefinition mission, List<MissionIssue> issues)
        {
            if (!MissionRules.IsValidId(mission.Id))
                issues.Add(Error(IssueCode.InvalidId, "id",
                    "The mission ID " + Quote(mission.Id) + " is not valid. " + MissionRules.IdRule));

            if (mission.Name == null)
                issues.Add(Error(IssueCode.InvalidName, "name", "The mission has no name. Give it one, even an empty one."));

            double scale = mission.DistanceScale;
            if (!MissionRules.IsFinite(scale) || scale <= 0d)
                issues.Add(Error(IssueCode.InvalidDistanceScale, "map.distanceScale",
                    "The distance scale is " + MissionNumbers.Format(scale) + ". It must be a number greater than 0."));
            else if (scale > MissionRules.MaxDistanceScale)
                issues.Add(Error(IssueCode.InvalidDistanceScale, "map.distanceScale",
                    "The distance scale is " + MissionNumbers.Format(scale) + ". The largest supported scale is "
                    + MissionNumbers.Format(MissionRules.MaxDistanceScale) + "."));
        }

        static void CheckPlayers(MissionDefinition mission, List<MissionIssue> issues)
        {
            if (mission.Players.Count > MissionRules.MaxPlayers)
                issues.Add(Error(IssueCode.TooManyPlayers, "players",
                    "The mission has " + mission.Players.Count + " players. A mission can have at most "
                    + MissionRules.MaxPlayers + "; remove the others."));

            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            var colors = new Dictionary<PlayerColor, int>();
            for (int i = 0; i < mission.Players.Count; i++)
            {
                MissionPlayer player = mission.Players[i];
                string at = "players[" + i + "]";
                if (player == null)
                {
                    issues.Add(Error(IssueCode.WrongType, at, "This player entry is empty."));
                    continue;
                }

                if (!MissionRules.IsValidId(player.Id))
                    issues.Add(Error(IssueCode.InvalidId, at + ".id",
                        "The player ID " + Quote(player.Id) + " is not valid. " + MissionRules.IdRule));
                else if (ids.TryGetValue(player.Id, out int first))
                    issues.Add(Error(IssueCode.DuplicateId, at + ".id",
                        "The player ID " + Quote(player.Id) + " is already used by players[" + first
                        + "]. Every player needs its own ID."));
                else
                    ids.Add(player.Id, i);

                if (!MissionRules.IsDefined(player.Color))
                    issues.Add(Error(IssueCode.UnsupportedColor, at + ".color",
                        "Player " + Quote(player.Id) + " has a color this version does not know. Use one of: "
                        + ColorList() + "."));
                else if (colors.TryGetValue(player.Color, out int other))
                    issues.Add(Error(IssueCode.DuplicateColor, at + ".color",
                        "Player " + Quote(player.Id) + " is " + MissionRules.NameOf(player.Color)
                        + ", the same color as player " + Quote(mission.Players[other].Id)
                        + ". Every player needs a color of its own."));
                else
                    colors.Add(player.Color, i);
            }
        }

        static void CheckNodes(MissionDefinition mission, List<MissionIssue> issues)
        {
            var ids = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < mission.Nodes.Count; i++)
            {
                MissionNode node = mission.Nodes[i];
                string at = "nodes[" + i + "]";
                if (node == null)
                {
                    issues.Add(Error(IssueCode.WrongType, at, "This node entry is empty."));
                    continue;
                }

                if (!MissionRules.IsValidId(node.Id))
                    issues.Add(Error(IssueCode.InvalidId, at + ".id",
                        "The node ID " + Quote(node.Id) + " is not valid. " + MissionRules.IdRule));
                else if (ids.TryGetValue(node.Id, out int first))
                    issues.Add(Error(IssueCode.DuplicateId, at + ".id",
                        "The node ID " + Quote(node.Id) + " is already used by nodes[" + first
                        + "]. Every node needs its own ID.", node.Id));
                else
                    ids.Add(node.Id, i);

                if (!MissionRules.IsDefined(node.Type))
                    issues.Add(Error(IssueCode.UnsupportedNodeType, at + ".type",
                        "Node " + Quote(node.Id) + " has a type this version does not know. Use "
                        + MissionRules.TypeNameList + ".", node.Id));

                CheckSize(node, at + ".size", issues);

                CheckCoordinate(node, node.X, at + ".position.x", "X", issues);
                CheckCoordinate(node, node.Y, at + ".position.y", "Y", issues);

                if (node.Darts < 0)
                    issues.Add(Error(IssueCode.InvalidDarts, at + ".darts",
                        "Node " + Quote(node.Id) + " starts with " + node.Darts
                        + " Darts. The number must be a whole number from 0 to " + MissionRules.MaxDarts + ".",
                        node.Id));

                if (node.Owner != null && mission.FindPlayer(node.Owner) == null)
                    issues.Add(Error(IssueCode.UnknownOwner, at + ".owner",
                        "Node " + Quote(node.Id) + " is owned by " + Quote(node.Owner)
                        + ", which is not a player of this mission. Add that player or make the node neutral (null).",
                        node.Id));
            }
        }

        static void CheckCoordinate(MissionNode node, double value, string at, string axis, List<MissionIssue> issues)
        {
            if (MissionRules.IsValidCoordinate(value)) return;

            string problem = MissionRules.IsFinite(value)
                ? "is " + MissionNumbers.Format(value) + ", outside the supported range of "
                  + MissionNumbers.Format(-MissionRules.MaxCoordinate) + " to "
                  + MissionNumbers.Format(MissionRules.MaxCoordinate)
                : "is not a finite number";
            issues.Add(Error(IssueCode.InvalidCoordinate, at,
                "The " + axis + " coordinate of node " + Quote(node.Id) + " " + problem + ".", node.Id));
        }

        static void CheckSize(MissionNode node, string at, List<MissionIssue> issues)
        {
            if (MissionRules.IsValidNodeSize(node.Size)) return;

            string problem = MissionRules.IsFinite(node.Size)
                ? "is " + MissionNumbers.Format(node.Size) + ", outside the supported range of "
                  + MissionNumbers.Format(MissionRules.MinNodeSize) + " to "
                  + MissionNumbers.Format(MissionRules.MaxNodeSize)
                : "is not a finite number";
            issues.Add(Error(IssueCode.InvalidSize, at,
                "The size of node " + Quote(node.Id) + " " + problem + ". Size is the body's radius in game world units.",
                node.Id));
        }

        // ------------------------------------------------------------------ warnings

        static void AddCoincidentNodes(MissionDefinition mission, List<MissionIssue> issues)
        {
            var groups = new Dictionary<(double, double), List<MissionNode>>();
            var order = new List<List<MissionNode>>();
            foreach (MissionNode node in mission.Nodes)
            {
                // Adding zero turns -0 into 0, so the two spellings of the origin are one place.
                var key = (node.X + 0d, node.Y + 0d);
                if (!groups.TryGetValue(key, out List<MissionNode> group))
                {
                    group = new List<MissionNode>();
                    groups.Add(key, group);
                    order.Add(group);
                }

                group.Add(node);
            }

            foreach (List<MissionNode> group in order)
            {
                if (group.Count < 2) continue;

                MissionNode first = group[0];
                issues.Add(new MissionIssue(IssueSeverity.Warning, IssueCode.CoincidentNodes, "nodes",
                    "Nodes " + IdList(group) + " are at the same position (" + MissionNumbers.Format(first.X) + ", "
                    + MissionNumbers.Format(first.Y) + "). Move one of them if that is not intended.",
                    first.Id));
            }
        }

        // ------------------------------------------------------------------ wording

        static MissionIssue Error(IssueCode code, string location, string message, string nodeId = null)
        {
            return new MissionIssue(IssueSeverity.Error, code, location, message, nodeId);
        }

        static string Quote(string text)
        {
            return text == null ? "(none)" : "\"" + text + "\"";
        }

        static string IdList(List<MissionNode> nodes)
        {
            const int shown = 6;
            var text = new StringBuilder();
            for (int i = 0; i < nodes.Count && i < shown; i++)
            {
                if (i > 0) text.Append(i == nodes.Count - 1 ? " and " : ", ");
                text.Append(nodes[i].Id);
            }

            if (nodes.Count > shown) text.Append(" and ").Append(nodes.Count - shown).Append(" more");
            return text.ToString();
        }

        static string ColorList()
        {
            var text = new StringBuilder();
            foreach (PlayerColor color in MissionRules.AllColors)
            {
                if (text.Length > 0) text.Append(", ");
                text.Append(MissionRules.NameOf(color));
            }

            return text.ToString();
        }
    }
}
