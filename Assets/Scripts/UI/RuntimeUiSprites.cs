using TMPro;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(menuName = "CrazyBall/Runtime UI Sprites")]
public class RuntimeUiSprites : ScriptableObject
{
    public Sprite panel;
    public Sprite yesButton;
    public Sprite noButton;
    public Sprite loadingBarBackground;
    public Sprite loadingBarFill;
    public Sprite loadingBall;
    public TMP_FontAsset font;

    public static RuntimeUiSprites Load()
    {
        return Resources.Load<RuntimeUiSprites>("UI/RuntimeUiSprites");
    }
}

public static class RuntimeUi
{
    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var canvas = new GameObject(name).AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2778f, 1284f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        Object.DontDestroyOnLoad(canvas.gameObject);
        return canvas;
    }

    public static RectTransform CreateRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    public static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position, float slicedScale)
    {
        var rect = CreateRect(name, parent, size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = slicedScale;
        image.raycastTarget = false;
        return image;
    }

    public static Image CreateDim(Transform parent, Color color)
    {
        var go = new GameObject("Dim", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    public static TMP_Text CreateText(string name, Transform parent, string text, float fontSize, Vector2 size, Vector2 position, TMP_FontAsset font)
    {
        var rect = CreateRect(name, parent, size, position);
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMax = fontSize;
        tmp.fontSizeMin = fontSize * 0.35f;
        tmp.enableWordWrapping = true;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.margin = Vector4.zero;
        tmp.raycastTarget = false;
        return tmp;
    }
}
