using System;

namespace Squadra.Audio
{
    /// <summary>A shuffled cycle through a pool of tracks.</summary>
    public sealed class MusicPlaylist<T>
    {
        readonly T[] tracks;
        readonly int[] order;
        readonly Random random;
        int next;

        public MusicPlaylist(T[] tracks, Random random)
        {
            this.tracks = tracks;
            this.random = random;
            order = new int[tracks.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Reset();
        }

        public void Reset()
        {
            for (int i = order.Length - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (order[i], order[other]) = (order[other], order[i]);
            }

            next = 0;
        }

        public bool TryTakeNext(out T track)
        {
            track = default;
            if (order.Length == 0) return false;

            if (next == order.Length)
            {
                int last = order[next - 1];
                Reset();
                if (order.Length > 1 && order[0] == last)
                {
                    int other = random.Next(1, order.Length);
                    (order[0], order[other]) = (order[other], order[0]);
                }
            }

            track = tracks[order[next++]];
            return true;
        }
    }
}
