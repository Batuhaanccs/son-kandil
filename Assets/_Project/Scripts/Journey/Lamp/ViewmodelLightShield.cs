using UnityEngine;
using UnityEngine.Rendering;

namespace SonKandil.Journey
{
    /// <summary>
    /// The kandil lights a whole hall, so an arm's length away it would burn the hands white.
    /// Turns the lamp down only while the hands' own camera renders.
    /// </summary>
    public sealed class ViewmodelLightShield : MonoBehaviour
    {
        [SerializeField] private Light lamp;
        [SerializeField] private Camera viewmodelCamera;
        [SerializeField, Range(0, 1)] private float share = .05f;
        [Tooltip("Where the light stands for the hands only, seen from the eye: beside the head, so both hands read.")]
        [SerializeField] private Vector3 standIn = new(-.05f, .35f, -.25f);
        private float _full;
        private Vector3 _place;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
        }

        private void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (camera != viewmodelCamera) return;
            _full = lamp.intensity;
            _place = lamp.transform.position;
            lamp.intensity = _full * share;
            lamp.transform.position = camera.transform.TransformPoint(standIn);
        }

        private void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera != viewmodelCamera) return;
            lamp.intensity = _full;
            lamp.transform.position = _place;
        }
    }
}
