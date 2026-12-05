using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class SafeAreaFitter : MonoBehaviour
{
    struct Entry
    {
        public RectTransform rect;
        public Vector2 offsetMin;
        public Vector2 offsetMax;
    }

    readonly List<Entry> _entries = new List<Entry>();
    Canvas _canvas;
    Rect _lastSafe;
    Vector2Int _lastScreen;
    float _lastScale;

    void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();
        if (_canvas != null) _canvas = _canvas.rootCanvas;
        for (int i = 0; i < transform.childCount; i++)
        {
            RectTransform rect = transform.GetChild(i) as RectTransform;
            if (rect == null || IsFullScreen(rect)) continue;
            _entries.Add(new Entry { rect = rect, offsetMin = rect.offsetMin, offsetMax = rect.offsetMax });
        }
    }

    void OnEnable()
    {
        _lastScale = -1f;
        Refresh();
    }

    void Update()
    {
        Refresh();
    }

    static bool IsFullScreen(RectTransform rect)
    {
        return rect.anchorMin.x < 0.01f && rect.anchorMin.y < 0.01f && rect.anchorMax.x > 0.99f && rect.anchorMax.y > 0.99f;
    }

    void Refresh()
    {
        if (_canvas == null) return;
        float scale = _canvas.scaleFactor;
        Rect safe = Screen.safeArea;
        Vector2Int screen = new Vector2Int(Screen.width, Screen.height);
        if (scale <= 0f || (safe == _lastSafe && screen == _lastScreen && Mathf.Approximately(scale, _lastScale))) return;
        _lastSafe = safe;
        _lastScreen = screen;
        _lastScale = scale;

        float left = safe.xMin / scale;
        float right = (screen.x - safe.xMax) / scale;
        float bottom = safe.yMin / scale;
        float top = (screen.y - safe.yMax) / scale;

        foreach (Entry entry in _entries)
        {
            if (entry.rect == null) continue;
            Vector2 min = entry.offsetMin;
            Vector2 max = entry.offsetMax;
            Vector2 anchor = entry.rect.anchorMin;
            bool stretchX = entry.rect.anchorMax.x - anchor.x > 0.99f;
            bool stretchY = entry.rect.anchorMax.y - anchor.y > 0.99f;

            if (stretchX)
            {
                min.x += left;
                max.x -= right;
            }
            else
            {
                float shift = Mathf.Lerp(left, -right, anchor.x);
                min.x += shift;
                max.x += shift;
            }

            if (stretchY)
            {
                min.y += bottom;
                max.y -= top;
            }
            else
            {
                float shift = Mathf.Lerp(bottom, -top, anchor.y);
                min.y += shift;
                max.y += shift;
            }

            entry.rect.offsetMin = min;
            entry.rect.offsetMax = max;
        }
    }
}
