using NUnit.Framework;
using Squadra.Campaign;

namespace Squadra.Tests
{
    public class HomecomingTests
    {
        const string Mission = "mission-1";
        const string Next = "mission-2";

        CampaignProgress progress;
        Homecoming homecoming;

        [SetUp]
        public void SetUp()
        {
            progress = new CampaignProgress();
            homecoming = new Homecoming();
        }

        // As the session does it: the salute is decided before the progress learns of the victory.
        void Play(string mission, bool victory)
        {
            homecoming.Conclude(progress, mission, victory);
            if (victory) progress.Complete(mission);
        }

        [Test]
        public void The_first_win_of_a_mission_is_saluted_once()
        {
            homecoming.SetOff();
            Play(Mission, true);

            Assert.IsTrue(homecoming.Arrive());
            Assert.IsFalse(homecoming.Arrive(), "The way into a training and back is no homecoming.");
        }

        [Test]
        public void A_mission_won_before_is_not_saluted_again()
        {
            homecoming.SetOff();
            Play(Mission, true);
            homecoming.Arrive();

            homecoming.SetOff();
            Play(Mission, true);

            Assert.IsFalse(homecoming.Arrive());
        }

        [Test]
        public void A_defeat_is_not_saluted()
        {
            homecoming.SetOff();
            Play(Mission, false);

            Assert.IsFalse(homecoming.Arrive());
        }

        [Test]
        public void A_win_after_defeats_is_the_first_one()
        {
            homecoming.SetOff();
            Play(Mission, false);
            Play(Mission, true);

            Assert.IsTrue(homecoming.Arrive());
        }

        [Test]
        public void A_restart_that_ends_in_defeat_takes_the_salute_away()
        {
            homecoming.SetOff();
            Play(Mission, true);
            Play(Mission, false);

            Assert.IsFalse(homecoming.Arrive());
        }

        [Test]
        public void Going_on_to_the_next_mission_and_leaving_it_early_is_not_saluted()
        {
            homecoming.SetOff();
            Play(Mission, true);
            homecoming.SetOff();

            Assert.IsFalse(homecoming.Arrive());
        }

        [Test]
        public void A_mission_won_started_over_and_left_early_is_not_saluted()
        {
            homecoming.SetOff();
            Play(Mission, true);
            homecoming.SetOff();

            Assert.IsFalse(homecoming.Arrive(), "They come home from the attempt they gave up.");
        }

        [Test]
        public void Two_missions_won_in_a_row_bring_one_salute()
        {
            homecoming.SetOff();
            Play(Mission, true);
            homecoming.SetOff();
            Play(Next, true);

            Assert.IsTrue(homecoming.Arrive());
            Assert.IsFalse(homecoming.Arrive());
        }

        [Test]
        public void A_match_of_no_mission_and_a_fresh_start_are_not_saluted([Values(null, "")] string none)
        {
            Assert.IsFalse(homecoming.Arrive());

            Play(none, true);

            Assert.IsFalse(homecoming.Arrive());
        }
    }
}
