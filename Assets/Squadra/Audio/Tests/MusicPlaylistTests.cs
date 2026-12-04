using System;
using System.Collections.Generic;
using NUnit.Framework;
using Squadra.Audio;

namespace Squadra.Tests
{
    public class MusicPlaylistTests
    {
        static readonly string[] Tracks = { "A", "B", "C", "D" };

        [Test]
        public void Every_track_plays_once_in_each_cycle()
        {
            var playlist = new MusicPlaylist<string>(Tracks, new Random(4));
            string last = null;
            for (int cycle = 0; cycle < 5; cycle++)
            {
                var played = new List<string>();
                for (int i = 0; i < Tracks.Length; i++)
                {
                    Assert.IsTrue(playlist.TryTakeNext(out string track));
                    Assert.AreNotEqual(last, track);
                    played.Add(track);
                    last = track;
                }

                CollectionAssert.AreEquivalent(Tracks, played);
            }
        }

        [Test]
        public void A_reset_starts_a_full_cycle_even_after_an_interrupted_track()
        {
            var playlist = new MusicPlaylist<string>(Tracks, new Random(8));
            Assert.IsTrue(playlist.TryTakeNext(out _));
            playlist.Reset();

            var played = new List<string>();
            for (int i = 0; i < Tracks.Length; i++)
            {
                Assert.IsTrue(playlist.TryTakeNext(out string track));
                played.Add(track);
            }

            CollectionAssert.AreEquivalent(Tracks, played);
        }

        [Test]
        public void An_empty_pool_stays_silent_and_a_single_track_can_repeat()
        {
            var empty = new MusicPlaylist<string>(Array.Empty<string>(), new Random(0));
            Assert.IsFalse(empty.TryTakeNext(out string none));
            Assert.IsNull(none);

            var single = new MusicPlaylist<string>(new[] { "Theme" }, new Random(0));
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(single.TryTakeNext(out string track));
                Assert.AreEqual("Theme", track);
            }
        }
    }
}
