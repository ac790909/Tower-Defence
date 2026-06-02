using UnityEngine;
using UnityEngine.EventSystems;

namespace TowerDefense.Input
{
    public static class InputService
    {
        /// <summary>Returns true if the pointer is currently over a UI element.</summary>
        public static bool IsPointerOverUI()
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>Returns true if the pointer is over a UI element, accounting for touch.</summary>
        public static bool IsPointerOverUI(int touchFingerId = -1)
        {
            if (EventSystem.current == null) return false;
            if (touchFingerId >= 0)
                return EventSystem.current.IsPointerOverGameObject(touchFingerId);
            return EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>Gets the current active pointer position (mouse or primary touch).</summary>
        public static Vector2 GetPointerPosition()
        {
            if (Input.touchCount > 0)
                return Input.GetTouch(0).position;
            return Input.mousePosition;
        }

        /// <summary>Returns true if the primary pointer was pressed this frame.</summary>
        public static bool GetPointerDown()
        {
            if (Input.touchCount > 0)
                return Input.GetTouch(0).phase == TouchPhase.Began;
            return Input.GetMouseButtonDown(0);
        }

        /// <summary>Returns true if the primary pointer was released this frame.</summary>
        public static bool GetPointerUp()
        {
            if (Input.touchCount > 0)
                return Input.GetTouch(0).phase == TouchPhase.Ended;
            return Input.GetMouseButtonUp(0);
        }

        /// <summary>Returns true if the primary pointer is held down.</summary>
        public static bool GetPointer()
        {
            if (Input.touchCount > 0)
                return Input.GetTouch(0).phase == TouchPhase.Moved || Input.GetTouch(0).phase == TouchPhase.Stationary;
            return Input.GetMouseButton(0);
        }
    }
}
