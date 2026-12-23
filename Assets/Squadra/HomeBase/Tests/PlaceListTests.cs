using System.Collections.Generic;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PlaceListTests
    {
        [Test]
        public void Places_with_ids_of_their_own_are_fine_however_many_there_are([Values(1, 8, 9, 12)] int count)
        {
            var places = new List<PlaceListing>();
            for (int i = 0; i < count; i++) places.Add(new PlaceListing("place-" + i, i % 2 == 0, i % 2 == 0));

            Assert.IsEmpty(PlaceList.ProblemsOf(places));
        }

        [Test]
        public void An_id_used_twice_is_reported_by_name()
        {
            var places = new[] { Site("hangar"), Site("command"), Site("hangar") };

            IReadOnlyList<string> problems = PlaceList.ProblemsOf(places);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("hangar", problems[0]);
        }

        [Test]
        public void Ids_that_differ_only_in_case_are_two_ids()
        {
            Assert.IsEmpty(PlaceList.ProblemsOf(new[] { Site("hangar"), Site("Hangar") }));
        }

        [Test]
        public void An_open_place_that_leads_nowhere_is_reported_by_name()
        {
            var places = new[] { new PlaceListing("command", true, true), new PlaceListing("hangar", true, false) };

            IReadOnlyList<string> problems = PlaceList.ProblemsOf(places);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("hangar", problems[0]);
        }

        [Test]
        public void A_building_site_may_lead_nowhere_yet()
        {
            Assert.IsEmpty(PlaceList.ProblemsOf(new[] { Site("hangar") }));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void A_place_without_an_id_is_reported_by_its_number(string id)
        {
            IReadOnlyList<string> problems = PlaceList.ProblemsOf(new[] { Site("command"), Site(id) });

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("2", problems[0]);
        }

        static PlaceListing Site(string id) => new PlaceListing(id, false, false);
    }
}
