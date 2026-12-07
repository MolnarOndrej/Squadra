namespace Squadra.DodgePractice
{
    /// <summary>Draws what each launch sends. The drill draws at random; tests script the launches.</summary>
    public interface IDodgeLaunches
    {
        /// <summary>The next launch: its lane, its kind and, for a salvo, its gap.</summary>
        DodgeLaunch Next(DodgeTuning tuning);
    }
}
