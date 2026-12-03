using Squadra.Pause;

namespace Squadra
{
    /// <summary>
    /// What the <see cref="PauseMenu"/> controls: a mission's <see cref="GameController"/> or a
    /// <see cref="SandboxRun"/>. The menu handles navigation and confirmation; the run handles
    /// freezing, restarting and leaving.
    /// </summary>
    public interface IPausableRun
    {
        /// <summary>False once the run is on its way out: there is nothing left to pause.</summary>
        bool CanPause { get; }

        /// <summary>True when the pause scrim takes over from an active results backdrop.</summary>
        bool HasResultsBackdrop { get; }

        /// <summary>
        /// Freezes the run under the pause menu, or releases it. Returns false when nothing changed:
        /// already in that state, or the run is on its way out.
        /// </summary>
        bool SetPaused(bool value);

        /// <summary>Starts the current run again from its starting setup.</summary>
        void Restart();

        /// <summary>The text of the confirmation for a quit to <paramref name="destination"/>.</summary>
        QuitPrompt QuitPromptFor(QuitDestination destination);

        /// <summary>Leaves the run for the menu, paused or not.</summary>
        void BackToMenu();

        /// <summary>Closes the game from the run.</summary>
        void QuitToDesktop();
    }
}
