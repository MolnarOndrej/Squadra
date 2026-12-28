namespace Squadra.Pause
{
    /// <summary>
    /// The text of a quit confirmation: where the player is going and what leaving costs. Only an
    /// unfinished mission warns about lost mission progress; a result that is already on screen is
    /// never described as being thrown away. Leaving a sandbox run always throws the run away, and its
    /// way out leads to the main menu rather than the base. Leaving Dodge Practice for the base asks
    /// nothing (<see cref="None"/>): leaving whenever they like is what a player practising wants, and the
    /// experience and challenge progress the run earned stay for the rest of the session anyway. Its Quit to
    /// Desktop only says the game will close: practice progress is meant to be saved before the game closes, so
    /// the prompt never warns about losing it.
    /// </summary>
    public readonly struct QuitPrompt
    {
        /// <summary>The way out of a mission or a training, as every control that offers it says it.</summary>
        public const string BackToBase = "Back to Base";

        public const string BaseTitle = BackToBase + "?";
        public const string MenuTitle = "Quit to Menu?";
        public const string DesktopTitle = "Quit to Desktop?";
        public const string BaseDestination = "You will return to the base.";
        public const string DesktopDestination = "The game will close.";
        public const string ProgressLost = "Current mission progress will be lost.";
        public const string VictoryKept = "Your victory is already recorded.";
        public const string SandboxMenuDestination = "You will return to the main menu.";
        public const string SandboxDiscarded = "This sandbox run will be discarded.";

        /// <summary>Campaign progress is never saved, so closing the game always ends the campaign.</summary>
        public const string SessionOnly = "Campaign progress is kept only while the game is running.";

        /// <summary>No confirmation: the quit goes ahead at once.</summary>
        public static readonly QuitPrompt None = default;

        public readonly string Title;
        public readonly string Message;

        /// <summary>True when the quit is confirmed first; false for <see cref="None"/>.</summary>
        public bool Asks => Title != null;

        QuitPrompt(string title, string message)
        {
            Title = title;
            Message = message;
        }

        public static QuitPrompt For(QuitDestination destination, MissionStanding standing)
        {
            bool unfinished = standing == MissionStanding.Unfinished;
            if (destination == QuitDestination.Desktop)
            {
                string closing = unfinished ? DesktopDestination + " " + ProgressLost : DesktopDestination;
                return new QuitPrompt(DesktopTitle, closing + " " + SessionOnly);
            }

            string message = BaseDestination;
            if (unfinished) message += " " + ProgressLost;
            else if (standing == MissionStanding.Won) message += " " + VictoryKept;
            return new QuitPrompt(BaseTitle, message);
        }

        /// <summary>The confirmation for leaving a sandbox run, which is never kept.</summary>
        public static QuitPrompt ForSandbox(QuitDestination destination)
        {
            if (destination == QuitDestination.Desktop)
                return new QuitPrompt(DesktopTitle, DesktopDestination + " " + SandboxDiscarded + " " + SessionOnly);

            return new QuitPrompt(MenuTitle, SandboxMenuDestination + " " + SandboxDiscarded);
        }

        /// <summary>
        /// The confirmation for leaving Dodge Practice: none for the base, and for the desktop only that the game
        /// will close.
        /// </summary>
        public static QuitPrompt ForPractice(QuitDestination destination)
        {
            if (destination == QuitDestination.Menu) return None;

            return new QuitPrompt(DesktopTitle, DesktopDestination);
        }
    }
}
