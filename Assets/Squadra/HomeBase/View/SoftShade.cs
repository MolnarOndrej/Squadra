using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// A shade behind words that stand on the open picture: full over its own box and fading out around it, so that the
    /// words read and no plate cuts a hole into the picture. It is drawn in the element's text color, whose alpha says how
    /// dense it is. How far it fades out to the sides and up and down, and how round its corners are, come from the style
    /// (<c>--shade-wide</c>, <c>--shade-tall</c>, <c>--shade-round</c>).
    /// </summary>
    [UxmlElement]
    public sealed partial class SoftShade : VisualElement
    {
        static readonly CustomStyleProperty<float> WideProperty = new CustomStyleProperty<float>("--shade-wide");
        static readonly CustomStyleProperty<float> TallProperty = new CustomStyleProperty<float>("--shade-tall");
        static readonly CustomStyleProperty<float> RoundProperty = new CustomStyleProperty<float>("--shade-round");

        const int CornerPoints = 7;
        const int RingPoints = CornerPoints * 4;
        const int Rings = 10;

        // The panel blends in linear light, where an even fade looks like a hard edge to the eye: nearly all of it happens in
        // its first third. So the fade is even in what the eye sees, from this brightness of the picture up to all of it.
        const float Darkest = 0.35f;
        const float Eye = 2.2f;

        Color color;
        Vector2 fade = new Vector2(12f, 12f);
        float round = 12f;

        /// <summary>How far it fades out to the sides and above its box, where the style's reach doesn't suit the picture.</summary>
        public Vector2? Reach { get; set; }

        public SoftShade()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
        }

        void OnStyleResolved(CustomStyleResolvedEvent resolved)
        {
            if (resolved.customStyle.TryGetValue(WideProperty, out float wide)) fade.x = wide;
            if (resolved.customStyle.TryGetValue(TallProperty, out float tall)) fade.y = tall;
            if (resolved.customStyle.TryGetValue(RoundProperty, out float newRound)) round = newRound;
            MarkDirtyRepaint();
        }

        // The middle, then one ring of points after the other from the box's edge outward, each fainter.
        void Draw(MeshGenerationContext context)
        {
            Rect box = contentRect;
            if (box.width < 1f || box.height < 1f) return;

            color = resolvedStyle.color;
            Vector2 up = Reach ?? fade;
            var down = new Vector2(up.x, fade.y);
            float corner = Mathf.Min(round, box.width * 0.5f, box.height * 0.5f);
            MeshWriteData mesh = context.Allocate(1 + RingPoints * Rings, RingPoints * 3 + RingPoints * 6 * (Rings - 1));
            mesh.SetNextVertex(At(box.center, 1f));
            for (int ring = 0; ring < Rings; ring++)
            {
                float out01 = ring / (Rings - 1f);
                float strength = Strength(out01);
                for (int i = 0; i < RingPoints; i++)
                {
                    int side = i / CornerPoints;
                    float angle = (side + i % CornerPoints / (CornerPoints - 1f)) * 0.5f * Mathf.PI;
                    var middle = new Vector2(side == 0 || side == 3 ? box.xMax - corner : box.xMin + corner,
                        side < 2 ? box.yMax - corner : box.yMin + corner);
                    var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 reach = new Vector2(corner, corner) + (way.y < 0f ? up : down) * out01;
                    mesh.SetNextVertex(At(middle + Vector2.Scale(way, reach), strength));
                }
            }

            for (int i = 0; i < RingPoints; i++)
            {
                int next = (i + 1) % RingPoints;
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(1 + i));
                mesh.SetNextIndex((ushort)(1 + next));
                for (int ring = 1; ring < Rings; ring++)
                {
                    int inner = 1 + (ring - 1) * RingPoints;
                    int outer = inner + RingPoints;
                    mesh.SetNextIndex((ushort)(inner + i));
                    mesh.SetNextIndex((ushort)(outer + i));
                    mesh.SetNextIndex((ushort)(outer + next));
                    mesh.SetNextIndex((ushort)(inner + i));
                    mesh.SetNextIndex((ushort)(outer + next));
                    mesh.SetNextIndex((ushort)(inner + next));
                }
            }
        }

        static float Strength(float out01)
        {
            float seen = Mathf.Lerp(Darkest, 1f, Mathf.SmoothStep(0f, 1f, out01));
            return (1f - Mathf.Pow(seen, Eye)) / (1f - Mathf.Pow(Darkest, Eye));
        }

        Vertex At(Vector2 point, float strength)
        {
            return new Vertex
            {
                position = new Vector3(point.x, point.y, Vertex.nearZ),
                tint = new Color(color.r, color.g, color.b, color.a * strength),
            };
        }
    }
}
