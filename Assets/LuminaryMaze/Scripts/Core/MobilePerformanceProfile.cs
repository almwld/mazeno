using UnityEngine;

namespace LuminaryMaze
{
    [DefaultExecutionOrder(-1000)]
    public sealed class MobilePerformanceProfile : MonoBehaviour
    {
        [Range(30, 120)] public int targetFrameRate = 60;
        [Range(8f, 60f)] public float shadowDistance = 24f;

        void Awake()
        {
            if (!Application.isMobilePlatform) return;

            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 2;
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadowCascades = 0;
            QualitySettings.shadowDistance = shadowDistance;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.streamingMipmapsActive = true;
        }
    }
}