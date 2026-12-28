using System;
using System.Collections.Generic;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// The view the camera shows of the battlefield, and how the player zooms and moves it. A scene hands
    /// it the worlds' area, the edges its UI covers and the window's shape; the view works out the rest.
    ///
    /// Zoom is the height of the map shown, in map units, so every map is shown at the same scale. It goes
    /// no closer than the closest height and no further out than the whole-map view: every world with what
    /// is drawn around it, clear of the covered edges, and never less than the starting area. The wheel
    /// zooms toward the cursor, keeping the point under it where it is; the keys zoom toward the centre of
    /// the screen. Zoom eases to its target; a new step while easing continues from where the view is. The
    /// keys and the screen edges move the view at a speed that looks the same at every zoom, easing in and
    /// stopping at once; a drag keeps the grabbed point under the cursor. Nothing ever takes the view past
    /// the <see cref="ViewBorder"/>. The player's sensitivities scale how far a zoom step goes and how fast the
    /// keys and edges move the view, never a drag or the eases. Everything runs on the real seconds handed to
    /// <see cref="Advance"/>, and one large step gives the same view as many small ones.
    ///
    /// Held (under the pause menu), it takes no input: movement stops and a zoom under way settles. Locked (when a
    /// mission ends), it eases to the whole map and takes no input any more.
    /// </summary>
    public sealed class CameraView
    {
        // Steps closer than this are rounding, not a difference in what the player sees.
        const double Precision = 1e-9;

        readonly CameraTuning tuning;

        MapArea worlds;
        CoveredEdges covered = CoveredEdges.None;
        double aspect = 16.0 / 9.0;
        MapPoint wholeMapCenter;
        double wholeMapHeight = 1;

        // The ease from one view to another. With no ease under way, "from" is the same as "to".
        MapPoint fromCenter, toCenter;
        double fromHeight = 1, toHeight = 1;
        double easeElapsed, easeSeconds;

        bool framed; // shows the whole map, whatever the window's shape, and nothing steers it
        MapPoint steering; // the direction asked for, in screen terms
        MapPoint velocity; // in screen heights per second
        bool dragging;
        MapPoint grabbed;

        // A zoom toward a point on the screen keeps this point of the map under it all the way.
        bool anchored;
        MapPoint anchorMap, anchorScreen;

        MapArea shown;

        public CameraView(CameraTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>The view shown now, over the whole screen.</summary>
        public MapArea Shown => shown;

        /// <summary>The view of the whole map, in the window's current shape.</summary>
        public MapArea WholeMap => MapArea.Around(wholeMapCenter, wholeMapHeight * aspect, wholeMapHeight);

        /// <summary>The height of the map shown at the closest zoom the camera allows on this map.</summary>
        public double ClosestHeight => Math.Min(tuning.ClosestHeight, wholeMapHeight);

        /// <summary>The height the view is zooming to, or shows when no zoom is under way.</summary>
        public double TargetHeight => toHeight;

        /// <summary>True while the scene keeps input away from the camera, such as under the pause menu.</summary>
        public bool Held { get; private set; }

        /// <summary>True once the mission has ended: the view goes to the whole map and stays there.</summary>
        public bool Locked { get; private set; }

        /// <summary>The player's factor on how fast the keys and the screen edges move the view; 1 is as tuned.</summary>
        public double MoveSensitivity { get; set; } = CameraPreferences.StandardSensitivity;

        /// <summary>
        /// The player's factor on how far a zoom step goes; 1 is as tuned. It scales the steps, so at 0.5 two
        /// steps zoom as far as one does at 1.
        /// </summary>
        public double ZoomSensitivity { get; set; } = CameraPreferences.StandardSensitivity;

        double MoveSpeed => tuning.MoveSpeed * MoveSensitivity;

        // ------------------------------------------------------------------ what to show

        /// <summary>
        /// Shows the whole map, now and in whatever shape the window takes: the view of a scene without
        /// controls.
        /// </summary>
        public void Frame(MapArea worldsArea, CoveredEdges coveredEdges, double windowAspect)
        {
            Restart(worldsArea, coveredEdges, windowAspect);
            framed = true;
            Place(wholeMapCenter, wholeMapHeight);
        }

        /// <summary>
        /// Opens on the starting area fitted to the window, centred on the starting world: of
        /// <paramref name="startingWorlds"/>, the one furthest from the centre of the whole map, the first
        /// on a tie. With none, it opens on the whole map's centre; when centring on the world would pass
        /// the border, the view stops at the border. It opens on the whole-map view instead when that view
        /// is no larger than the starting area, or when some world would be out of the starting view but the
        /// worlds, leaving out the covered edges, are larger than the starting area by no more than the
        /// whole-map opening limit.
        /// </summary>
        public void Open(MapArea worldsArea, CoveredEdges coveredEdges, double windowAspect,
            IReadOnlyList<MapPoint> startingWorlds)
        {
            Restart(worldsArea, coveredEdges, windowAspect);
            double height = StartingHeight();
            if (OpensOnWholeMap(height))
            {
                Place(wholeMapCenter, wholeMapHeight);
                return;
            }

            int start = StartingWorld(startingWorlds, wholeMapCenter);
            Place(Clamp(start >= 0 ? startingWorlds[start] : wholeMapCenter, height), height);
        }

        bool OpensOnWholeMap(double startingHeight)
        {
            if (startingHeight >= wholeMapHeight - Precision) return true;

            // Worlds that all fit clear of the UI at the starting scale are shown there, larger than the
            // whole-map view would show them; the view holds them in place.
            if (ViewFit.Fit(worlds, covered, aspect, 0, 0).Height <= startingHeight + Precision) return false;

            // Measured on the worlds alone: the room the HUD or the Sandbox panel takes is not the map's size.
            double worldsHeight = ViewFit.Fit(worlds, CoveredEdges.None, aspect, tuning.StartingWidth, tuning.StartingHeight).Height;
            return startingHeight * Math.Max(1, tuning.WholeMapOpeningLimit) >= worldsHeight - Precision;
        }

        /// <summary>
        /// The index of the world a view opens on: the one furthest from <paramref name="center"/>, the
        /// first on a tie. -1 when there is none.
        /// </summary>
        public static int StartingWorld(IReadOnlyList<MapPoint> worlds, MapPoint center)
        {
            int best = -1;
            double bestDistance = -1;
            for (int i = 0; i < worlds.Count; i++)
            {
                MapPoint offset = worlds[i] - center;
                double distance = offset.X * offset.X + offset.Y * offset.Y;
                if (distance > bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>
        /// Follows a change in the window's shape. The zoom stays as it is, unless the whole map now needs
        /// less; the view moves back inside the border if it must. A framed view stays the whole map.
        /// </summary>
        public void SetAspect(double windowAspect)
        {
            if (Math.Abs(windowAspect - aspect) < Precision) return;

            aspect = windowAspect;
            anchored = false; // the anchor was for the old shape; the ease carries on in a straight line
            Layout();
            if (framed)
            {
                Place(wholeMapCenter, wholeMapHeight);
                return;
            }

            if (Locked)
            {
                toCenter = wholeMapCenter;
                toHeight = wholeMapHeight;
            }

            fromHeight = ClampHeight(fromHeight);
            toHeight = ClampHeight(toHeight);
            fromCenter = Clamp(fromCenter, fromHeight);
            toCenter = Clamp(toCenter, toHeight);
            Settle();
        }

        // ------------------------------------------------------------------ input

        /// <summary>Keeps input away from the camera, or gives it back. Held, a drag ends and movement stops.</summary>
        public void SetHeld(bool held)
        {
            Held = held;
            if (held) dragging = false;
        }

        /// <summary>Eases to the whole map and takes no more input: the mission has ended.</summary>
        public void Lock()
        {
            if (Locked) return;

            Locked = true;
            dragging = false;
            velocity = default;
            EaseTo(wholeMapCenter, wholeMapHeight, tuning.WholeMapEaseSeconds);
        }

        /// <summary>
        /// Zooms by <paramref name="steps"/> zoom steps toward the centre of the screen: in for a positive
        /// number, out for a negative one. A wheel's scroll can be a fraction of a step.
        /// </summary>
        public void Zoom(double steps)
        {
            if (!TakesInput || steps == 0) return;

            EaseTo(toCenter, ZoomedHeight(steps), tuning.ZoomEaseSeconds);
        }

        /// <summary>
        /// Zooms by <paramref name="steps"/> zoom steps toward <paramref name="screen"/>, a point on the screen
        /// from (0, 0) at the bottom left to (1, 1) at the top right, such as the cursor: the point of the map
        /// under it stays there all the way, as far as the border allows.
        /// </summary>
        public void ZoomAt(double steps, MapPoint screen)
        {
            if (!TakesInput || steps == 0) return;

            double height = ZoomedHeight(steps);
            MapPoint anchor = ToMap(screen);
            EaseTo(AnchoredCenter(anchor, screen, height), height, tuning.ZoomEaseSeconds);
            anchored = true;
            anchorMap = anchor;
            anchorScreen = screen;
            Settle();
        }

        double ZoomedHeight(double steps)
        {
            double step = Math.Max(1 + Precision, tuning.ZoomStep);
            return ClampHeight(toHeight * Math.Pow(step, -steps * ZoomSensitivity));
        }

        // The centre of a view of the given height that has the anchor on the map at the point on the screen.
        MapPoint AnchoredCenter(MapPoint anchor, MapPoint screen, double height)
        {
            return new MapPoint(anchor.X - (screen.X - 0.5) * height * aspect, anchor.Y - (screen.Y - 0.5) * height);
        }

        /// <summary>Eases to the whole-map view.</summary>
        public void ShowWholeMap()
        {
            if (TakesInput) EaseTo(wholeMapCenter, wholeMapHeight, tuning.ZoomEaseSeconds);
        }

        /// <summary>
        /// The way the keys and the screen edges ask the view to move from now on, in screen terms: right
        /// and up are positive, a length of 1 is full speed. A diagonal is no faster than a straight move.
        /// </summary>
        public void Steer(MapPoint direction)
        {
            double length = Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
            steering = length > 1 ? direction * (1 / length) : direction;
        }

        /// <summary>
        /// Grabs the map at <paramref name="screen"/>, a point on the screen from (0, 0) at the bottom left to
        /// (1, 1) at the top right.
        /// </summary>
        public void BeginDrag(MapPoint screen)
        {
            if (!TakesInput) return;

            dragging = true;
            grabbed = ToMap(screen);
        }

        /// <summary>Moves the view so that the grabbed point is under <paramref name="screen"/>, as far as the border allows.</summary>
        public void DragTo(MapPoint screen)
        {
            if (!dragging) return;

            MapPoint size = new MapPoint(shown.Width, shown.Height);
            MapPoint fromCorner = new MapPoint(screen.X * size.X, screen.Y * size.Y);
            MapPoint center = grabbed - fromCorner + size * 0.5;
            Shift(center - shown.Center);
        }

        /// <summary>Lets go of the map.</summary>
        public void EndDrag()
        {
            dragging = false;
        }

        /// <summary>The point on the map at <paramref name="screen"/>, from (0, 0) at the bottom left to (1, 1) at the top right.</summary>
        public MapPoint ToMap(MapPoint screen)
        {
            return new MapPoint(shown.XMin + screen.X * shown.Width, shown.YMin + screen.Y * shown.Height);
        }

        // ------------------------------------------------------------------ time

        /// <summary>Moves and eases the view on by <paramref name="seconds"/> of real time.</summary>
        public void Advance(double seconds)
        {
            if (seconds <= 0) return;

            MapPoint wanted = TakesInput ? steering * MoveSpeed : default;
            MapPoint travelled = Accelerate(wanted, seconds);
            if (travelled.X != 0 || travelled.Y != 0) Shift(travelled * shown.Height);

            if (easeSeconds > 0) easeElapsed += seconds;
            Settle();
        }

        bool TakesInput => !Held && !Locked;

        // Movement stops, or turns away, at once: of the velocity only what runs along the wanted direction
        // is kept, never faster than wanted. From there it eases toward the wanted velocity at a steady rate
        // that reaches full speed in the move ease. Returns how far that took the view, exactly: the same in
        // one step as in many.
        MapPoint Accelerate(MapPoint wanted, double seconds)
        {
            double wantedLength = Math.Sqrt(wanted.X * wanted.X + wanted.Y * wanted.Y);
            if (wantedLength == 0)
            {
                velocity = default;
                return default;
            }

            double along = (velocity.X * wanted.X + velocity.Y * wanted.Y) / wantedLength;
            velocity = wanted * (Math.Max(0, Math.Min(wantedLength, along)) / wantedLength);

            MapPoint gap = wanted - velocity;
            double gapLength = Math.Sqrt(gap.X * gap.X + gap.Y * gap.Y);
            double rate = tuning.MoveEaseSeconds > 0 ? MoveSpeed / tuning.MoveEaseSeconds : double.PositiveInfinity;

            if (gapLength <= rate * seconds)
            {
                double ramp = gapLength / rate; // 0 for an instant change
                MapPoint travelled = (velocity + wanted) * (ramp / 2) + wanted * (seconds - ramp);
                velocity = wanted;
                return travelled;
            }

            MapPoint next = velocity + gap * (rate * seconds / gapLength);
            MapPoint distance = (velocity + next) * (seconds / 2);
            velocity = next;
            return distance;
        }

        // ------------------------------------------------------------------ the view

        void Restart(MapArea worldsArea, CoveredEdges coveredEdges, double windowAspect)
        {
            worlds = worldsArea;
            covered = coveredEdges;
            aspect = windowAspect;
            Held = false;
            Locked = false;
            framed = false;
            dragging = false;
            steering = default;
            velocity = default;
            Layout();
        }

        // The whole-map view for the worlds, the covered edges and the window's shape. Its centre does not
        // depend on the window's shape, only its height does.
        void Layout()
        {
            MapArea whole = ViewFit.Fit(worlds, covered, aspect, tuning.StartingWidth, tuning.StartingHeight);
            wholeMapCenter = whole.Center;
            wholeMapHeight = whole.Height;
        }

        double StartingHeight()
        {
            return ViewFit.Fit(new MapArea(0, 0, tuning.StartingWidth, tuning.StartingHeight), aspect).Height;
        }

        double ClampHeight(double height)
        {
            return Math.Max(ClosestHeight, Math.Min(wholeMapHeight, height));
        }

        MapPoint Clamp(MapPoint center, double height)
        {
            return ViewBorder.Clamp(center, height, aspect, covered, worlds, tuning.Border, WholeMap);
        }

        void Place(MapPoint center, double height)
        {
            fromCenter = toCenter = center;
            fromHeight = toHeight = height;
            easeSeconds = 0;
            easeElapsed = 0;
            anchored = false;
            Settle();
        }

        // Starts an ease from the view as it is now to the given one, inside the border.
        void EaseTo(MapPoint center, double height, double seconds)
        {
            fromCenter = shown.Center;
            fromHeight = shown.Height;
            toHeight = height;
            toCenter = Clamp(center, height);
            easeElapsed = 0;
            easeSeconds = Math.Max(0, seconds);
            anchored = false;
            Settle();
        }

        // Moves the view by a step on the map, without easing, as far as the border allows.
        void Shift(MapPoint step)
        {
            fromCenter = Clamp(fromCenter + step, fromHeight);
            anchorMap = anchorMap + step;
            // A zoom toward a point ends where its anchor puts it. Moving its end, already held at the
            // border, apart from the anchor would make the view jump to that end when the zoom settles.
            toCenter = anchored
                ? Clamp(AnchoredCenter(anchorMap, anchorScreen, toHeight), toHeight)
                : Clamp(toCenter + step, toHeight);
            Settle();
        }

        // Works out the view shown from the ease. Zoom eases in proportion, so that each part of a zoom looks
        // as large as any other; the centre follows the anchor of a zoom toward a point, and otherwise eases
        // along a straight line.
        void Settle()
        {
            if (easeSeconds > 0 && easeElapsed >= easeSeconds)
            {
                fromCenter = toCenter;
                fromHeight = toHeight;
                easeSeconds = 0;
                easeElapsed = 0;
                anchored = false;
            }

            double height = toHeight;
            MapPoint center = toCenter;
            if (easeSeconds > 0)
            {
                double t = easeElapsed / easeSeconds;
                double eased = 1 - (1 - t) * (1 - t); // quick at first, settling at the end
                height = fromHeight * Math.Pow(toHeight / fromHeight, eased);
                center = anchored
                    ? AnchoredCenter(anchorMap, anchorScreen, height)
                    : fromCenter + (toCenter - fromCenter) * eased;
            }

            center = Clamp(center, height);
            shown = MapArea.Around(center, height * aspect, height);
        }
    }
}
