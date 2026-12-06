using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StaminaBadge : MonoBehaviour
{
    static readonly Vector2 Size = new Vector2(560f, 124f);
    static readonly Vector2 CoinSize = new Vector2(400f, 124f);
    static readonly Vector2 Margin = new Vector2(40f, -40f);
    const float Gap = 20f;

    static StaminaBadge _instance;

    Canvas _canvas;
    GameObject _shop;
    TMP_Text _label;
    TMP_Text _coinLabel;
    int _shownMoney = int.MinValue;
    int _shownLife = int.MinValue;
    int _shownMax = int.MinValue;
    int _shownSeconds = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu" || scene.name == "LevelSelector")
        {
            EnsureInstance();
            _instance._shownLife = int.MinValue;
            _instance._shownMoney = int.MinValue;
            _instance._shop = FindShop(scene);
            _instance._canvas.enabled = true;
            _instance._canvas.gameObject.SetActive(true);
        }
        else if (_instance != null)
        {
            _instance._canvas.gameObject.SetActive(false);
        }
    }

    static GameObject FindShop(Scene scene)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == "Shop" && t.gameObject.scene == scene)
            {
                return t.gameObject;
            }
        }

        return null;
    }

    static void EnsureInstance()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject("StaminaBadge");
        _instance = go.AddComponent<StaminaBadge>();
        DontDestroyOnLoad(go);
        _instance.CreateUI();
    }

    void CreateUI()
    {
        var skin = RuntimeUiSprites.Load();
        var font = skin != null ? skin.font : null;

        _canvas = RuntimeUi.CreateCanvas("StaminaBadgeCanvas", 50);
        _canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>().enabled = false;

        var pill = RuntimeUi.CreateImage("Pill", _canvas.transform, skin != null ? skin.yesButton : null, Size, Vector2.zero, 1f);
        if (pill.sprite == null)
        {
            pill.color = new Color(0.15f, 0.55f, 0.25f, 0.95f);
        }

        var rect = pill.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = Margin;

        _label = RuntimeUi.CreateText("Label", pill.transform, "", 60f, new Vector2(Size.x - 70f, Size.y - 30f), Vector2.zero, font);

        var coinPill = RuntimeUi.CreateImage("CoinPill", _canvas.transform, skin != null ? skin.panel : null, CoinSize, Vector2.zero, 1f);
        if (coinPill.sprite == null)
        {
            coinPill.color = new Color(0.12f, 0.17f, 0.35f, 0.95f);
        }

        var coinRect = coinPill.rectTransform;
        coinRect.anchorMin = new Vector2(0f, 1f);
        coinRect.anchorMax = new Vector2(0f, 1f);
        coinRect.pivot = new Vector2(0f, 1f);
        coinRect.anchoredPosition = new Vector2(Margin.x + Size.x + Gap, Margin.y);

        _coinLabel = RuntimeUi.CreateText("CoinLabel", coinPill.transform, "", 60f, new Vector2(CoinSize.x - 70f, CoinSize.y - 30f), Vector2.zero, font);

        _canvas.gameObject.AddComponent<SafeAreaFitter>();
        _canvas.gameObject.SetActive(false);
    }

    void Update()
    {
        if (_canvas == null || !_canvas.gameObject.activeSelf)
        {
            return;
        }

        LifePlayer.CatchUp();

        var shopOpen = _shop != null && _shop.activeInHierarchy;
        if (_canvas.enabled == shopOpen)
        {
            _canvas.enabled = !shopOpen;
        }

        if (AddsRewarded.Money != _shownMoney)
        {
            _shownMoney = AddsRewarded.Money;
            _coinLabel.text = "Monedas " + AddsRewarded.Money;
        }

        var seconds = Mathf.CeilToInt(LifePlayer.SecondsToNext());
        if (LifePlayer.Lifes == _shownLife && LifePlayer.maxLife == _shownMax && seconds == _shownSeconds)
        {
            return;
        }

        _shownLife = LifePlayer.Lifes;
        _shownMax = LifePlayer.maxLife;
        _shownSeconds = seconds;

        var text = "Stamina " + LifePlayer.Lifes + "/" + LifePlayer.maxLife;
        if (LifePlayer.Lifes < LifePlayer.maxLife)
        {
            text += "  " + LevelEntry.FormatTime(seconds);
        }

        _label.text = text;
    }
}
