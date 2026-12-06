using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoadManager : MonoBehaviour
{
    const float FillSpeed = 1.4f;
    const float BarWidth = 1240f;
    const float BarHeight = 96f;
    const float BarPaddingX = 26f;
    const float BarPaddingY = 14f;
    const float BallSize = 150f;

    static SceneLoadManager _instance;

    Canvas _canvas;
    RectTransform _fill;
    RectTransform _ball;
    Image _fillImage;
    TMP_Text _title;
    TMP_Text _percent;
    bool _isLoading;
    float _shown;
    float _dotTimer;
    int _lastDots;

    public static bool IsLoading
    {
        get { return _instance != null && _instance._isLoading; }
    }

    public static void LoadScene(string sceneName)
    {
        if (IsLoading)
        {
            return;
        }

        LevelEntry.Request(sceneName, () =>
        {
            EnsureInstance();
            _instance.StartLoad(() => SceneManager.LoadSceneAsync(sceneName));
        });
    }

    public static void LoadScene(int buildIndex)
    {
        if (IsLoading)
        {
            return;
        }

        LevelEntry.Request(LevelEntry.NameOf(buildIndex), () =>
        {
            EnsureInstance();
            _instance.StartLoad(() => SceneManager.LoadSceneAsync(buildIndex));
        });
    }

    static void EnsureInstance()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject("SceneLoadManager");
        _instance = go.AddComponent<SceneLoadManager>();
        DontDestroyOnLoad(go);
        _instance.CreateLoadingUI();
    }

    void CreateLoadingUI()
    {
        var skin = RuntimeUiSprites.Load();
        var font = skin != null ? skin.font : null;

        _canvas = RuntimeUi.CreateCanvas("LoadingCanvas", 999);

        var dim = RuntimeUi.CreateDim(_canvas.transform, new Color(0.03f, 0.05f, 0.12f, 0.94f));
        dim.raycastTarget = true;

        var panel = RuntimeUi.CreateImage("LoadingPanel", _canvas.transform, skin != null ? skin.panel : null, new Vector2(1600f, 580f), Vector2.zero, 0.8f);
        if (panel.sprite == null)
        {
            panel.color = new Color(0.12f, 0.12f, 0.12f, 0.95f);
        }

        _title = RuntimeUi.CreateText("LoadingLabel", panel.transform, "Cargando", 140f, new Vector2(1300f, 190f), new Vector2(0f, 150f), font);

        var track = RuntimeUi.CreateImage("ProgressBar", panel.transform, skin != null ? skin.loadingBarBackground : null, new Vector2(BarWidth, BarHeight), new Vector2(0f, -70f), 1f);
        if (track.sprite == null)
        {
            track.color = new Color(1f, 1f, 1f, 0.2f);
        }

        _fillImage = RuntimeUi.CreateImage("Fill", track.transform, skin != null ? skin.loadingBarFill : null, Vector2.zero, Vector2.zero, 1f);
        if (_fillImage.sprite == null)
        {
            _fillImage.color = new Color(0.2f, 0.75f, 1f, 1f);
        }
        _fill = _fillImage.rectTransform;
        _fill.anchorMin = Vector2.zero;
        _fill.anchorMax = Vector2.zero;
        _fill.pivot = new Vector2(0f, 0f);

        if (skin != null && skin.loadingBall != null)
        {
            var ball = RuntimeUi.CreateImage("Ball", track.transform, skin.loadingBall, new Vector2(BallSize, BallSize), Vector2.zero, 1f);
            ball.type = Image.Type.Simple;
            ball.preserveAspect = true;
            _ball = ball.rectTransform;
        }

        _percent = RuntimeUi.CreateText("ProgressText", panel.transform, "0%", 64f, new Vector2(600f, 90f), new Vector2(0f, -195f), font);

        _canvas.gameObject.SetActive(false);
        ApplyProgress(0f);
    }

    void StartLoad(Func<AsyncOperation> start)
    {
        if (_isLoading)
        {
            return;
        }

        Time.timeScale = 1f;
        StartCoroutine(LoadRoutine(start));
    }

    IEnumerator LoadRoutine(Func<AsyncOperation> start)
    {
        _isLoading = true;
        _shown = 0f;
        _dotTimer = 0f;
        _lastDots = -1;
        ApplyProgress(0f);
        _canvas.gameObject.SetActive(true);
        yield return null;

        var asyncLoad = start();
        asyncLoad.allowSceneActivation = false;

        while (asyncLoad.progress < 0.9f || _shown < 1f)
        {
            var target = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            _shown = Mathf.MoveTowards(_shown, target, FillSpeed * Time.unscaledDeltaTime);
            ApplyProgress(_shown);
            yield return null;
        }

        yield return null;
        asyncLoad.allowSceneActivation = true;

        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        _canvas.gameObject.SetActive(false);
        _isLoading = false;
        UpdateAdsForLoadedScene();
    }

    void Update()
    {
        if (!_isLoading)
        {
            return;
        }

        _dotTimer += Time.unscaledDeltaTime;
        var dots = (int)(_dotTimer / 0.35f) % 4;
        if (dots != _lastDots)
        {
            _lastDots = dots;
            _title.text = "Cargando" + new string('.', dots) + "<alpha=#00>" + new string('.', 3 - dots);
        }
    }

    void ApplyProgress(float value)
    {
        var progress = Mathf.Clamp01(value);
        var span = BarWidth - 2f * BarPaddingX;
        _fill.offsetMin = new Vector2(BarPaddingX, BarPaddingY);
        _fill.offsetMax = new Vector2(BarPaddingX + span * progress, BarHeight - BarPaddingY);
        _fillImage.enabled = progress > 0.015f;

        if (_ball != null)
        {
            _ball.anchorMin = Vector2.zero;
            _ball.anchorMax = Vector2.zero;
            _ball.anchoredPosition = new Vector2(BarPaddingX + span * progress, BarHeight * 0.5f);
            _ball.localRotation = Quaternion.Euler(0f, 0f, -progress * 1080f);
        }

        _percent.text = Mathf.RoundToInt(progress * 100f) + "%";
    }

    void UpdateAdsForLoadedScene()
    {
        if (AdsManager.instance != null)
        {
            AdsManager.instance.UpdateBannerForScene(SceneManager.GetActiveScene().name);
        }
    }
}
