using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KingKhufu.Core
{
    public sealed class RtsCameraController : MonoBehaviour
    {
        public Vector3 focus = new Vector3(0f, 0f, 4f);
        public float distance = 72f;
        public float yaw;
        private Vector2 lastPointer;
        private bool dragging;
        private float lastPinch;

        private void Update()
        {
            HandleTouch();
            HandleMouse();
            distance = Mathf.Clamp(distance, 24f, 115f);
            focus.x = Mathf.Clamp(focus.x, -70f, 70f);
            focus.z = Mathf.Clamp(focus.z, -55f, 125f);
            Quaternion rotation = Quaternion.Euler(52f, yaw, 0f);
            transform.position = focus + rotation * new Vector3(0f, 0f, -distance);
            transform.rotation = rotation;
        }
        public void SetFocus(Vector3 value, float newDistance)
        {
            focus = value; distance = newDistance;
        }
        private void HandleMouse()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) { dragging = true; lastPointer = Input.mousePosition; }
            if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2)) dragging = false;
            if (dragging)
            {
                Vector2 delta = (Vector2)Input.mousePosition - lastPointer;
                lastPointer = Input.mousePosition;
                Pan(delta);
            }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f) distance -= scroll * 38f;
            Vector3 keyboard = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (keyboard.sqrMagnitude > 0f) focus += Quaternion.Euler(0f, yaw, 0f) * keyboard.normalized * 34f * Time.deltaTime;
            if (Input.GetKey(KeyCode.Q)) yaw -= 45f * Time.deltaTime;
            if (Input.GetKey(KeyCode.E)) yaw += 45f * Time.deltaTime;
        }
        private void HandleTouch()
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Moved && touch.position.y > Screen.height * 0.24f) Pan(touch.deltaPosition);
            }
            else if (Input.touchCount == 2)
            {
                Touch a = Input.GetTouch(0); Touch b = Input.GetTouch(1);
                float pinch = Vector2.Distance(a.position, b.position);
                if (lastPinch > 0f) distance -= (pinch - lastPinch) * 0.08f;
                lastPinch = pinch;
            }
            else lastPinch = 0f;
        }
        private void Pan(Vector2 screenDelta)
        {
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            focus -= (right * screenDelta.x + forward * screenDelta.y) * distance * 0.0012f;
        }
    }

    public sealed class AdaptiveQuality : MonoBehaviour
    {
        private float averageFrameTime = 1f / 60f;
        private float timer;
        private int level = 2;

        private void Start() => Apply();
        private void Update()
        {
            averageFrameTime = Mathf.Lerp(averageFrameTime, Time.unscaledDeltaTime, 0.04f);
            timer += Time.unscaledDeltaTime;
            if (timer < 3f) return;
            timer = 0f;
            float fps = 1f / Mathf.Max(0.001f, averageFrameTime);
            if (fps < 38f && level > 0) { level--; Apply(); }
            else if (fps > 57f && level < 2) { level++; Apply(); }
        }
        private void Apply()
        {
            QualitySettings.shadowDistance = level == 0 ? 45f : level == 1 ? 80f : 130f;
            QualitySettings.shadowResolution = level == 0 ? ShadowResolution.Low : level == 1 ? ShadowResolution.Medium : ShadowResolution.High;
            QualitySettings.anisotropicFiltering = level == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            float scale = level == 0 ? 0.72f : level == 1 ? 0.88f : 1f;
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = scale;
                urp.shadowDistance = QualitySettings.shadowDistance;
                urp.msaaSampleCount = level == 2 ? 2 : 1;
            }
        }
    }
}
