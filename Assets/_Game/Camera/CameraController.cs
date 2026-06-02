using UnityEngine;

namespace TowerDefense.Camera
{
    public class CameraController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float panSpeed = 20f;
        [SerializeField] private float panBorderThickness = 20f;
        [SerializeField] private Vector2 panLimitX = new Vector2(-20f, 20f);
        [SerializeField] private Vector2 panLimitZ = new Vector2(-20f, 20f);

        [Header("Zoom")]
        [SerializeField] private float zoomSpeed = 5f;
        [SerializeField] private float minY = 5f;
        [SerializeField] private float maxY = 30f;

        [Header("Rotation")]
        [SerializeField] private float rotationSpeed = 100f;
        [SerializeField] private bool allowRotation = true;

        [Header("Edge Scrolling")]
        [SerializeField] private bool edgeScrolling = true;

        [Header("Touch/Mobile")]
        [SerializeField] private float touchDragSpeed = 0.5f;
        [SerializeField] private float pinchZoomSpeed = 0.1f;

        private UnityEngine.Camera cam;
        private Vector3 dragOrigin;
        private bool isDragging = false;

        private void Start()
        {
            cam = GetComponent<UnityEngine.Camera>();
            if (cam == null)
                cam = UnityEngine.Camera.main;
        }

        private void Update()
        {
            HandleMouseInput();
            HandleTouchInput();
            HandleKeyboardInput();
        }

        private void HandleMouseInput()
        {
            // Pan with middle mouse or right-click drag
            if (Input.GetMouseButtonDown(2) || Input.GetMouseButtonDown(1))
            {
                dragOrigin = Input.mousePosition;
                isDragging = true;
            }

            if (isDragging && (Input.GetMouseButton(2) || Input.GetMouseButton(1)))
            {
                Vector3 delta = Input.mousePosition - dragOrigin;
                Vector3 move = new Vector3(-delta.x * panSpeed * 0.01f, 0, -delta.y * panSpeed * 0.01f);
                transform.Translate(move, Space.World);
                dragOrigin = Input.mousePosition;
                ClampPosition();
            }

            if (!Input.GetMouseButton(2) && !Input.GetMouseButton(1))
                isDragging = false;

            // Scroll wheel zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                Vector3 position = transform.position;
                position.y -= scroll * zoomSpeed * 10f;
                position.y = Mathf.Clamp(position.y, minY, maxY);
                transform.position = position;
            }

            // Edge scrolling
            if (edgeScrolling)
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
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    dragOrigin = touch.position;
                }
                if (touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - (Vector2)dragOrigin;
                    Vector3 move = new Vector3(-delta.x * touchDragSpeed * 0.01f, 0, -delta.y * touchDragSpeed * 0.01f);
                    transform.Translate(move, Space.World);
                    dragOrigin = touch.position;
                    ClampPosition();
                }
            }

            if (Input.touchCount == 2)
            {
                Touch touch0 = Input.GetTouch(0);
                Touch touch1 = Input.GetTouch(1);

                float prevMagnitude = (touch0.position - touch0.deltaPosition - (touch1.position - touch1.deltaPosition)).magnitude;
                float currentMagnitude = (touch0.position - touch1.position).magnitude;
                float difference = prevMagnitude - currentMagnitude;

                Vector3 position = transform.position;
                position.y += difference * pinchZoomSpeed;
                position.y = Mathf.Clamp(position.y, minY, maxY);
                transform.position = position;
            }
        }

        private void HandleKeyboardInput()
        {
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

            if (allowRotation && Input.GetKey(KeyCode.Q))
                transform.RotateAround(transform.position, Vector3.up, -rotationSpeed * Time.deltaTime);
            if (allowRotation && Input.GetKey(KeyCode.E))
                transform.RotateAround(transform.position, Vector3.up, rotationSpeed * Time.deltaTime);
        }

        private void ClampPosition()
        {
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, panLimitX.x, panLimitX.y);
            pos.z = Mathf.Clamp(pos.z, panLimitZ.x, panLimitZ.y);
            transform.position = pos;
        }

        public void FocusOnPosition(Vector3 position, float duration = 0.5f)
        {
            StartCoroutine(SmoothMoveTo(position, duration));
        }

        private System.Collections.IEnumerator SmoothMoveTo(Vector3 target, float duration)
        {
            Vector3 start = transform.position;
            Vector3 end = new Vector3(target.x, transform.position.y, target.z - 10f);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                transform.position = Vector3.Lerp(start, end, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            transform.position = end;
        }
    }
}
