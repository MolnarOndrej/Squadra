using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>A bolt that is to leave now: who fires it, at whom, where that one is going to be, and in how many seconds the bolt gets there.</summary>
    public struct BattleShot
    {
        public FlownDart Gun;
        public FlownDart Target;
        public Vector2 Aim;
        public float Takes;

        /// <summary>Whether the one who fires defends the world.</summary>
        public bool Defends;

        /// <summary>Whether the target falls as the bolt gets there.</summary>
        public bool Kills;
    }
}
