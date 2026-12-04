using System;
using System.Collections.Generic;
using Squadra.MissionEditing;
using Squadra.Missions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The text on the mission canvas: node IDs. They are
    /// ordinary labels laid over the drawing, so their text keeps one size on screen at any zoom.
    /// A node's ID stands under its body. Labels are reused; those of nodes out of view are hidden.
    /// </summary>
    sealed class MissionCanvasLabels
    {
        const string NodeLabelClass = "canvas__node-label";

        // How far outside the canvas a body may be for its label still to be laid out, and the room
        // a label is given at the canvas's edges, in pixels.
        const double NodeLabelMargin = 80d;
        const double NodeLabelRoom = 24d;

        readonly VisualElement layer;
        readonly List<Label> nodeLabels = new List<Label>();

        /// <summary>Adds the layer the labels live in to the canvas, over its whole area.</summary>
        public MissionCanvasLabels(VisualElement canvas)
        {
            layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = 0f;
            layer.style.top = 0f;
            layer.style.right = 0f;
            layer.style.bottom = 0f;
            canvas.Add(layer);
        }

        /// <summary>Puts every label where its node is now. A null session hides them all.</summary>
        public void Layout(Rect box, MapViewport viewport, MissionEditorSession session)
        {
            if (session == null || float.IsNaN(box.width) || box.width < 1f)
            {
                Trim(0);
                return;
            }

            MissionDefinition mission = session.Document.Mission;
            int used = 0;
            foreach (MissionNode node in mission.Nodes)
            {
                NodeFootprint body = viewport.FootprintOf(node, mission.DistanceScale);
                if (!body.Touches(box, NodeLabelMargin)) continue;

                double left = body.X;
                double top = body.Y + MissionCanvasPainter.ReachOf(body) + 4d;
                if (body.Touches(box, 0d))
                {
                    // A body that runs off the canvas keeps its ID in view, at the nearest edge.
                    left = Math.Max(NodeLabelRoom, Math.Min(box.width - NodeLabelRoom, left));
                    top = Math.Min(top, box.height - NodeLabelRoom);
                }

                Label label = LabelAt(used++);
                label.text = node.Id;
                label.style.left = (float)Math.Max(-NodeLabelMargin, Math.Min(box.width + NodeLabelMargin, left));
                label.style.top = (float)Math.Min(top, box.height + NodeLabelMargin);
                label.style.translate = new Translate(Length.Percent(-50f), 0f);
                label.EnableInClassList(NodeLabelClass + "--selected", session.Selection.IsNode(node.Id));
            }

            Trim(used);
        }

        /// <summary>The text of the labels now showing: node IDs.</summary>
        public List<string> Visible()
        {
            var texts = new List<string>();
            foreach (Label label in nodeLabels)
                if (label.style.display != DisplayStyle.None) texts.Add(label.text);
            return texts;
        }

        Label LabelAt(int index)
        {
            if (index < nodeLabels.Count)
            {
                nodeLabels[index].style.display = DisplayStyle.Flex;
                return nodeLabels[index];
            }

            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(NodeLabelClass);
            label.style.position = Position.Absolute;
            layer.Add(label);
            nodeLabels.Add(label);
            return label;
        }

        void Trim(int used)
        {
            for (int i = used; i < nodeLabels.Count; i++) nodeLabels[i].style.display = DisplayStyle.None;
        }
    }
}
