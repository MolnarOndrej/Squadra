using System.Collections.Generic;
using Squadra.Campaign;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The campaign's marks over Command's great door, a lamp for every mission: won ones burn in the place's color, the
    /// next one pulses slowly in amber, and those to come are dark. Their seats are marks in the citadel's model
    /// (<c>Campaign.0</c> and so on, Z out of the wall); a mission without a seat has no lamp.
    /// </summary>
    sealed class CampaignLamps
    {
        static readonly int AccentGlowId = Shader.PropertyToID("_AccentGlow");
        // A lamp in the place's color, as kit.py paints one: its number among the hull's colors is in the red.
        static readonly Color32 AccentPaint = new Color32(76, 0, 128, 128);
        // Of the hull's marker lights, and a bit brighter.
        static readonly Color Amber = new Color(3.8f, 2.3f, 0.6f);
        const float WonGlow = 2.5f;
        const float Radius = 0.0525f;
        const int Sides = 20;
        const float PulseSeconds = 3f;
        // How dark the next one's lamp gets between two pulses, as a share of its brightest.
        const float Dimmest = 0.22f;

        readonly Matrix4x4[] seats;
        readonly Matrix4x4[] won;
        readonly Matrix4x4[] next = new Matrix4x4[1];
        readonly Mesh face;
        // Of their own, for the model's may not allow instancing, and the place's light doesn't run through these lamps.
        readonly Material look;
        readonly MaterialPropertyBlock wonLook = new MaterialPropertyBlock();
        readonly MaterialPropertyBlock nextLook = new MaterialPropertyBlock();
        RenderParams drawWon;
        RenderParams drawNext;
        int wonCount;
        bool hasNext;

        /// <param name="marks">The lamps' seats, in the campaign's order.</param>
        /// <param name="hull">The material of the place's own model.</param>
        /// <param name="color">The place's.</param>
        public CampaignLamps(IList<Transform> marks, Material hull, Color color)
        {
            seats = new Matrix4x4[marks.Count];
            won = new Matrix4x4[marks.Count];
            for (int i = 0; i < seats.Length; i++)
                seats[i] = Matrix4x4.TRS(marks[i].position + marks[i].forward * 0.003f, marks[i].rotation, Vector3.one);
            face = MakeFace();
            look = new Material(hull) { name = "Campaign Lamps", hideFlags = HideFlags.DontSave, enableInstancing = true };
            wonLook.SetColor(AccentGlowId, color.linear * WonGlow);
            var within = new Bounds(marks[0].position, 6f * Vector3.one);
            drawWon = new RenderParams(look) { worldBounds = within, matProps = wonLook, shadowCastingMode = ShadowCastingMode.Off };
            drawNext = new RenderParams(look) { worldBounds = within, matProps = nextLook, shadowCastingMode = ShadowCastingMode.Off };
        }

        /// <summary>Lights the lamps for the campaign's missions, in their order.</summary>
        /// <param name="upNext">The mission the player goes to next, or -1.</param>
        public void Show(IReadOnlyList<MissionState> states, int upNext)
        {
            wonCount = 0;
            for (int i = 0; i < Mathf.Min(states.Count, seats.Length); i++)
                if (states[i] == MissionState.Completed) won[wonCount++] = seats[i];
            hasNext = upNext >= 0 && upNext < seats.Length;
            if (hasNext) next[0] = seats[upNext];
        }

        /// <summary>Call once a frame.</summary>
        public void Draw()
        {
            if (wonCount > 0) Graphics.RenderMeshInstanced(drawWon, face, 0, won, wonCount);
            if (!hasNext) return;

            float beat = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / PulseSeconds * 2f * Mathf.PI);
            nextLook.SetColor(AccentGlowId, Amber * Mathf.Lerp(Dimmest, 1f, beat));
            Graphics.RenderMeshInstanced(drawNext, face, 0, next, 1);
        }

        public void Destroy()
        {
            Object.Destroy(face);
            Object.Destroy(look);
        }

        // A round face along Z.
        static Mesh MakeFace()
        {
            var points = new Vector3[Sides];
            var normals = new Vector3[Sides];
            var paints = new Color32[Sides];
            var triangles = new int[(Sides - 2) * 3];
            for (int i = 0; i < Sides; i++)
            {
                float angle = 2f * Mathf.PI * i / Sides;
                points[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Radius;
                normals[i] = Vector3.forward;
                paints[i] = AccentPaint;
            }

            for (int i = 0; i < Sides - 2; i++)
            {
                triangles[3 * i] = 0;
                triangles[3 * i + 1] = i + 1;
                triangles[3 * i + 2] = i + 2;
            }

            return new Mesh
            {
                name = "Campaign Lamp",
                hideFlags = HideFlags.DontSave,
                vertices = points,
                normals = normals,
                colors32 = paints,
                triangles = triangles,
            };
        }
    }
}
