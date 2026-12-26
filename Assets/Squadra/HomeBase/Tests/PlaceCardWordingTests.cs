using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PlaceCardWordingTests
    {
        [Test]
        public void A_building_site_says_what_it_will_be_for_and_that_it_is_coming()
        {
            const PlaceState site = PlaceState.UnderConstruction;

            Assert.AreEqual("Speed training · under construction", PlaceCardWording.Purpose("Speed training", site));
            Assert.AreEqual("Coming soon", PlaceCardWording.Button(site));
            Assert.AreEqual(string.Empty, PlaceCardWording.Line(site, default));
        }

        [TestCase(PlaceState.Open)]
        [TestCase(PlaceState.New)]
        [TestCase(PlaceState.Closed)]
        [TestCase(PlaceState.Unavailable)]
        public void A_built_place_says_only_what_it_is_for_and_keeps_its_way_in(PlaceState state)
        {
            Assert.AreEqual("Missions", PlaceCardWording.Purpose("Missions", state));
            Assert.AreEqual("Enter", PlaceCardWording.Button(state));
        }

        [Test]
        public void The_line_beside_the_button_is_the_titles()
        {
            Assert.AreEqual("Next Dart in 4:12", PlaceCardWording.Line(PlaceState.Closed, PlaceReport.ForTraining(2, 252)));
            Assert.AreEqual("Out of service", PlaceCardWording.Line(PlaceState.Unavailable, default));
            Assert.AreEqual("Level 2", PlaceCardWording.Line(PlaceState.Open, PlaceReport.ForTraining(2, 0)));
        }
    }
}
