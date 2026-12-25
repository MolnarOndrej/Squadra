using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// What one builder drone does, task after task: it fetches a plate, brings it to the next bare point, and welds a few
    /// seams before it goes for another. Once the site has all of its plates, only seams are left.
    /// </summary>
    public sealed class BuilderShift
    {
        /// <summary>The seams it welds after each plate it has brought.</summary>
        public const int SeamsAfterPlate = 2;

        readonly SiteWork site;
        readonly int home;
        int seams;

        /// <param name="home">The point it starts at. The drones of a site start well apart, so they don't crowd one wall.</param>
        public BuilderShift(SiteWork site, int home)
        {
            this.site = site ?? throw new ArgumentNullException(nameof(site));
            if (home < 0 || home >= site.Points) throw new ArgumentOutOfRangeException(nameof(home));

            this.home = home;
        }

        public BuilderTask Task { get; private set; }

        /// <summary>The point the task is about, also while the plate for it is still being fetched; -1 without one.</summary>
        public int Point { get; private set; } = -1;

        /// <summary>The plate it brought holds by itself: it is on, though the drone still welds at it.</summary>
        public void Fix()
        {
            if (Task == BuilderTask.Place) site.Place(Point);
        }

        /// <summary>The task is done; on with the next.</summary>
        public void Next()
        {
            if (Task == BuilderTask.Fetch)
            {
                Task = BuilderTask.Place;
                return;
            }

            Fix();
            int before = Point;
            if (Point >= 0) site.Leave(Point);

            seams = Task == BuilderTask.Place ? SeamsAfterPlate : Math.Max(seams - 1, 0);
            if (seams > 0 && Take(BuilderTask.Weld, before)) return;
            if (site.TryTakeBare(home, out int bare))
            {
                Task = BuilderTask.Fetch;
                Point = bare;
                return;
            }

            if (Take(BuilderTask.Weld, before)) return;

            Task = BuilderTask.Wait;
            Point = -1;
        }

        bool Take(BuilderTask task, int after)
        {
            if (!site.TryTakePlaced(after, out int point)) return false;

            Task = task;
            Point = point;
            return true;
        }
    }
}
