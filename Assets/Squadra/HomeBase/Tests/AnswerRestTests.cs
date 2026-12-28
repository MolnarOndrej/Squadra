using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class AnswerRestTests
    {
        [Test]
        public void Many_quick_clicks_are_answered_once()
        {
            var place = new AnswerRest(2.0);
            int answers = 0;
            for (int click = 0; click < 40; click++)
                if (place.TryAnswer(100.0 + click * 0.1, 3.0)) answers++;

            Assert.AreEqual(1, answers);
        }

        [Test]
        public void It_answers_again_once_the_answer_is_over_and_it_has_rested()
        {
            var place = new AnswerRest(2.0);

            Assert.IsTrue(place.TryAnswer(0.0, 3.0));
            Assert.IsFalse(place.TryAnswer(2.9, 3.0), "during the answer");
            Assert.IsFalse(place.TryAnswer(4.9, 3.0), "while it rests");
            Assert.IsTrue(place.TryAnswer(5.0, 3.0));
            Assert.IsFalse(place.TryAnswer(9.9, 3.0), "the second answer is played to its end too");
        }

        [Test]
        public void A_click_that_is_not_answered_does_not_make_the_rest_longer()
        {
            var place = new AnswerRest(2.0);
            place.TryAnswer(0.0, 1.0);
            place.TryAnswer(2.9, 1.0);

            Assert.IsTrue(place.TryAnswer(3.0, 1.0));
        }

        [Test]
        public void A_rest_must_make_sense()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AnswerRest(-1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AnswerRest(double.NaN));
        }
    }
}
