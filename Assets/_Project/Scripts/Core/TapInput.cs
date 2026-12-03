using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StackReplica
{
    /// <summary>
    /// Turns raw input into two game events: Tapped and BackPressed.
    /// Works with both the new Input System and the old Input Manager.
    /// Taps that land on a UI button (e.g. Pause) are ignored, so they never drop a block.
    /// Space bar also taps, for testing on PC.
    /// </summary>
    public class TapInput : MonoBehaviour
    {
        public event Action Tapped;
        public event Action BackPressed;

        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        PointerEventData pointerData;

        void Update()
        {
            if (BackWasPressed()) BackPressed?.Invoke();

            if (TryGetTap(out Vector2 screenPos, out bool fromPointer))
            {
                if (fromPointer && IsOverUI(screenPos)) return;
                Tapped?.Invoke();
            }
        }

        static bool BackWasPressed()
        {
#if ENABLE_INPUT_SYSTEM
            // On Android the Input System reports the back button as Escape.
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        static bool TryGetTap(out Vector2 screenPos, out bool fromPointer)
        {
            screenPos = default;
            fromPointer = false;
#if ENABLE_INPUT_SYSTEM
            Pointer pointer = Pointer.current; // touch screen on phones, mouse on PC
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                screenPos = pointer.position.ReadValue();
                fromPointer = true;
                return true;
            }
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            // Touches also arrive as mouse button 0 (Input.simulateMouseWithTouches is on by default).
            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                fromPointer = true;
                return true;
            }
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        bool IsOverUI(Vector2 screenPos)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            if (pointerData == null) pointerData = new PointerEventData(eventSystem);
            pointerData.position = screenPos;

            uiHits.Clear();
            eventSystem.RaycastAll(pointerData, uiHits);
            return uiHits.Count > 0;
        }
    }
}
