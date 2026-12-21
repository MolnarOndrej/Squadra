using System;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// What one launch sends: one bolt, bar, salvo or Orb along a lane, or a crossfire, two threats along two
    /// different lanes, launched together so they reach the Dart at the same moment, that at least one move escapes.
    /// </summary>
    public readonly struct DodgeVolley
    {
        /// <summary>A launch that sends one thing.</summary>
        public DodgeVolley(DodgeLaunch launch)
        {
            First = launch;
            Second = default;
            IsCrossfire = false;
        }

        /// <summary>A crossfire of <paramref name="first"/> and <paramref name="second"/>.</summary>
        /// <exception cref="ArgumentException">
        /// Either is an Orb, both come along the same lane, or no move escapes both.
        /// </exception>
        public DodgeVolley(DodgeLaunch first, DodgeLaunch second)
        {
            if (first.Kind == IncomingKind.Orb || second.Kind == IncomingKind.Orb)
                throw new ArgumentException("A crossfire sends two threats, never an Orb.", nameof(second));
            if (first.Lane == second.Lane)
                throw new ArgumentException("A crossfire's threats come along two different lanes.", nameof(second));
            if (!HaveCommonEscape(first, second))
                throw new ArgumentException("No move escapes both a " + first.Kind + " from " + first.Lane + " and a "
                    + second.Kind + " from " + second.Lane + ".", nameof(second));

            First = first;
            Second = second;
            IsCrossfire = true;
        }

        public DodgeLaunch First { get; }

        /// <summary>A crossfire's second threat; meaningless for a launch that sends one thing.</summary>
        public DodgeLaunch Second { get; }

        /// <summary>True for two threats at once.</summary>
        public bool IsCrossfire { get; }

        /// <summary>True when some move takes the Dart to a spot that neither threat passes through.</summary>
        public static bool HaveCommonEscape(DodgeLaunch first, DodgeLaunch second)
        {
            foreach (DodgeManoeuvre move in DodgeControls.Moves)
            {
                DodgeSpot spot = DodgeControls.SpotOf(move);
                if (!DodgeControls.Covers(first.Lane, first.Kind, first.Gap, spot)
                    && !DodgeControls.Covers(second.Lane, second.Kind, second.Gap, spot))
                    return true;
            }

            return false;
        }
    }
}
