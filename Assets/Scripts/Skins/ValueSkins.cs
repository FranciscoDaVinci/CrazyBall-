using System;
using UnityEngine;

public class ValueSkins : MonoBehaviour
{
    public static int SelectSkinsN;
    public static int SelectSkinsS;
    public static int SelectSkinsB;

    public static event Action Changed;

    [SerializeField] MaterialManager mManager;
    public int skinValue;
    public static int buyed;
    public GameObject Reward;
    public GameObject Obtained;
    public GameObject[] NotObtained;
    public int kind;
    public int index;

    int _baseSkinValue;
    bool _owned;
    bool _initialized;

    public bool IsOwned
    {
        get
        {
            EnsureInit();
            return _owned;
        }
    }

    public bool IsEquipped
    {
        get
        {
            switch (kind)
            {
                case 0: return MaterialManager.SelectSkinsN == index;
                case 1: return MaterialManager.SelectSkinsS == index;
                default: return MaterialManager.SelectSkinsB == index;
            }
        }
    }

    static string OwnedKey(int kind, int index)
    {
        return "SkinOwned_" + kind + "_" + index;
    }

    public static void ClearOwned()
    {
        for (int k = 0; k < 3; k++)
        {
            for (int i = 0; i < 10; i++)
            {
                PlayerPrefs.DeleteKey(OwnedKey(k, i));
            }
        }
    }

    void Awake()
    {
        EnsureInit();
    }

    void EnsureInit()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _baseSkinValue = skinValue;
        _owned = skinValue <= 0;

        if (!_owned && PlayerPrefs.GetInt(OwnedKey(kind, index), 0) == 1)
        {
            _owned = true;
            skinValue = 0;
        }
    }

    void Start()
    {
        if (RemoteConfigManager.IsReady)
        {
            ApplyRemoteSettings(RemoteConfigManager.SkinPriceMultiplier);
        }
        else
        {
            RemoteConfigManager.ConfigApplied += OnRemoteConfigApplied;
        }
    }

    void OnDestroy()
    {
        RemoteConfigManager.ConfigApplied -= OnRemoteConfigApplied;
    }

    void OnRemoteConfigApplied()
    {
        if (RemoteConfigManager.IsReady)
        {
            ApplyRemoteSettings(RemoteConfigManager.SkinPriceMultiplier);
        }
    }

    public void ApplyRemoteSettings(float priceMultiplier)
    {
        EnsureInit();

        if (_owned || buyed == 1 || _baseSkinValue <= 0)
        {
            return;
        }

        skinValue = Mathf.Max(1, Mathf.RoundToInt(_baseSkinValue * priceMultiplier));
    }

    public void SkinNormal(int value)
    {
        if (IsOwned)
        {
            mManager.SkinSelectorNormal(value);
            NotifyChanged();
            return;
        }

        if (skinValue > AddsRewarded.Money)
        {
            Reward.SetActive(true);
            Debug.Log("No tiene el dinero suficiente como para comprar esta Skin");
            return;
        }

        ConfirmationManager.Show(
            "¿Comprar esta skin por " + skinValue + " monedas?",
            () => CompleteSkinNormal(value));
    }

    public void SkinSpike(int value)
    {
        if (IsOwned)
        {
            mManager.SkinSelectorSpike(value);
            NotifyChanged();
            return;
        }

        if (skinValue > AddsRewarded.Money)
        {
            Reward.SetActive(true);
            Debug.Log("No tiene el dinero suficiente como para comprar esta Skin");
            return;
        }

        ConfirmationManager.Show(
            "¿Comprar esta skin por " + skinValue + " monedas?",
            () => CompleteSkinSpike(value));
    }

    public void SkinBounce(int value)
    {
        if (IsOwned)
        {
            mManager.SkinSelectorBounce(value);
            NotifyChanged();
            return;
        }

        if (skinValue > AddsRewarded.Money)
        {
            Reward.SetActive(true);
            Debug.Log("No tiene el dinero suficiente como para comprar esta Skin");
            return;
        }

        ConfirmationManager.Show(
            "¿Comprar esta skin por " + skinValue + " monedas?",
            () => CompleteSkinBounce(value));
    }

    void CompleteSkinNormal(int value)
    {
        mManager.SkinSelectorNormal(value);
        FinishPurchase();
    }

    void CompleteSkinSpike(int value)
    {
        mManager.SkinSelectorSpike(value);
        FinishPurchase();
    }

    void CompleteSkinBounce(int value)
    {
        mManager.SkinSelectorBounce(value);
        FinishPurchase();
    }

    void FinishPurchase()
    {
        AddsRewarded.Money -= skinValue;
        skinValue = 0;
        _owned = true;
        buyed = 1;
        PlayerPrefs.SetInt(OwnedKey(kind, index), 1);
        GameProgress.SaveNow();

        if (Obtained != null)
        {
            Obtained.SetActive(true);
        }

        for (int i = 0; i < NotObtained.Length; i++)
        {
            NotObtained[i].SetActive(false);
        }

        NotifyChanged();
    }

    static void NotifyChanged()
    {
        if (Changed != null)
        {
            Changed();
        }
    }
}
