using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RewardToast : MonoBehaviour
{
    const float Duration = 2.4f;
    const float FadeIn = 0.18f;
    const float FadeOut = 0.45f;
    const float RiseDistance = 70f;
    const float TopY = 515f;
    const float MenuOffsetX = 300f;
    const float MinWidth = 520f;
    const float MaxWidth = 1100f;
    const float BottomY = -535f;

    static RewardToast _instance;

    Canvas _canvas;
    RectTransform _pill;
    CanvasGroup _group;
    TMP_Text _label;
    Coroutine _routine;
    float _baseX;
    float _baseY;
    float _direction;

    public static void Show(string message)
    {
        EnsureInstance();
        _instance.Play(message);
    }

    static void EnsureInstance()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject("RewardToast");
        _instance = go.AddComponent<RewardToast>();
        DontDestroyOnLoad(go);
        _instance.CreateUI();
    }

    void CreateUI()
    {
        var skin = RuntimeUiSprites.Load();
        var font = skin != null ? skin.font : null;

        _canvas = RuntimeUi.CreateCanvas("RewardToastCanvas", 1100);
        _canvas.GetComponent<GraphicRaycaster>().enabled = false;

        var pill = RuntimeUi.CreateImage("Pill", _canvas.transform, skin != null ? skin.yesButton : null, new Vector2(1100f, 150f), Vector2.zero, 1f);
        if (pill.sprite == null)
        {
            pill.color = new Color(0.15f, 0.55f, 0.25f, 0.95f);
        }

        _pill = pill.rectTransform;
        _group = pill.gameObject.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;

        _label = RuntimeUi.CreateText("Label", pill.transform, "", 72f, new Vector2(1010f, 120f), Vector2.zero, font);

        _canvas.gameObject.SetActive(false);
    }

    void Play(string message)
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
        }

        var inLevel = LevelEntry.IsLevel(SceneManager.GetActiveScene().name);
        _baseX = inLevel ? 0f : MenuOffsetX;
        _baseY = inLevel ? BottomY : TopY;
        _direction = inLevel ? 1f : -1f;
        _label.text = message;
        var width = Mathf.Clamp(_label.GetPreferredValues(message).x + 150f, MinWidth, MaxWidth);
        _pill.sizeDelta = new Vector2(width, _pill.sizeDelta.y);
        ((RectTransform)_label.transform).sizeDelta = new Vector2(width - 90f, 120f);
        _canvas.gameObject.SetActive(true);
        _routine = StartCoroutine(Animate());
    }

    IEnumerator Animate()
    {
        var time = 0f;

        while (time < Duration)
        {
            time += Time.unscaledDeltaTime;

            var alpha = Mathf.Clamp01(time / FadeIn);
            if (time > Duration - FadeOut)
            {
                alpha = Mathf.Clamp01((Duration - time) / FadeOut);
            }

            var pop = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01(time / FadeIn) * Mathf.PI);
            _group.alpha = alpha;
            _pill.localScale = new Vector3(pop, pop, 1f);
            _pill.anchoredPosition = new Vector2(_baseX, _baseY + _direction * RiseDistance * Mathf.Clamp01(time / Duration));
            yield return null;
        }

        _canvas.gameObject.SetActive(false);
        _routine = null;
    }
}
