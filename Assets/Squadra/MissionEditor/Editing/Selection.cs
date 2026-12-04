using System;
using Squadra.Missions;

namespace Squadra.MissionEditing
{
    /// <summary>The one object the author has selected: a node or nothing.</summary>
    public readonly struct Selection : IEquatable<Selection>
    {
        Selection(SelectionKind kind, string nodeId)
        {
            Kind = kind;
            NodeId = nodeId;
        }

        public SelectionKind Kind { get; }

        /// <summary>The selected node.</summary>
        public string NodeId { get; }


        public static readonly Selection None = default;

        public static Selection Node(string id)
        {
            return new Selection(SelectionKind.Node, id);
        }

        public bool IsNode(string id)
        {
            return Kind == SelectionKind.Node && MissionRules.SameId(NodeId, id);
        }

        public bool Equals(Selection other)
        {
            if (Kind != other.Kind) return false;
            return MissionRules.SameId(NodeId, other.NodeId);
        }

        public override bool Equals(object obj)
        {
            return obj is Selection other && Equals(other);
        }

        public override int GetHashCode()
        {
            return NodeId != null ? StringComparer.Ordinal.GetHashCode(NodeId) : 0;
        }
    }
}
