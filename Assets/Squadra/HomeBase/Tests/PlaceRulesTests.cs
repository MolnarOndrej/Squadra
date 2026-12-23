using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PlaceRulesTests
    {
        [Test]
        public void A_place_with_nothing_to_report_is_open_and_says_nothing()
        {
            PlaceState state = PlaceRules.StateOf(true, default);

            Assert.AreEqual(PlaceState.Open, state);
            Assert.IsTrue(PlaceRules.CanEnter(state));
            Assert.AreEqual(string.Empty, PlaceRules.LineFor(state, default));
        }

        [Test]
        public void A_building_site_cannot_be_entered_and_says_so()
        {
            PlaceState state = PlaceRules.StateOf(false, default);

            Assert.AreEqual(PlaceState.UnderConstruction, state);
            Assert.IsFalse(PlaceRules.CanEnter(state));
            Assert.AreEqual("Under construction", PlaceRules.LineFor(state, default));
        }

        [Test]
        public void A_building_site_shows_neither_a_wait_nor_news()
        {
            var report = new PlaceReport("Level 2", "New mission", 30);

            PlaceState state = PlaceRules.StateOf(false, report);

            Assert.AreEqual(PlaceState.UnderConstruction, state);
            Assert.AreEqual("Under construction", PlaceRules.LineFor(state, report));
        }

        [Test]
        public void A_wait_closes_the_place_and_comes_before_something_new()
        {
            var report = new PlaceReport("Level 2", "New drill", 30);

            PlaceState state = PlaceRules.StateOf(true, report);

            Assert.AreEqual(PlaceState.Closed, state);
            Assert.IsFalse(PlaceRules.CanEnter(state));
            Assert.AreEqual("Next Dart in 0:30", PlaceRules.LineFor(state, report));
        }

        [TestCase(1, "Next Dart in 0:01")]
        [TestCase(59, "Next Dart in 0:59")]
        [TestCase(60, "Next Dart in 1:00")]
        [TestCase(252, "Next Dart in 4:12")]
        [TestCase(3725, "Next Dart in 62:05")]
        public void A_wait_reads_in_minutes_and_seconds(int seconds, string line)
        {
            PlaceReport report = PlaceReport.ForTraining(1, seconds);

            Assert.AreEqual(line, PlaceRules.LineFor(PlaceRules.StateOf(true, report), report));
        }

        [Test]
        public void A_training_opens_again_once_the_wait_is_over_and_shows_the_level()
        {
            PlaceReport report = PlaceReport.ForTraining(6, 0);

            PlaceState state = PlaceRules.StateOf(true, report);

            Assert.AreEqual(PlaceState.Open, state);
            Assert.AreEqual("Level 6", PlaceRules.LineFor(state, report));
        }

        [Test]
        public void An_unlocked_mission_is_new_until_it_has_been_seen()
        {
            PlaceReport unlocked = PlaceReport.ForMissions("Crossfire", true);
            PlaceReport seen = PlaceReport.ForMissions("Crossfire", false);

            Assert.AreEqual(PlaceState.New, PlaceRules.StateOf(true, unlocked));
            Assert.IsTrue(PlaceRules.CanEnter(PlaceState.New));
            Assert.AreEqual("New mission", PlaceRules.LineFor(PlaceState.New, unlocked));
            Assert.AreEqual(PlaceState.Open, PlaceRules.StateOf(true, seen));
            Assert.AreEqual("Next: Crossfire", PlaceRules.LineFor(PlaceState.Open, seen));
        }

        [TestCase(null)]
        [TestCase("")]
        public void With_no_mission_left_nothing_is_said(string next)
        {
            PlaceReport report = PlaceReport.ForMissions(next, false);

            Assert.AreEqual(PlaceState.Open, PlaceRules.StateOf(true, report));
            Assert.AreEqual(string.Empty, PlaceRules.LineFor(PlaceState.Open, report));
        }
    }
}
