using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// Tells whether a place answers a click. An answer is played to its end, however often the player clicks meanwhile, and
    /// the place rests after it, so that quick clicks neither cut it short nor set it off again and again.
    /// </summary>
    public sealed class AnswerRest
    {
        readonly double rest;
        double answersFrom = double.NegativeInfinity;

        /// <param name="restSeconds">From the end of an answer until a click counts again.</param>
        public AnswerRest(double restSeconds)
        {
            if (!(restSeconds >= 0.0)) throw new ArgumentOutOfRangeException(nameof(restSeconds));

            rest = restSeconds;
        }

        /// <summary>Call on a click: true when the place answers it. A click that isn't answered changes nothing.</summary>
        /// <param name="seconds">The time, on any clock that only runs forward.</param>
        /// <param name="answerSeconds">How long the answer takes.</param>
        public bool TryAnswer(double seconds, double answerSeconds)
        {
            if (seconds < answersFrom) return false;

            answersFrom = seconds + answerSeconds + rest;
            return true;
        }
    }
}
