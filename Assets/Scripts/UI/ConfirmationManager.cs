using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ConfirmationManager : MonoBehaviour
{
    static ConfirmationManager _instance;

    Canvas _canvas;
    TMP_Text _messageText;
    Action _onConfirm;
    Action _onCancel;

    public static void Show(string message, Action onConfirm, Action onCancel = null)
    {
        EnsureInstance();
        _instance.Open(message, onConfirm, onCancel);
    }

    static void EnsureInstance()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject("ConfirmationManager");
        _instance = go.AddComponent<ConfirmationManager>();
        DontDestroyOnLoad(go);
        _instance.CreateUI();
    }

    void CreateUI()
    {
        var skin = RuntimeUiSprites.Load();
        var font = skin != null ? skin.font : null;

        _canvas = RuntimeUi.CreateCanvas("ConfirmationCanvas", 1000);

        var dim = RuntimeUi.CreateDim(_canvas.transform, new Color(0f, 0f, 0f, 0.75f));
        dim.raycastTarget = true;

        var panel = RuntimeUi.CreateImage("Panel", _canvas.transform, skin != null ? skin.panel : null, new Vector2(1500f, 720f), Vector2.zero, 0.8f);
        if (panel.sprite == null)
        {
            panel.color = new Color(0.12f, 0.12f, 0.12f, 0.95f);
        }

        _messageText = RuntimeUi.CreateText("Message", panel.transform, "", 96f, new Vector2(1260f, 340f), new Vector2(0f, 110f), font);

        CreateButton("SiButton", panel.transform, "Sí", skin != null ? skin.yesButton : null, new Vector2(-330f, -215f), font, Confirm);
        CreateButton("NoButton", panel.transform, "No", skin != null ? skin.noButton : null, new Vector2(330f, -215f), font, Cancel);

        _canvas.gameObject.SetActive(false);
    }

    void Open(string message, Action onConfirm, Action onCancel)
    {
        _messageText.text = message;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _canvas.gameObject.SetActive(true);
    }

    void Confirm()
    {
        _canvas.gameObject.SetActive(false);
        _onConfirm?.Invoke();
        ClearCallbacks();
    }

    void Cancel()
    {
        _canvas.gameObject.SetActive(false);
        _onCancel?.Invoke();
        ClearCallbacks();
    }

    void ClearCallbacks()
    {
        _onConfirm = null;
        _onCancel = null;
    }

    static void CreateButton(string name, Transform parent, string label, Sprite sprite, Vector2 position, TMP_FontAsset font, UnityEngine.Events.UnityAction action)
    {
        var image = RuntimeUi.CreateImage(name, parent, sprite, new Vector2(560f, 180f), position, 1f);
        image.raycastTarget = true;
        if (sprite == null)
        {
            image.color = new Color(0.3f, 0.3f, 0.3f, 1f);
        }

        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = colors;
        button.onClick.AddListener(action);

        RuntimeUi.CreateText("Text", image.transform, label, 90f, new Vector2(488f, 164f), Vector2.zero, font);
    }
}
