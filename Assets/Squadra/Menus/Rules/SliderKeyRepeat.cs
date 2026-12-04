namespace Squadra.Menus
{
    /// <summary>When a held slider direction takes another step, measured in real seconds.</summary>
    public sealed class SliderKeyRepeat
    {
        const double InitialDelay = 0.5;
        const double RepeatInterval = 0.1;

        double nextStep;

        public int Direction { get; private set; }

        public bool Begin(int direction, double now)
        {
            if (direction == 0 || direction == Direction) return false;
            Direction = direction;
            nextStep = now + InitialDelay;
            return true;
        }

        public bool ShouldRepeat(int heldDirection, double now)
        {
            if (heldDirection != Direction) Stop();
            if (Direction == 0 || now < nextStep) return false;
            nextStep = now + RepeatInterval;
            return true;
        }

        public void Stop() => Direction = 0;
    }
}
