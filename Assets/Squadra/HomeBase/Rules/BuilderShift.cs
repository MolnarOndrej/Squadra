using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// What one builder drone does, task after task: it fetches a plate, brings it to the next bare point, and welds a few
    /// seams before it goes for another. Once the site has all of its plates, only seams are left. In a crew it leaves what
    /// is too near to another drone for later: while one is at the pile, the others weld on.
    /// </summary>
    public sealed class BuilderShift
    {
        /// <summary>The seams it welds after each plate it has brought.</summary>
        public const int SeamsAfterPlate = 2;

        readonly SiteWork site;
        readonly int home;
        readonly SiteCrew crew;
        readonly int number;
        int seams;

        /// <param name="home">The point it starts at. The drones of a site start well apart, so they don't crowd one wall.</param>
        /// <param name="crew">The crew it belongs to, as its drone <paramref name="number"/>; none for one that works alone.</param>
        public BuilderShift(SiteWork site, int home, SiteCrew crew = null, int number = 0)
        {
            this.site = site ?? throw new ArgumentNullException(nameof(site));
            if (home < 0 || home >= site.Points) throw new ArgumentOutOfRangeException(nameof(home));

            this.home = home;
            this.crew = crew;
            this.number = number;
            Seam = number;
        }

        public BuilderTask Task { get; private set; }

        /// <summary>The point the task is about, also while the plate for it is still being fetched; -1 without one.</summary>
        public int Point { get; private set; } = -1;

        /// <summary>Which edge of the plate it welds, another every time (<see cref="PlateSeam"/>).</summary>
        public int Seam { get; private set; }

        /// <summary>The plate it brought holds by itself: it is on, though the drone still welds at it.</summary>
        public void Fix()
        {
            if (Task == BuilderTask.Place) site.Place(Point);
        }

        /// <summary>Starts it out with a plate in hand, if there is a point for that.</summary>
        public void BeginWithPlate()
        {
            if (site.TryTakeBare(home, out int bare, crew, number)) TakeUp(BuilderTask.Place, bare);
            else Next();
        }

        /// <summary>It can't get to where its task is for now, so it takes another one up instead. What it holds it keeps.</summary>
        public void Another()
        {
            if (Task == BuilderTask.Wait) return;

            int before = Point;
            site.Leave(before);
            if (Task == BuilderTask.Place)
            {
                // The one it was bound for comes last.
                if (site.TryTakeBare((before + 1) % site.Points, out int bare, crew, number)) TakeUp(BuilderTask.Place, bare);
                return;
            }

            if (!Take(BuilderTask.Weld, before)) TakeUp(BuilderTask.Wait, -1);
        }

        /// <summary>The task is done; on with the next.</summary>
        public void Next()
        {
            if (Task == BuilderTask.Fetch)
            {
                TakeUp(BuilderTask.Place, Point);
                return;
            }

            Fix();
            int before = Point;
            if (Point >= 0) site.Leave(Point);

            seams = Task == BuilderTask.Place ? SeamsAfterPlate : Math.Max(seams - 1, 0);
            if (seams > 0 && Take(BuilderTask.Weld, before)) return;
            if ((crew == null || crew.HasRoomAtPile(number)) && site.TryTakeBare(home, out int bare, crew, number))
            {
                TakeUp(BuilderTask.Fetch, bare);
                return;
            }

            if (Take(BuilderTask.Weld, before)) return;

            TakeUp(BuilderTask.Wait, -1);
        }

        bool Take(BuilderTask task, int after)
        {
            // The next edge, or one at which it is out of the others' way.
            for (int edge = 1; edge <= PlateSeam.Edges; edge++)
            {
                if (!site.TryTakePlaced(after, out int point, crew, number, Seam + edge)) continue;

                Seam += edge;
                TakeUp(task, point);
                return true;
            }

            return false;
        }

        void TakeUp(BuilderTask task, int point)
        {
            Task = task;
            Point = point;
            if (task == BuilderTask.Place) Seam = 0;
        }
    }
}
