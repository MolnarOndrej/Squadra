using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Squadra
{
    /// <summary>
    /// The picture of what is solid that a warp bends: while it is taken, one camera copies what it has drawn before it draws
    /// anything transparent, for shaders to read as <c>_CameraOpaqueTexture</c>. A pass asks for it rather than the camera's own
    /// setting, which an overlay camera ignores. The game's 2D renderer, which draws the battlefield, takes none.
    /// </summary>
    sealed class WarpPicture : ScriptableRenderPass
    {
        readonly Camera camera;

        WarpPicture(Camera camera)
        {
            this.camera = camera;
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Color);
        }

        /// <summary>Has <paramref name="camera"/> take the picture until it is ended; null when it cannot.</summary>
        public static WarpPicture Take(Camera camera)
        {
            if (camera == null || !(camera.GetUniversalAdditionalCameraData().scriptableRenderer is UniversalRenderer)) return null;

            var picture = new WarpPicture(camera);
            RenderPipelineManager.beginCameraRendering += picture.Ask;
            return picture;
        }

        public void End() => RenderPipelineManager.beginCameraRendering -= Ask;

        void Ask(ScriptableRenderContext context, Camera drawn)
        {
            if (drawn == camera) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
        }

        // It draws nothing itself.
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
        }
    }
}
