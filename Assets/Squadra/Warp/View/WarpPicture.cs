using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Squadra
{
    /// <summary>
    /// The picture of what is solid that a warp bends: while it is taken, one camera copies what it has drawn, and how far
    /// away that is, before it draws anything transparent, for shaders to read as <c>_CameraOpaqueTexture</c> and
    /// <c>_CameraDepthTexture</c>, with <c>_HasPicture</c> at 1. A pass asks for it rather
    /// than the camera's own setting, which an overlay camera ignores. The game's 2D renderer, which draws the battlefield, takes none.
    /// </summary>
    sealed class WarpPicture : ScriptableRenderPass
    {
        static readonly int HasPictureId = Shader.PropertyToID("_HasPicture");

        readonly Camera camera;
        readonly UniversalAdditionalCameraData settings;

        WarpPicture(Camera camera, UniversalAdditionalCameraData settings)
        {
            this.camera = camera;
            this.settings = settings;
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth);
        }

        /// <summary>Has <paramref name="camera"/> take the picture until it is ended; null when it cannot.</summary>
        public static WarpPicture Take(Camera camera)
        {
            if (camera == null) return null;

            UniversalAdditionalCameraData settings = camera.GetUniversalAdditionalCameraData();
            if (!(settings.scriptableRenderer is UniversalRenderer)) return null;

            var picture = new WarpPicture(camera, settings);
            RenderPipelineManager.beginCameraRendering += picture.Ask;
            RenderPipelineManager.endCameraRendering += picture.Tell;
            return picture;
        }

        public void End()
        {
            RenderPipelineManager.beginCameraRendering -= Ask;
            RenderPipelineManager.endCameraRendering -= Tell;
        }

        void Ask(ScriptableRenderContext context, Camera drawn)
        {
            if (drawn != camera || settings == null) return;

            settings.scriptableRenderer.EnqueuePass(this);
            Shader.SetGlobalFloat(HasPictureId, 1f);
        }

        // Any other camera that sees the warp, such as the Scene view's, has no picture, and there space is not bent.
        void Tell(ScriptableRenderContext context, Camera drawn)
        {
            if (drawn == camera) Shader.SetGlobalFloat(HasPictureId, 0f);
        }

        // It draws nothing itself.
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
        }
    }
}
