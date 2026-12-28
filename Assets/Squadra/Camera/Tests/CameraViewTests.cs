using System;
using NUnit.Framework;
using Squadra.Viewpoint;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the camera's view of the battlefield as the player sees it: where a mission or Sandbox run
    /// opens, how far zoom goes, the border no movement passes, the speed of the keys and the screen edges
    /// at every zoom, the player's sensitivities, dragging, the eases on real time, a change in the window's
    /// shape, and the camera held under the pause menu or locked at the end of a mission.
    /// </summary>
    public class CameraViewTests
    {
        const double Tolerance = 1e-6;
        const double Wide = 16.0 / 9.0;
        const double StartingHeightWide = 17.8 / Wide; // 17.8 x 10 fitted to 16:9: the width fills the view

        static readonly CoveredEdges HudBands = new CoveredEdges(0.16, 0.09, 0, 0);
        static readonly CoveredEdges BesidePanel = HudBands.WithRight(0.23);
        static readonly MapArea LargeMap = new MapArea(-30, -20, 60, 40);
        static readonly MapArea SmallMap = new MapArea(-4, -3, 8, 6);
        static readonly MapPoint Middle = new MapPoint(0, 0);

        static CameraTuning Tuning()
        {
            return new CameraTuning
            {
                StartingWidth = 17.8,
                StartingHeight = 10,
                ClosestHeight = 3.5,
                Border = 1,
                ZoomStep = 1.25,
                ZoomEaseSeconds = 0.15,
                MoveSpeed = 1,
                MoveEaseSeconds = 0.15,
                WholeMapEaseSeconds = 1,
            };
        }

        static CameraView Opened(MapArea map, CoveredEdges covered, double aspect, params MapPoint[] startingWorlds)
        {
            var view = new CameraView(Tuning());
            view.Open(map, covered, aspect, startingWorlds);
            return view;
        }

        // ------------------------------------------------------------ the starting view

        [TestCase(16.0 / 9.0, 17.8, StartingHeightWide)]
        [TestCase(4.0 / 3.0, 17.8, 13.35)]
        [TestCase(16.0 / 10.0, 17.8, 11.125)]
        [TestCase(21.0 / 9.0, 23.333333, 10.0)]
        public void A_scene_opens_on_the_starting_area_fitted_to_the_window_whatever_the_size_of_its_map(
            double aspect, double width, double height)
        {
            foreach (MapArea map in new[] { LargeMap, new MapArea(-90, -60, 180, 120) })
            {
                MapArea shown = Opened(map, HudBands, aspect, Middle).Shown;

                Assert.AreEqual(width, shown.Width, 1e-5);
                Assert.AreEqual(height, shown.Height, 1e-5);
            }
        }

        [Test]
        public void A_scene_opens_centred_on_the_players_starting_world()
        {
            MapArea shown = Opened(LargeMap, HudBands, Wide, new MapPoint(5, 3)).Shown;

            AssertPoint(new MapPoint(5, 3), shown.Center);
        }

        [Test]
        public void With_several_starting_worlds_it_opens_on_the_one_furthest_from_the_centre_of_the_map()
        {
            var view = new CameraView(Tuning());
            view.Frame(LargeMap, HudBands, Wide);
            double y = view.WholeMap.Center.Y;

            MapArea shown = Opened(LargeMap, HudBands, Wide, new MapPoint(2, y), new MapPoint(-10, y), new MapPoint(5, y)).Shown;

            AssertPoint(new MapPoint(-10, y), shown.Center);
        }

        [Test]
        public void On_a_tie_it_opens_on_the_first_starting_world()
        {
            var worlds = new[] { new MapPoint(3, 4), new MapPoint(-4, 3), new MapPoint(0, -5) };

            Assert.AreEqual(0, CameraView.StartingWorld(worlds, Middle));
            Assert.AreEqual(-1, CameraView.StartingWorld(new MapPoint[0], Middle));
        }

        [Test]
        public void Centring_on_a_world_at_the_edge_of_the_map_stops_at_the_border()
        {
            MapArea shown = Opened(LargeMap, HudBands, Wide, new MapPoint(29, -19)).Shown;

            Assert.AreEqual(LargeMap.XMax + 1, shown.XMax, Tolerance);
            Assert.AreEqual(LargeMap.YMin - 1, shown.YMin + shown.Height * HudBands.Bottom, Tolerance);
        }

        [Test]
        public void Without_a_starting_world_it_opens_on_the_centre_of_the_whole_map()
        {
            CameraView view = Opened(LargeMap, BesidePanel, Wide);

            AssertPoint(view.WholeMap.Center, view.Shown.Center);
            Assert.AreEqual(StartingHeightWide, view.Shown.Height, Tolerance);
        }

        [TestCase(16.0 / 9.0)]
        [TestCase(4.0 / 3.0)]
        [TestCase(21.0 / 9.0)]
        public void A_small_map_opens_on_the_whole_map_view_it_always_had(double aspect)
        {
            CameraView view = Opened(SmallMap, HudBands, aspect, new MapPoint(3, 2));

            AssertArea(ViewFit.Fit(SmallMap, HudBands, aspect, 17.8, 10), view.Shown);
            AssertArea(view.WholeMap, view.Shown);
        }

        [TestCase(16.0 / 9.0)]
        [TestCase(4.0 / 3.0)]
        [TestCase(16.0 / 10.0)]
        public void A_map_a_little_larger_than_the_starting_view_opens_on_the_whole_map(double aspect)
        {
            var map = new MapArea(-11, -3, 22, 6);
            CameraTuning tuning = Tuning();
            tuning.WholeMapOpeningLimit = 1.5;
            var view = new CameraView(tuning);
            view.Open(map, HudBands, aspect, new[] { new MapPoint(-10, 0) });

            double starting = ViewFit.Fit(new MapArea(0, 0, 17.8, 10), aspect).Height;
            Assert.That(view.WholeMap.Height, Is.GreaterThan(starting + Tolerance).And.LessThanOrEqualTo(1.5 * starting));
            AssertArea(view.WholeMap, view.Shown);
        }

        [Test]
        public void The_room_for_the_hud_and_the_panel_does_not_count_against_the_whole_map_opening_limit()
        {
            var map = new MapArea(-11, -3, 22, 6);
            CameraTuning tuning = Tuning();
            tuning.WholeMapOpeningLimit = 1.5;
            var view = new CameraView(tuning);
            view.Open(map, BesidePanel, Wide, new[] { new MapPoint(-10, 0) });

            Assert.That(view.WholeMap.Height, Is.GreaterThan(1.5 * StartingHeightWide)); // only with the panel's room
            AssertArea(view.WholeMap, view.Shown);
        }

        [Test]
        public void A_map_beyond_the_whole_map_opening_limit_opens_at_the_starting_scale_on_the_starting_world()
        {
            var map = new MapArea(-15, -3, 30, 6);
            CameraTuning tuning = Tuning();
            tuning.WholeMapOpeningLimit = 1.5;
            var view = new CameraView(tuning);
            view.Open(map, HudBands, Wide, new[] { new MapPoint(-14, 0) });

            Assert.That(view.WholeMap.Height, Is.GreaterThan(1.5 * StartingHeightWide));
            Assert.AreEqual(StartingHeightWide, view.Shown.Height, Tolerance);
            Assert.AreEqual(map.XMin - 1, view.Shown.XMin, Tolerance); // centred on the world, stopped at the border
        }

        [TestCase(0.0)]
        [TestCase(1.0)]
        public void A_whole_map_opening_limit_of_one_or_less_opens_on_the_whole_map_only_when_it_fits_the_starting_view(double limit)
        {
            CameraTuning tuning = Tuning();
            tuning.WholeMapOpeningLimit = limit;
            var view = new CameraView(tuning);
            view.Open(new MapArea(-11, -3, 22, 6), HudBands, Wide, new[] { new MapPoint(-10, 0) });

            Assert.AreEqual(StartingHeightWide, view.Shown.Height, Tolerance);
        }

        [Test]
        public void The_whole_map_view_is_never_smaller_than_the_starting_view()
        {
            foreach (MapArea map in new[] { SmallMap, LargeMap, new MapArea(-1, -1, 2, 30), new MapArea(-40, -1, 80, 2) })
            {
                foreach (CoveredEdges covered in new[] { CoveredEdges.None, HudBands, BesidePanel })
                {
                    foreach (double aspect in new[] { 1.0, 4.0 / 3.0, Wide, 21.0 / 9.0 })
                    {
                        double starting = ViewFit.Fit(new MapArea(0, 0, 17.8, 10), aspect).Height;
                        CameraView view = Opened(map, covered, aspect, Middle);

                        Assert.That(view.WholeMap.Height, Is.GreaterThanOrEqualTo(starting - Tolerance));
                        Assert.That(view.Shown.Height, Is.EqualTo(starting).Within(Tolerance)
                            .Or.EqualTo(view.WholeMap.Height).Within(Tolerance));
                    }
                }
            }
        }

        [Test]
        public void A_scene_without_controls_shows_the_whole_map()
        {
            var view = new CameraView(Tuning());
            view.Frame(LargeMap, HudBands, Wide);

            AssertArea(ViewFit.Fit(LargeMap, HudBands, Wide, 17.8, 10), view.Shown);
        }

        [Test]
        public void A_scene_without_controls_keeps_showing_the_whole_map_when_the_window_changes_shape()
        {
            var view = new CameraView(Tuning());
            view.Frame(new MapArea(-8.9, -5, 17.8, 10), CoveredEdges.None, Wide);

            foreach (double aspect in new[] { 4.0 / 3.0, 21.0 / 9.0, 1.0 })
            {
                view.SetAspect(aspect);
                AssertArea(ViewFit.Fit(new MapArea(-8.9, -5, 17.8, 10), aspect), view.Shown);
            }
        }

        // ------------------------------------------------------------ zoom

        [Test]
        public void Zoom_goes_no_closer_than_the_closest_height_and_no_further_out_than_the_whole_map()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);

            view.Zoom(100);
            view.Advance(1);
            Assert.AreEqual(3.5, view.Shown.Height, Tolerance);

            view.Zoom(-100);
            view.Advance(1);
            Assert.AreEqual(view.WholeMap.Height, view.Shown.Height, Tolerance);
        }

        [Test]
        public void Zoom_goes_toward_the_centre_of_the_screen_one_step_at_a_time()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(5, 3));

            view.Zoom(1);
            view.Advance(1);
            AssertPoint(new MapPoint(5, 3), view.Shown.Center);
            Assert.AreEqual(StartingHeightWide / 1.25, view.Shown.Height, Tolerance);

            view.Zoom(-0.5);
            view.Advance(1);
            Assert.AreEqual(StartingHeightWide / 1.25 * Math.Sqrt(1.25), view.Shown.Height, Tolerance);
        }

        [TestCase(1.0)]
        [TestCase(-0.5)]
        public void The_wheel_zooms_toward_the_cursor_keeping_the_point_under_it(double steps)
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(5, 3));
            view.Zoom(2);
            view.Advance(1);
            var cursor = new MapPoint(0.8, 0.3);
            MapPoint under = view.ToMap(cursor);

            view.ZoomAt(steps, cursor);
            view.Advance(0.05);
            AssertPoint(under, view.ToMap(cursor));
            view.Advance(1);
            AssertPoint(under, view.ToMap(cursor));
            Assert.AreEqual(StartingHeightWide / Math.Pow(1.25, 2 + steps), view.Shown.Height, Tolerance);
        }

        [Test]
        public void A_wheel_zoom_toward_the_cursor_stops_at_the_border()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(29, -19));

            view.ZoomAt(-3, new MapPoint(0.1, 0.9));
            view.Advance(1);

            AssertInsideBorder(view.Shown, LargeMap, HudBands);
            Assert.AreEqual(LargeMap.XMax + 1, view.Shown.XMax, Tolerance);
        }

        [Test]
        public void A_drag_during_a_wheel_zoom_moves_the_map_and_the_zoom_still_finishes()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            var cursor = new MapPoint(0.25, 0.75);
            MapPoint under = view.ToMap(cursor);

            view.ZoomAt(1, cursor);
            view.Advance(0.05);
            view.BeginDrag(cursor);
            view.DragTo(new MapPoint(0.35, 0.75));
            AssertPoint(under, view.ToMap(new MapPoint(0.35, 0.75)));
            view.EndDrag();
            view.Advance(1);

            Assert.AreEqual(StartingHeightWide / 1.25, view.Shown.Height, Tolerance);
            AssertInsideBorder(view.Shown, LargeMap, HudBands);
        }

        [Test]
        public void A_move_during_a_wheel_zoom_held_at_the_border_does_not_jump_when_the_zoom_settles()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(29, -19));

            // Zooming out toward the bottom right corner would carry the view past the border there.
            view.ZoomAt(-3, new MapPoint(0.9, 0.1));
            view.Advance(0.05);
            view.BeginDrag(new MapPoint(0.5, 0.5));
            view.DragTo(new MapPoint(0.54, 0.54)); // about a map unit back inward along each axis
            view.EndDrag();

            view.Advance(0.1 - 1e-5);
            MapPoint justBefore = view.Shown.Center;
            view.Advance(2e-5);

            Assert.AreEqual(justBefore.X, view.Shown.Center.X, 1e-3, "x");
            Assert.AreEqual(justBefore.Y, view.Shown.Center.Y, 1e-3, "y");
            AssertInsideBorder(view.Shown, LargeMap, HudBands);
        }

        [Test]
        public void Zooming_out_near_the_border_slides_the_view_back_inside()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(29, -19));

            view.Zoom(-3);
            view.Advance(0.05);
            AssertInsideBorder(view.Shown, LargeMap, HudBands);
            view.Advance(1);
            AssertInsideBorder(view.Shown, LargeMap, HudBands);
            Assert.AreEqual(LargeMap.XMax + 1, view.Shown.XMax, Tolerance);
        }

        [Test]
        public void Home_eases_to_the_whole_map()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(20, 10));

            view.ShowWholeMap();
            view.Advance(0.15);

            AssertArea(view.WholeMap, view.Shown);
        }

        // ------------------------------------------------------------ the border

        [TestCase(16.0 / 9.0)]
        [TestCase(4.0 / 3.0)]
        [TestCase(21.0 / 9.0)]
        public void No_movement_and_no_zoom_takes_the_view_past_the_border(double aspect)
        {
            foreach (CoveredEdges covered in new[] { HudBands, BesidePanel })
            {
                foreach (MapArea map in new[] { LargeMap, SmallMap, new MapArea(-2, -15, 4, 30) })
                {
                    CameraView view = Opened(map, covered, aspect, Middle);
                    foreach (double zoom in new[] { 0.0, 3.0, 10.0, -2.0, -10.0 })
                    {
                        view.Zoom(zoom);
                        view.ZoomAt(zoom / 2, new MapPoint(0.95, 0.05));
                        for (int direction = 0; direction < 8; direction++)
                        {
                            double angle = direction * Math.PI / 4;
                            view.Steer(new MapPoint(Math.Cos(angle), Math.Sin(angle)));
                            for (int frame = 0; frame < 40; frame++)
                            {
                                view.Advance(0.25);
                                AssertInsideBorder(view.Shown, map, covered);
                            }
                        }

                        view.Steer(Middle);
                        view.BeginDrag(new MapPoint(0.5, 0.5));
                        view.DragTo(new MapPoint(-20, 30));
                        AssertInsideBorder(view.Shown, map, covered);
                        view.DragTo(new MapPoint(25, -15));
                        AssertInsideBorder(view.Shown, map, covered);
                        view.EndDrag();
                    }
                }
            }
        }

        [Test]
        public void At_the_border_the_outermost_worlds_are_clear_of_the_covered_edges()
        {
            CameraView view = Opened(LargeMap, BesidePanel, Wide, Middle);

            MapArea shown = MoveFor(view, new MapPoint(1, 0), 60);
            Assert.AreEqual(1, shown.XMax - shown.Width * BesidePanel.Right - LargeMap.XMax, Tolerance, "beside the panel");

            shown = MoveFor(view, new MapPoint(0, 1), 60);
            Assert.AreEqual(1, shown.YMax - shown.Height * BesidePanel.Top - LargeMap.YMax, Tolerance, "below the top bar");

            shown = MoveFor(view, new MapPoint(-1, -1), 60);
            Assert.AreEqual(1, LargeMap.XMin - shown.XMin, Tolerance, "at the left edge");
            Assert.AreEqual(1, LargeMap.YMin - (shown.YMin + shown.Height * BesidePanel.Bottom), Tolerance, "above the hint line");
        }

        [Test]
        public void At_the_whole_map_view_nothing_pans()
        {
            foreach (CoveredEdges covered in new[] { HudBands, BesidePanel })
            {
                CameraView view = Opened(LargeMap, covered, Wide, Middle);
                view.ShowWholeMap();
                view.Advance(1);
                MapArea whole = view.WholeMap;

                foreach (MapPoint direction in new[] { new MapPoint(1, 0), new MapPoint(-1, 0), new MapPoint(0, 1), new MapPoint(0, -1) })
                    AssertArea(whole, MoveFor(view, direction, 5));

                view.Steer(Middle);
                view.BeginDrag(new MapPoint(0.5, 0.5));
                view.DragTo(new MapPoint(0.1, 0.9));
                view.EndDrag();
                AssertArea(whole, view.Shown);
            }
        }

        [Test]
        public void Once_the_worlds_fit_along_one_axis_only_the_other_axis_pans()
        {
            // A wide, low map: zoomed out to about 20 units, its height fits clear of the HUD, its width does not.
            var wide = new MapArea(-30, -5, 60, 10);
            CameraView view = Opened(wide, HudBands, Wide, Middle);
            view.Zoom(-3);
            view.Advance(1);
            MapArea before = view.Shown;
            Assert.That(before.Height * (1 - HudBands.Top - HudBands.Bottom), Is.GreaterThan(wide.Height));
            Assert.That(before.Width, Is.LessThan(wide.Width));

            MapArea up = MoveFor(view, new MapPoint(0, 1), 2);
            Assert.AreEqual(before.Center.Y, up.Center.Y, Tolerance);

            MapArea right = MoveFor(view, new MapPoint(1, 0), 2);
            Assert.That(right.Center.X, Is.GreaterThan(before.Center.X + 1));
            Assert.AreEqual(before.Center.Y, right.Center.Y, Tolerance);
        }

        [Test]
        public void Panning_fades_out_as_the_view_grows_to_hold_every_world()
        {
            // LargeMap is 40 high; at 16:9 its height fits clear of the HUD only at the whole-map view. From
            // there, zooming in a little at a time gives back the room to pan bit by bit.
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.ShowWholeMap();
            view.Advance(1);
            double previous = -1;
            bool between = false;
            foreach (double steps in new[] { 0.0, 0.05, 0.05, 0.1, 0.2, 0.5, 1.0 })
            {
                view.Zoom(steps);
                view.Advance(1);
                double uncovered = view.Shown.Height * (1 - HudBands.Top - HudBands.Bottom);
                double border = Math.Max(0, Math.Min(1, (LargeMap.Height - uncovered) / 2));

                double top = MoveFor(view, new MapPoint(0, 1), 60).Center.Y;
                double bottom = MoveFor(view, new MapPoint(0, -1), 60).Center.Y;
                view.Steer(Middle);

                double range = top - bottom;
                Assert.AreEqual(Math.Max(0, LargeMap.Height + 2 * border - uncovered), range, Tolerance);
                if (previous < 0) Assert.AreEqual(0, range, Tolerance, "at the whole-map view");
                else Assert.That(range, Is.GreaterThan(previous));
                if (range > Tolerance && border < 1 - Tolerance) between = true;
                previous = range;
            }

            Assert.That(between, "no zoom fell where the border is shrinking");
        }

        [Test]
        public void A_map_that_fits_at_the_starting_scale_opens_with_every_world_in_place()
        {
            // Beside the Sandbox's panel the whole-map view is larger than the starting view, but the small
            // map's worlds already fit: wherever the player's world is, the view opens on the same place.
            CameraView left = Opened(SmallMap, BesidePanel, Wide, new MapPoint(-3, -2));
            CameraView right = Opened(SmallMap, BesidePanel, Wide, new MapPoint(3, 2));

            AssertArea(left.Shown, right.Shown);
            Assert.AreEqual(StartingHeightWide, left.Shown.Height, Tolerance);
            MapArea shown = left.Shown;
            Assert.That(SmallMap.XMin, Is.GreaterThanOrEqualTo(shown.XMin - Tolerance));
            Assert.That(SmallMap.XMax, Is.LessThanOrEqualTo(shown.XMax - shown.Width * BesidePanel.Right + Tolerance));
            Assert.That(SmallMap.YMin, Is.GreaterThanOrEqualTo(shown.YMin + shown.Height * BesidePanel.Bottom - Tolerance));
            Assert.That(SmallMap.YMax, Is.LessThanOrEqualTo(shown.YMax - shown.Height * BesidePanel.Top + Tolerance));
        }

        // ------------------------------------------------------------ moving

        [Test]
        public void Keys_and_edges_move_the_view_the_same_share_of_the_screen_per_second_at_every_zoom()
        {
            CameraView far = Opened(LargeMap, HudBands, Wide, Middle);
            CameraView near = Opened(LargeMap, HudBands, Wide, Middle);
            near.Zoom(4);
            near.Advance(1);

            double farShare = (MoveFor(far, new MapPoint(1, 0), 0.5).Center.X - 0) / far.Shown.Height;
            double nearShare = (MoveFor(near, new MapPoint(1, 0), 0.5).Center.X - 0) / near.Shown.Height;

            Assert.That(near.Shown.Height, Is.LessThan(far.Shown.Height / 2));
            Assert.AreEqual(farShare, nearShare, Tolerance);
        }

        [Test]
        public void Movement_eases_in_runs_at_its_speed_in_real_seconds_and_stops_at_once()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            double height = view.Shown.Height;

            // Full speed after the 0.15 s ease, one screen height per second: half speed on average while easing in.
            MoveFor(view, new MapPoint(1, 0), 1);
            Assert.AreEqual((0.075 + 0.85) * height, view.Shown.Center.X, Tolerance);

            view.Steer(Middle);
            view.Advance(1);
            Assert.AreEqual((0.075 + 0.85) * height, view.Shown.Center.X, Tolerance);
        }

        [Test]
        public void Turning_back_drops_the_old_direction_at_once()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            double height = view.Shown.Height;
            MoveFor(view, new MapPoint(1, 0), 1);
            double reached = view.Shown.Center.X;

            // Back the other way: no drift on to the right, only the ease in to the left.
            MoveFor(view, new MapPoint(-1, 0), 0.15);
            Assert.AreEqual(reached - 0.075 * height, view.Shown.Center.X, Tolerance);
        }

        [Test]
        public void A_diagonal_is_no_faster_than_a_straight_move()
        {
            CameraView straight = Opened(LargeMap, HudBands, Wide, Middle);
            CameraView diagonal = Opened(LargeMap, HudBands, Wide, Middle);

            MapPoint a = MoveFor(straight, new MapPoint(1, 0), 0.5).Center;
            MapPoint b = MoveFor(diagonal, new MapPoint(1, 1), 0.5).Center;

            Assert.AreEqual(a.X, Math.Sqrt(b.X * b.X + b.Y * b.Y), Tolerance);
        }

        [Test]
        public void A_drag_keeps_the_grabbed_point_under_the_cursor_until_the_border()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.Zoom(2);
            view.Advance(1);
            MapPoint grabbed = view.ToMap(new MapPoint(0.4, 0.5));

            view.BeginDrag(new MapPoint(0.4, 0.5));
            view.DragTo(new MapPoint(0.3, 0.7));
            AssertPoint(grabbed, view.ToMap(new MapPoint(0.3, 0.7)));
            view.DragTo(new MapPoint(0.9, 0.1));
            AssertPoint(grabbed, view.ToMap(new MapPoint(0.9, 0.1)));

            view.DragTo(new MapPoint(-40, 0.5));
            Assert.AreEqual(LargeMap.XMax + 1, view.Shown.XMax, Tolerance);

            view.EndDrag();
            MapArea released = view.Shown;
            view.DragTo(new MapPoint(0.5, 0.5));
            AssertArea(released, view.Shown);
        }

        // ------------------------------------------------------------ the player's sensitivities

        [TestCase(0.25)]
        [TestCase(1.0)]
        [TestCase(2.0)]
        public void Move_sensitivity_scales_the_speed_of_the_keys_and_edges_but_not_how_long_it_takes_to_reach(double sensitivity)
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.MoveSensitivity = sensitivity;
            double height = view.Shown.Height;

            // As at the standard sensitivity, full speed comes after the 0.15 s ease.
            MoveFor(view, new MapPoint(1, 0), 0.65);
            Assert.AreEqual((0.075 + 0.5) * sensitivity * height, view.Shown.Center.X, Tolerance);
        }

        [TestCase(0.25)]
        [TestCase(1.0)]
        [TestCase(2.0)]
        public void Zoom_sensitivity_scales_every_zoom_step_in_proportion(double sensitivity)
        {
            CameraView keys = Opened(LargeMap, HudBands, Wide, Middle);
            keys.ZoomSensitivity = sensitivity;
            keys.Zoom(1);
            keys.Advance(1);
            Assert.AreEqual(StartingHeightWide / Math.Pow(1.25, sensitivity), keys.Shown.Height, Tolerance);

            // As many steps back out end where they began.
            keys.Zoom(-1);
            keys.Advance(1);
            Assert.AreEqual(StartingHeightWide, keys.Shown.Height, Tolerance);

            CameraView wheel = Opened(LargeMap, HudBands, Wide, Middle);
            wheel.ZoomSensitivity = sensitivity;
            var cursor = new MapPoint(0.8, 0.3);
            MapPoint under = wheel.ToMap(cursor);
            wheel.ZoomAt(1, cursor);
            wheel.Advance(1);
            Assert.AreEqual(StartingHeightWide / Math.Pow(1.25, sensitivity), wheel.Shown.Height, Tolerance);
            AssertPoint(under, wheel.ToMap(cursor));
        }

        [Test]
        public void Each_sensitivity_leaves_the_other_and_a_drag_alone()
        {
            CameraView standard = Opened(LargeMap, HudBands, Wide, Middle);
            CameraView quickToMove = Opened(LargeMap, HudBands, Wide, Middle);
            quickToMove.MoveSensitivity = 2;
            CameraView quickToZoom = Opened(LargeMap, HudBands, Wide, Middle);
            quickToZoom.ZoomSensitivity = 2;

            AssertArea(MoveFor(standard, new MapPoint(1, 0), 0.5), MoveFor(quickToZoom, new MapPoint(1, 0), 0.5));

            foreach (CameraView view in new[] { standard, quickToMove })
            {
                view.Steer(Middle);
                view.Zoom(1);
                view.Advance(1);
            }

            Assert.AreEqual(standard.Shown.Height, quickToMove.Shown.Height, Tolerance);

            MapPoint grabbed = quickToMove.ToMap(new MapPoint(0.5, 0.5));
            quickToMove.BeginDrag(new MapPoint(0.5, 0.5));
            quickToMove.DragTo(new MapPoint(0.4, 0.45));
            AssertPoint(grabbed, quickToMove.ToMap(new MapPoint(0.4, 0.45)));
        }

        [Test]
        public void The_sensitivities_stay_when_the_next_mission_opens()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.MoveSensitivity = 1.5;
            view.ZoomSensitivity = 0.5;

            view.Open(LargeMap, HudBands, Wide, new[] { Middle });

            Assert.AreEqual(1.5, view.MoveSensitivity);
            Assert.AreEqual(0.5, view.ZoomSensitivity);
        }

        // ------------------------------------------------------------ eases on real time

        [Test]
        public void A_zoom_reaches_its_target_within_its_ease()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.Zoom(1);

            view.Advance(0.149);
            Assert.That(view.Shown.Height, Is.GreaterThan(view.TargetHeight + Tolerance));

            view.Advance(0.001);
            Assert.AreEqual(view.TargetHeight, view.Shown.Height, Tolerance);
        }

        [Test]
        public void A_new_zoom_step_while_easing_continues_from_where_the_view_is()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.Zoom(1);
            view.Advance(0.05);
            double between = view.Shown.Height;

            view.Zoom(1);
            Assert.AreEqual(between, view.Shown.Height, Tolerance);
            view.Advance(0.15);
            Assert.AreEqual(StartingHeightWide / (1.25 * 1.25), view.Shown.Height, Tolerance);
        }

        [Test]
        public void One_large_step_gives_the_same_view_as_many_small_ones()
        {
            CameraView once = Opened(LargeMap, HudBands, Wide, Middle);
            CameraView often = Opened(LargeMap, HudBands, Wide, Middle);

            // A zoom, and one toward the cursor
            once.Zoom(2);
            often.Zoom(2);
            once.Advance(0.1);
            for (int i = 0; i < 10; i++) often.Advance(0.01);
            AssertArea(once.Shown, often.Shown);
            once.ZoomAt(-1, new MapPoint(0.2, 0.7));
            often.ZoomAt(-1, new MapPoint(0.2, 0.7));
            once.Advance(0.12);
            for (int i = 0; i < 12; i++) often.Advance(0.01);
            AssertArea(once.Shown, often.Shown);

            // Movement, easing in and running
            once.Advance(1);
            often.Advance(1);
            once.Steer(new MapPoint(1, -0.5));
            often.Steer(new MapPoint(1, -0.5));
            once.Advance(0.7);
            for (int i = 0; i < 70; i++) often.Advance(0.01);
            AssertArea(once.Shown, often.Shown);

            // The way to the whole map at the end of a mission
            once.Steer(Middle);
            often.Steer(Middle);
            once.Advance(1);
            often.Advance(1);
            once.Lock();
            often.Lock();
            once.Advance(0.6);
            for (int i = 0; i < 60; i++) often.Advance(0.01);
            AssertArea(once.Shown, often.Shown);
        }

        // ------------------------------------------------------------ the window's shape

        [Test]
        public void A_change_in_the_window_shape_keeps_the_zoom_and_the_view_inside_the_border()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(29, 19));
            view.Zoom(1);
            view.Advance(1);
            double height = view.Shown.Height;

            foreach (double aspect in new[] { 21.0 / 9.0, 4.0 / 3.0, 1.0, Wide })
            {
                view.SetAspect(aspect);

                Assert.AreEqual(height, view.Shown.Height, Tolerance);
                Assert.AreEqual(height * aspect, view.Shown.Width, Tolerance);
                AssertInsideBorder(view.Shown, LargeMap, HudBands);
            }
        }

        [Test]
        public void A_wider_window_never_shows_more_than_the_whole_map()
        {
            CameraView view = Opened(new MapArea(-30, -5, 60, 10), HudBands, 4.0 / 3.0, Middle);
            view.ShowWholeMap();
            view.Advance(1);

            view.SetAspect(21.0 / 9.0);

            AssertArea(view.WholeMap, view.Shown);
        }

        // ------------------------------------------------------------ held and locked

        [Test]
        public void A_held_camera_takes_no_input_and_what_is_moving_settles()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, Middle);
            view.Zoom(1);
            view.SetHeld(true);
            view.Advance(1);
            MapArea settled = view.Shown;
            Assert.AreEqual(view.TargetHeight, settled.Height, Tolerance);

            view.Zoom(2);
            view.ShowWholeMap();
            view.Steer(new MapPoint(1, 0));
            view.BeginDrag(new MapPoint(0.5, 0.5));
            view.DragTo(new MapPoint(0.1, 0.1));
            view.Advance(1);
            AssertArea(settled, view.Shown);

            view.SetHeld(false);
            view.Zoom(1);
            view.Advance(1);
            Assert.That(view.Shown.Height, Is.LessThan(settled.Height));
        }

        [Test]
        public void A_locked_camera_eases_to_the_whole_map_and_then_takes_no_input()
        {
            CameraView view = Opened(LargeMap, HudBands, Wide, new MapPoint(20, 10));

            view.Lock();
            view.Advance(0.5);
            Assert.That(view.Shown.Height, Is.LessThan(view.WholeMap.Height - Tolerance));
            view.Advance(0.5);
            AssertArea(view.WholeMap, view.Shown);

            view.Zoom(3);
            view.Steer(new MapPoint(1, 1));
            view.BeginDrag(new MapPoint(0.5, 0.5));
            view.DragTo(new MapPoint(0.1, 0.1));
            view.Advance(1);
            AssertArea(view.WholeMap, view.Shown);
        }

        // ------------------------------------------------------------ helpers

        static MapArea MoveFor(CameraView view, MapPoint direction, double seconds)
        {
            view.Steer(direction);
            view.Advance(seconds);
            return view.Shown;
        }

        // The uncovered part of the screen goes no further than the border past the worlds, along each axis
        // where it is not larger than the worlds with their border.
        static void AssertInsideBorder(MapArea shown, MapArea map, CoveredEdges covered)
        {
            const double border = 1;
            double left = shown.XMin + shown.Width * covered.Left;
            double right = shown.XMax - shown.Width * covered.Right;
            double bottom = shown.YMin + shown.Height * covered.Bottom;
            double top = shown.YMax - shown.Height * covered.Top;

            if (right - left <= map.Width + 2 * border)
            {
                Assert.That(left, Is.GreaterThanOrEqualTo(map.XMin - border - Tolerance), "left");
                Assert.That(right, Is.LessThanOrEqualTo(map.XMax + border + Tolerance), "right");
            }

            if (top - bottom <= map.Height + 2 * border)
            {
                Assert.That(bottom, Is.GreaterThanOrEqualTo(map.YMin - border - Tolerance), "bottom");
                Assert.That(top, Is.LessThanOrEqualTo(map.YMax + border + Tolerance), "top");
            }
        }

        static void AssertPoint(MapPoint expected, MapPoint actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tolerance, "x");
            Assert.AreEqual(expected.Y, actual.Y, Tolerance, "y");
        }

        static void AssertArea(MapArea expected, MapArea actual)
        {
            Assert.AreEqual(expected.XMin, actual.XMin, Tolerance, "left edge");
            Assert.AreEqual(expected.YMin, actual.YMin, Tolerance, "bottom edge");
            Assert.AreEqual(expected.Width, actual.Width, Tolerance, "width");
            Assert.AreEqual(expected.Height, actual.Height, Tolerance, "height");
        }
    }
}
