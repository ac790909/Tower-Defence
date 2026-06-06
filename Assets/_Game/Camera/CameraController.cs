using UnityEngine;
using UnityEngine.EventSystems;

namespace TowerDefense.Camera
{
    public class CameraController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float panSpeed = 25f;
        [SerializeField] private float panBorderThickness = 20f;
        [SerializeField] private Vector2 panLimitX = new Vector2(-16f, 16f);
        [SerializeField] private Vector2 panLimitZ = new Vector2(-14f, 14f);
        [SerializeField] private Vector2 freePanLimitX = new Vector2(-30f, 30f);
        [SerializeField] private Vector2 freePanLimitZ = new Vector2(-30f, 30f);

        [Header("Zoom")]
        [SerializeField] private float zoomSpeed = 5f;
        [SerializeField] private float minY = 1.5f;
        [SerializeField] private float maxY = 45f;

        [Header("Rotation")]
        [SerializeField] private float rotationSpeed = 100f;

        [Header("Fixed Camera")]
        [SerializeField] private Vector3 _fixedPosition = new Vector3(0, 16, -18);
        [SerializeField] private Quaternion _fixedRotation = Quaternion.Euler(38, 0, 0);

        public Vector3 FixedPosition { get => _fixedPosition; set => _fixedPosition = value; }
        public Quaternion FixedRotation { get => _fixedRotation; set => _fixedRotation = value; }

        private Vector3 dragOrigin;
        private bool isDragging = false;
        private bool isFocusing = false;
        private bool _isFree = false;

        public bool IsFree
        {
            get => _isFree;
            set
            {
                _isFree = value;
                if (!_isFree)
                {
                    // Snap back to fixed position smoothly
                    transform.position = _fixedPosition;
                    transform.rotation = _fixedRotation;
                }
                Debug.Log($"Camera: {(value ? "FREE" : "FIXED")}");
            }
        }

        private void Awake()
        {
            // 默认使用场景/序列化值；LevelManager.Start() 会覆盖
        }

        private void Update()
        {
            // Toggle fixed/free with V key
            if (Input.GetKeyDown(KeyCode.V))
            {
                IsFree = !_isFree;
            }

            if (!_isFree) return;
            HandleMouseInput();
            HandleTouchInput();
            HandleKeyboardInput();
        }

        private void LateUpdate()
        {
            if (!_isFree)
            {
                // Maintain fixed position every frame (prevents drift)
                transform.position = _fixedPosition;
                transform.rotation = _fixedRotation;
            }
        }

        private void HandleMouseInput()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (isFocusing) return;

            // Pan with middle mouse
            if (Input.GetMouseButtonDown(2))
            {
                dragOrigin = Input.mousePosition;
                isDragging = true;
            }

            if (isDragging && Input.GetMouseButton(2))
            {
                Vector3 delta = Input.mousePosition - dragOrigin;
                Vector3 move = new Vector3(-delta.x * panSpeed * 0.01f, 0, -delta.y * panSpeed * 0.01f);
                transform.Translate(move, Space.World);
                dragOrigin = Input.mousePosition;
                ClampPosition();
            }

            if (!Input.GetMouseButton(2))
                isDragging = false;

            // Scroll zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                Vector3 position = transform.position;
                position.y -= scroll * zoomSpeed * 10f;
                position.y = Mathf.Clamp(position.y, minY, maxY);
                transform.position = position;
                ClampPosition();
            }

            // Edge scrolling
            if (!isDragging)
            {
                Vector3 move = Vector3.zero;
                Vector2 mousePos = Input.mousePosition;

                if (mousePos.x >= 0 && mousePos.x < Screen.width && mousePos.y >= 0 && mousePos.y < Screen.height)
                {
                    if (mousePos.x < panBorderThickness) move.x -= 1;
                    if (mousePos.x > Screen.width - panBorderThickness) move.x += 1;
                    if (mousePos.y < panBorderThickness) move.z -= 1;
                    if (mousePos.y > Screen.height - panBorderThickness) move.z += 1;
                }

                if (move != Vector3.zero)
                {
                    move *= panSpeed * Time.deltaTime;
                    transform.Translate(move, Space.World);
                    ClampPosition();
                }
            }

            // Right-click drag to orbit (in free mode)
            if (Input.GetMouseButton(1))
            {
                float rotX = Input.GetAxis("Mouse X") * rotationSpeed * Time.deltaTime;
                float rotY = Input.GetAxis("Mouse Y") * rotationSpeed * Time.deltaTime;
                transform.RotateAround(transform.position, Vector3.up, rotX);
                // Limit vertical look
                Vector3 euler = transform.eulerAngles;
                euler.x -= rotY;
                euler.x = Mathf.Clamp(euler.x, 0f, 85f);
                transform.eulerAngles = euler;
            }
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                    dragOrigin = touch.position;
                if (touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - (Vector2)dragOrigin;
                    Vector3 move = new Vector3(-delta.x * 0.005f, 0, -delta.y * 0.005f);
                    transform.Translate(move, Space.World);
                    dragOrigin = touch.position;
                    ClampPosition();
                }
            }

            if (Input.touchCount == 2)
            {
                Touch touch0 = Input.GetTouch(0);
                Touch touch1 = Input.GetTouch(1);
                float prevMag = (touch0.position - touch0.deltaPosition - (touch1.position - touch1.deltaPosition)).magnitude;
                float curMag = (touch0.position - touch1.position).magnitude;
                Vector3 pos = transform.position;
                pos.y += (curMag - prevMag) * 0.1f;
                pos.y = Mathf.Clamp(pos.y, minY, maxY);
                transform.position = pos;
            }
        }

        private void HandleKeyboardInput()
        {
            if (isFocusing) return;

            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.z += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.z -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1;

            if (move != Vector3.zero)
            {
                move *= panSpeed * Time.deltaTime;
                transform.Translate(move, Space.World);
                ClampPosition();
            }
        }

        private void ClampPosition()
        {
            var limits = _isFree ? freePanLimitX : panLimitX;
            var limitsZ = _isFree ? freePanLimitZ : panLimitZ;
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, limits.x, limits.y);
            pos.z = Mathf.Clamp(pos.z, limitsZ.x, limitsZ.y);
            transform.position = pos;
        }

        public void FocusOnPosition(Vector3 position, float duration = 0.5f)
        {
            StopCoroutine(nameof(SmoothMoveTo));
            StartCoroutine(SmoothMoveTo(position, duration));
        }

        private System.Collections.IEnumerator SmoothMoveTo(Vector3 target, float duration)
        {
            isFocusing = true;
            Vector3 start = transform.position;
            Vector3 end = target + (-transform.forward * 10f);
            end.y = transform.position.y;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                transform.position = Vector3.Lerp(start, end, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            transform.position = end;
            ClampPosition();
            isFocusing = false;
        }
    }
}
