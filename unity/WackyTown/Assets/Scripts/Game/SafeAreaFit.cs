using UnityEngine;

namespace WackyTown.Game
{
    // Fits its rectangle to the screen's safe area, clear of a phone's notch, camera hole and rounded corners, and fits it again when the
    // screen turns or the window changes size. On a desktop the safe area is the whole window.
    public sealed class SafeAreaFit : MonoBehaviour
    {
        Rect fitted;
        int width, height;

        void OnEnable()
        {
            width = 0;
            Fit();
        }

        void Update()
        {
            Fit();
        }

        void Fit()
        {
            Rect safe = Screen.safeArea;
            if (safe == fitted && Screen.width == width && Screen.height == height) return;
            fitted = safe;
            width = Screen.width;
            height = Screen.height;
            if (width <= 0 || height <= 0) return;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
            rect.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
