using UnityEngine;

namespace Rubezh.Unity
{
    [RequireComponent(typeof(Camera))]
    public sealed class RtsCameraController : MonoBehaviour
    {
        public Vector3 Pivot = new Vector3(300f, 0f, 500f);
        public float Distance = 320f;
        public float MinDistance = 18f;
        public float MaxDistance = 470f;
        public float Yaw = 0f;
        public float Pitch = 50f;
        public float MoveSpeed = 46f;
        public float RotateSpeed = 95f;
        public float ZoomSpeed = 10f;
        public float MapWidth = 600f;
        public float MapHeight = 1010f;
        // PhotoMode отключает ввод, иначе краевой скролл от «нулевой» мыши
        // уводит камеру и кадры получаются недетерминированными.
        public bool InputEnabled = true;

        private Camera _camera;
        private bool _initialized;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.fieldOfView = 54f;
            _camera.nearClipPlane = 1.5f;
            _camera.farClipPlane = 1200f;
            _camera.allowHDR = true;
            _camera.clearFlags = CameraClearFlags.Skybox;
            ApplyTransform();
            _initialized = true;
        }

        public void Initialize(Vector3 pivot, float mapWidth, float mapHeight)
        {
            MapWidth = mapWidth;
            MapHeight = mapHeight;
            FocusOn(pivot);
        }

        public void FocusOn(Vector3 point)
        {
            Pivot = new Vector3(point.x, 0f, point.z);
            ClampPivot();
            ApplyTransform();
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            if (!InputEnabled)
            {
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float horizontal = (InputCompat.KeyHeld(InputCompat.GameKey.D) ? 1f : 0f) -
                               (InputCompat.KeyHeld(InputCompat.GameKey.A) ? 1f : 0f);
            float vertical = (InputCompat.KeyHeld(InputCompat.GameKey.W) ? 1f : 0f) -
                             (InputCompat.KeyHeld(InputCompat.GameKey.S) ? 1f : 0f);

            // Краевой скролл, как в классических RTS (не работает над панелями HUD).
            Vector2 mouse = InputCompat.MousePosition;
            float edge = 8f;
            if (!PrototypeHUD.PointerOverPanelStatic && mouse.x >= 0f && mouse.y >= 0f && mouse.x <= Screen.width && mouse.y <= Screen.height)
            {
                if (mouse.x < edge) horizontal -= 1f;
                if (mouse.x > Screen.width - edge) horizontal += 1f;
                if (mouse.y < edge) vertical += 1f;
                if (mouse.y > Screen.height - edge) vertical -= 1f;
            }

            Quaternion planarRotation = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 forward = planarRotation * Vector3.forward;
            Vector3 right = planarRotation * Vector3.right;
            float speed = MoveSpeed * Mathf.Lerp(0.65f, 1.6f, Distance / MaxDistance);
            Pivot += (forward * vertical + right * horizontal) * (speed * dt);

            if (InputCompat.KeyHeld(InputCompat.GameKey.Q))
            {
                Yaw -= RotateSpeed * dt;
            }

            if (InputCompat.KeyHeld(InputCompat.GameKey.E))
            {
                Yaw += RotateSpeed * dt;
            }

            float scroll = InputCompat.Scroll;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                Distance = Mathf.Clamp(Distance - scroll * ZoomSpeed, MinDistance, MaxDistance);
            }

            if (InputCompat.MiddleHeld)
            {
                Vector2 delta = InputCompat.MouseDelta;
                Pivot -= right * (delta.x * 0.16f);
                Pivot -= forward * (delta.y * 0.16f);
            }

            ClampPivot();
            ApplyTransform();
        }

        private void ClampPivot()
        {
            Pivot.x = Mathf.Clamp(Pivot.x, 10f, MapWidth - 10f);
            Pivot.z = Mathf.Clamp(Pivot.z, 10f, MapHeight - 10f);
        }

        private void ApplyTransform()
        {
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.rotation = rotation;
            transform.position = new Vector3(Pivot.x, Pivot.y, Pivot.z) - rotation * Vector3.forward * Distance;
        }

        public bool TryGetGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            point = Vector3.zero;
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            Ray ray = _camera.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float enter))
            {
                return false;
            }

            point = ray.GetPoint(enter);
            return true;
        }
    }
}
