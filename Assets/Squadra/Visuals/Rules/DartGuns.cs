using System;

namespace Squadra.Visuals
{
    /// <summary>One Dart's gun selection. Only a discharge advances to the other barrel.</summary>
    public struct DartGuns
    {
        public int Barrel { get; private set; }
        public float Charge { get; private set; }

        public void Prepare(float secondsLeft)
        {
            Charge = Math.Clamp(1f - secondsLeft / 0.12f, 0f, 1f);
        }

        public void Cancel() => Charge = 0f;

        public void Fire()
        {
            Cancel();
            Barrel = 1 - Barrel;
        }
    }
}
