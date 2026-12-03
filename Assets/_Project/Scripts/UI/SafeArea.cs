using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Shrinks this RectTransform to the phone's safe area, so the score and
    /// buttons never sit under a notch or rounded corner. Re-applies only when
    /// the screen actually changes, not every frame.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        RectTransform rect;
        Rect lastSafeArea;
        Vector2Int lastScreenSize;

        void Awake()
        {
            rect = GetComponent<RectTransform>();
            Apply();
        }

        void OnRectTransformDimensionsChange()
        {
            if (rect != null) Apply();
        }

        void Apply()
        {
            Rect safe = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (safe == lastSafeArea && screenSize == lastScreenSize) return;
            if (screenSize.x <= 0 || screenSize.y <= 0) return;

            lastSafeArea = safe;
            lastScreenSize = screenSize;

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= screenSize.x;
            min.y /= screenSize.y;
            max.x /= screenSize.x;
            max.y /= screenSize.y;

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
