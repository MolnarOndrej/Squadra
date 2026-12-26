using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class CardAimTests
    {
        const double Frame = 1.0 / 60.0;

        // The panel's own: the card at the lower left, Command's title at the top, the Repair Dock between them.
        static readonly TitleBox Card = new TitleBox(60f, 780f, 516f, 1032f);
        static readonly Vector2 Command = new Vector2(894f, 80f);
        static readonly Vector2 Enter = new Vector2(142f, 982f);
        static readonly Vector2 Hangar = new Vector2(1190f, 700f);

        CardAim aim;
        double now;

        [SetUp]
        public void SetUp()
        {
            aim = new CardAim();
            now = 100.0;
        }

        [Test]
        public void A_pointer_going_to_the_card_heads_for_it([Values(0.25f, 0.5f, 1.2f)] float seconds)
        {
            Go(Command, Vector2.Lerp(Command, Enter, 0.6f), seconds * 0.6f);

            Assert.IsTrue(aim.HeadsFor(Card, now));
        }

        [Test]
        public void A_pointer_going_elsewhere_does_not()
        {
            Go(Command, Hangar, 0.4f);
            Assert.IsFalse(aim.HeadsFor(Card, now));

            Go(Hangar, Command, 0.4f);
            Assert.IsFalse(aim.HeadsFor(Card, now));
        }

        [Test]
        public void Once_on_the_card_it_has_arrived()
        {
            Go(Command, Enter, 0.4f);

            Assert.IsFalse(aim.HeadsFor(Card, now));
        }

        [Test]
        public void One_that_stops_on_the_way_means_what_it_is_on()
        {
            Go(Command, Vector2.Lerp(Command, Enter, 0.4f), 0.3f);
            Assert.IsTrue(aim.HeadsFor(Card, now));

            Assert.IsFalse(aim.HeadsFor(Card, now + 0.15));
        }

        [Test]
        public void One_that_creeps_toward_the_card_is_looking_round()
        {
            Go(Command, Vector2.Lerp(Command, Enter, 0.1f), 1f);

            Assert.IsFalse(aim.HeadsFor(Card, now));
        }

        [Test]
        public void One_that_turns_aside_no_longer_heads_for_the_card()
        {
            Vector2 half = Vector2.Lerp(Command, Enter, 0.4f);
            Go(Command, half, 0.3f);
            Go(half, half + new Vector2(300f, -20f), 0.2f);

            Assert.IsFalse(aim.HeadsFor(Card, now));
        }

        [Test]
        public void A_way_straight_down_or_across_counts_as_any_other()
        {
            Go(new Vector2(300f, 200f), new Vector2(300f, 600f), 0.4f);
            Assert.IsTrue(aim.HeadsFor(Card, now));

            Go(new Vector2(1500f, 900f), new Vector2(900f, 900f), 0.4f);
            Assert.IsTrue(aim.HeadsFor(Card, now));

            Go(new Vector2(900f, 200f), new Vector2(900f, 600f), 0.4f);
            Assert.IsFalse(aim.HeadsFor(Card, now));
        }

        [Test]
        public void Before_the_first_move_and_right_after_a_rest_it_heads_nowhere()
        {
            Assert.IsFalse(aim.HeadsFor(Card, now));

            aim.Moved(Command, now);
            Assert.IsFalse(aim.HeadsFor(Card, now));
        }

        // Several moves can arrive in one frame, at one time.
        void Go(Vector2 from, Vector2 to, float seconds)
        {
            double start = now;
            while (now - start < seconds)
            {
                now += Frame;
                float t = System.MathF.Min((float)((now - start) / seconds), 1f);
                aim.Moved(Vector2.Lerp(from, to, System.MathF.Max(0f, t - 0.005f)), now);
                aim.Moved(Vector2.Lerp(from, to, t), now);
            }
        }
    }
}
