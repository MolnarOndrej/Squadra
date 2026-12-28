using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class CommanderGreetingTests
    {
        [Test]
        public void A_new_commander_is_welcomed_and_sent_to_the_first_mission()
        {
            Assert.AreEqual("Welcome, Commander. Your first mission is ready.",
                CommanderGreeting.For(new CampaignStanding(0, 5, "First Contact", moreToCome: true)));
        }

        [Test]
        public void An_unlocked_mission_comes_before_the_progress()
        {
            Assert.AreEqual("Commander, a new mission is ready.",
                CommanderGreeting.For(new CampaignStanding(1, 5, "Crossfire", unlocked: true)));
        }

        [TestCase(1, 5, "Commander, 1 of 5 missions completed.")]
        [TestCase(5, 5, "Commander, 5 of 5 missions completed.")]
        [TestCase(1, 1, "Commander, 1 of 1 mission completed.")]
        public void After_a_win_the_line_tells_the_progress_as_the_mission_map_does(int won, int total, string line)
        {
            Assert.AreEqual(line, CommanderGreeting.For(new CampaignStanding(won, total, null)));
        }

        [TestCase("Crossfire", true)]
        [TestCase("Crossfire", false)]
        [TestCase(null, true)]
        public void A_saluted_commander_is_told_why_and_that_the_next_mission_is_ready(string next, bool unlocked)
        {
            Assert.AreEqual("Mission won, Commander. The next one is ready.",
                CommanderGreeting.For(new CampaignStanding(1, 5, next, unlocked, moreToCome: true), saluted: true));
        }

        [TestCase(2, true)]
        [TestCase(5, false)]
        public void A_saluted_commander_with_no_mission_left_is_promised_none(int won, bool moreToCome)
        {
            Assert.AreEqual("Mission won, Commander.",
                CommanderGreeting.For(new CampaignStanding(won, 5, null, moreToCome: moreToCome), saluted: true));
        }

        [Test]
        public void Without_a_mission_to_play_nothing_is_promised()
        {
            Assert.AreEqual("Welcome, Commander.", CommanderGreeting.For(new CampaignStanding(0, 5, null, moreToCome: true)));
            Assert.AreEqual("Welcome, Commander.", CommanderGreeting.For(default));
        }
    }
}
