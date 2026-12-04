using System;

namespace Squadra.Menus
{
    /// <summary>When a held slider direction takes another step, measured in real seconds.</summary>
    public sealed class SliderKeyRepeat
    {
        const double InitialDelay = 0.5;
        const double SlowInterval = 0.1;
        const double FastInterval = 0.025;
        const double AccelerationSeconds = 1.5;

        double firstRepeat;
        double nextStep;

        public int Direction { get; private set; }

        public bool Begin(int direction, double now)
        {
            if (direction == 0 || direction == Direction) return false;
            Direction = direction;
            firstRepeat = now + InitialDelay;
            nextStep = firstRepeat;
            return true;
        }

        public bool ShouldRepeat(int heldDirection, double now)
        {
            if (heldDirection != Direction) Stop();
            if (Direction == 0 || now < nextStep) return false;
            double progress = Math.Clamp((now - firstRepeat) / AccelerationSeconds, 0d, 1d);
            nextStep = now + SlowInterval + (FastInterval - SlowInterval) * progress;
            return true;
        }

        public void Stop() => Direction = 0;
    }
}
