using Squadra.Pause;

namespace Squadra
{
    /// <summary>
    /// What the <see cref="PauseMenu"/> controls: a mission's <see cref="GameController"/>, a
    /// <see cref="SandboxRun"/> or a <see cref="DodgePracticeRun"/>. The menu handles navigation and
    /// confirmation; the run handles freezing, restarting, playing its way out and leaving.
    /// </summary>
    public interface IPausableRun
    {
        /// <summary>False once the run is on its way out: there is nothing left to pause.</summary>
        bool CanPause { get; }

        /// <summary>
        /// True when the pause menu offers Restart. Read once, when the menu starts: a run offers it for
        /// as long as it lasts, or never.
        /// </summary>
        bool OffersRestart { get; }

        /// <summary>True when the pause scrim takes over from an active results backdrop.</summary>
        bool HasResultsBackdrop { get; }

        /// <summary>
        /// Freezes the run under the pause menu, or releases it. Returns false when nothing changed:
        /// already in that state, or the run is on its way out.
        /// </summary>
        bool SetPaused(bool value);

        /// <summary>Starts the current run again from its starting setup. Only asked of a run that offers it.</summary>
        void Restart();

        /// <summary>
        /// The text of the confirmation for a quit to <paramref name="destination"/>, or
        /// <see cref="QuitPrompt.None"/> for a quit that goes ahead without asking.
        /// </summary>
        QuitPrompt QuitPromptFor(QuitDestination destination);

        /// <summary>
        /// The player has quit to the menu. A run with a way out to show releases itself, starts it and returns how many
        /// seconds it lasts, seen without the pause menu before <see cref="BackToMenu"/>. Any other returns 0 and stays as
        /// it is.
        /// </summary>
        float PlayOut();

        /// <summary>Leaves the run for the menu, paused or not.</summary>
        void BackToMenu();

        /// <summary>Closes the game from the run.</summary>
        void QuitToDesktop();
    }
}
