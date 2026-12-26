using System;
using System.Collections.Generic;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class TitleSpreadTests
    {
        const float Gap = 6f;
        static readonly TitleBox Card = new TitleBox(60f, 780f, 516f, 1032f);

        [Test]
        public void Titles_clear_of_one_another_stay_where_they_are()
        {
            CollectionAssert.AreEqual(new[] { 0f, 0f, 0f }, Spread(At(300f, 300f), At(700f, 300f), At(300f, 500f)));
        }

        [Test]
        public void The_eight_places_of_the_first_version_keep_their_titles_where_they_were_put()
        {
            // As they lie on the panel, the nearest first. The Hangar's and the Fuel Depot's meet edge to edge.
            float[] lifts = Spread(new TitleBox(640f, 592f, 883f, 662f), new TitleBox(1062f, 428f, 1305f, 498f),
                new TitleBox(432f, 399f, 675f, 469f), new TitleBox(1305f, 377f, 1548f, 447f), new TitleBox(780f, 41f, 999f, 116f),
                new TitleBox(1556f, 369f, 1827f, 439f), new TitleBox(137f, 295f, 380f, 365f), new TitleBox(1112f, 223f, 1355f, 293f));

            CollectionAssert.AreEqual(new float[8], lifts);
        }

        [Test]
        public void A_title_in_the_way_of_an_earlier_one_stands_just_over_it()
        {
            float[] lifts = Spread(At(700f, 300f), At(760f, 310f));

            Assert.AreEqual(0f, lifts[0]);
            Assert.AreEqual(10f + 60f + Gap, lifts[1], 0.01f);
        }

        [Test]
        public void One_that_comes_to_lie_on_another_goes_over_that_too()
        {
            TitleBox[] titles = { At(700f, 400f), At(700f, 330f), At(700f, 395f) };

            float[] lifts = Spread(titles);

            Assert.AreEqual(0f, lifts[1]);
            Assert.AreEqual(330f - 60f - Gap, titles[2].Bottom - lifts[2], 0.01f);
        }

        [Test]
        public void No_title_covers_the_card()
        {
            float[] lifts = Spread(At(480f, 820f));

            Assert.AreEqual(780f - Gap, 820f - lifts[0], 0.01f);
        }

        [Test]
        public void A_title_beside_or_under_the_card_is_not_in_its_way()
        {
            CollectionAssert.AreEqual(new[] { 0f, 0f }, Spread(At(640f, 900f), At(700f, 1060f)));
        }

        [Test]
        public void However_twelve_places_stand_no_two_titles_cover_each_other_and_none_the_card()
        {
            var random = new Random(12);
            for (int run = 0; run < 2000; run++)
            {
                var titles = new TitleBox[12];
                for (int i = 0; i < titles.Length; i++)
                {
                    float half = 80f + 60f * (float)random.NextDouble();
                    float x = 200f + 1500f * (float)random.NextDouble();
                    float y = 300f + 600f * (float)random.NextDouble();
                    titles[i] = new TitleBox(x - half, y - 66f, x + half, y);
                }

                float[] lifts = Spread(titles);

                for (int i = 0; i < titles.Length; i++)
                {
                    Assert.GreaterOrEqual(lifts[i], 0f);
                    Assert.IsFalse(Cover(Lifted(titles[i], lifts[i]), Card), "run " + run + ": " + i + " covers the card");
                    for (int j = 0; j < i; j++)
                        Assert.IsFalse(Cover(Lifted(titles[i], lifts[i]), Lifted(titles[j], lifts[j])), "run " + run + ": " + i + " and " + j);
                }
            }
        }

        // 200 wide and 60 tall, its foot in the middle of its lower edge.
        static TitleBox At(float x, float bottom) => new TitleBox(x - 100f, bottom - 60f, x + 100f, bottom);

        static TitleBox Lifted(TitleBox box, float lift) => new TitleBox(box.Left, box.Top - lift, box.Right, box.Bottom - lift);

        static bool Cover(TitleBox a, TitleBox b)
        {
            const float touch = 0.01f;
            return a.Left < b.Right - touch && b.Left < a.Right - touch && a.Top < b.Bottom - touch && b.Top < a.Bottom - touch;
        }

        static float[] Spread(params TitleBox[] titles)
        {
            var lifts = new float[titles.Length];
            TitleSpread.Lift(titles, Card, Gap, lifts);
            return lifts;
        }
    }
}
