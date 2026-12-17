using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class PerformanceManager : MonoBehaviour
    {
        public static PerformanceManager Instance
        {
            get;
            private set;
        }

        private UniversalRenderPipelineAsset runtimePipeline;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            var source = GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset;

            if (source != null)
            {
                runtimePipeline = Instantiate(source);
                QualitySettings.renderPipeline = runtimePipeline;
            }
        }

        public void ApplyPreset(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:
                    Configure(0.75f, 25f, 1, 1, 0.7f);
                    break;

                case GraphicsPreset.Medium:
                    Configure(0.85f, 50f, 0, 2, 1f);
                    break;

                case GraphicsPreset.High:
                    Configure(1f, 100f, 0, 4, 1.5f);
                    break;

                case GraphicsPreset.Ultra:
                    Configure(1f, 150f, 0, 4, 2f);
                    break;
            }

            Debug.Log($"[CEYLON] Graphics Preset: {preset}");
        }

        private void Configure(
            float renderScale,
            float shadowDistance,
            int textureLimit,
            int msaa,
            float lodBias)
        {
            QualitySettings.globalTextureMipmapLimit = textureLimit;
            QualitySettings.lodBias = lodBias;

            if (runtimePipeline != null)
            {
                runtimePipeline.renderScale = renderScale;
                runtimePipeline.shadowDistance = shadowDistance;
                runtimePipeline.msaaSampleCount = msaa;
            }
        }

        public void ApplyFrameRate(int fps, bool vSync)
        {
            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Application.targetFrameRate = fps;

            Debug.Log($"[CEYLON] Frame Rate: {fps}");
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            Instance = null;

            if (runtimePipeline != null)
            {
                QualitySettings.renderPipeline = null;
                Destroy(runtimePipeline);
            }
        }
    }
}
