using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SonKandil.Rendering
{
    /// <summary>
    /// Gives the game its low-resolution, pixelated look by rendering the 3D scene at a fixed
    /// vertical resolution and upscaling it with point filtering. Screen Space Overlay UI is not
    /// affected by URP's render scale, so the HUD stays sharp at native resolution.
    /// The original pipeline asset values are restored on disable, so the asset on disk is not
    /// left modified after leaving Play mode.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PixelatedRenderScale : MonoBehaviour
    {
        [Tooltip("Vertical resolution the 3D scene is rendered at. Lower means chunkier pixels.")]
        [SerializeField, Range(120, 1080)] private int targetVerticalResolution = 270;

        [Tooltip("Turn off to compare against the full-resolution image (useful in the demo).")]
        [SerializeField] private bool pixelationEnabled = true;

        private UniversalRenderPipelineAsset _pipeline;
        private float _originalScale;
        private UpscalingFilterSelection _originalFilter;
        private int _lastScreenHeight;
        private int _lastTarget;
        private bool _lastEnabled;

        public bool PixelationEnabled
        {
            get => pixelationEnabled;
            set { pixelationEnabled = value; Apply(); }
        }

        private void OnEnable()
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null)
            {
                Debug.LogWarning($"{nameof(PixelatedRenderScale)} needs an active URP asset.", this);
                enabled = false;
                return;
            }

            _originalScale = _pipeline.renderScale;
            _originalFilter = _pipeline.upscalingFilter;
            Apply();
        }

        private void OnDisable()
        {
            if (_pipeline == null) return;
            _pipeline.renderScale = _originalScale;
            _pipeline.upscalingFilter = _originalFilter;
        }

        private void LateUpdate()
        {
            // Cheap change detection: only touch the pipeline when something actually changed.
            if (Screen.height != _lastScreenHeight || targetVerticalResolution != _lastTarget ||
                pixelationEnabled != _lastEnabled)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_pipeline == null) return;

            _lastScreenHeight = Screen.height;
            _lastTarget = targetVerticalResolution;
            _lastEnabled = pixelationEnabled;

            if (!pixelationEnabled)
            {
                _pipeline.renderScale = 1f;
                _pipeline.upscalingFilter = _originalFilter;
                return;
            }

            // URP clamps render scale to [0.1, 2]; we never upscale above native.
            float scale = Mathf.Clamp((float)targetVerticalResolution / Mathf.Max(1, Screen.height), 0.1f, 1f);
            _pipeline.renderScale = scale;
            _pipeline.upscalingFilter = UpscalingFilterSelection.Point;
        }
    }
}
