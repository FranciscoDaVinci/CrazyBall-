using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Advertisements;

public class AddsRewarded : MonoBehaviour, IUnityAdsLoadListener, IUnityAdsShowListener
{
    public static int Money;
    [SerializeField] int RewardType;
    const int CoinsCompleted = 1;
    const int CoinsSkipped = 0;
    const int LivesCompleted = 5;
    const int LivesSkipped = 1;

    int _pendingType;
    Action<bool> _onFinished;

    public static void AddMoney(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Money += amount;
        GameProgress.SaveNow();
    }

    public void StartLoadRewarded()
    {
        if (!Advertisement.isInitialized)
        {
            return;
        }
        Advertisement.Load(AdsManager.rewardedAndroid, this);
    }

    public void ShowRewarded()
    {
        Advertisement.Show(AdsManager.rewardedAndroid, this);
    }

    public void ShowRewardedFor(int rewardType, Action<bool> onFinished = null)
    {
        _pendingType = rewardType;
        _onFinished = onFinished;
        ShowRewarded();
    }

    void IUnityAdsLoadListener.OnUnityAdsAdLoaded(string placementId)
    {

    }

    void IUnityAdsLoadListener.OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
    {
        Debug.Log("Rewarded no cargado: " + message);
    }



    void IUnityAdsShowListener.OnUnityAdsShowClick(string placementId)
    {

    }

    void IUnityAdsShowListener.OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState showCompletionState)
    {
        var type = _pendingType != 0 ? _pendingType : RewardType;
        var onFinished = _onFinished;
        _pendingType = 0;
        _onFinished = null;

        switch (showCompletionState)
        {
            case UnityAdsShowCompletionState.SKIPPED:
                Debug.Log("Recompensa Skpieada");
                Grant(type, false);
                break;
            case UnityAdsShowCompletionState.COMPLETED:
                Debug.Log("Recompensa Completada");
                Grant(type, true);
                break;
            case UnityAdsShowCompletionState.UNKNOWN:
                Debug.Log("Recompensa Error");
                RewardToast.Show("No se pudo completar el anuncio");
                break;
        }
        StartLoadRewarded();

        if (onFinished != null)
        {
            onFinished(showCompletionState != UnityAdsShowCompletionState.UNKNOWN);
        }
    }

    public void Grant(int type, bool completed)
    {
        if (type == 1)
        {
            var coins = completed ? CoinsCompleted : CoinsSkipped;
            AddMoney(coins);

            if (coins > 0)
            {
                RewardToast.Show(Message(completed, "+" + coins + (coins == 1 ? " moneda" : " monedas")));
            }
            else
            {
                RewardToast.Show("Anuncio salteado: sin recompensa");
            }
        }
        else if (type == 2)
        {
            var lives = completed ? LivesCompleted : LivesSkipped;
            var gained = LifePlayer.AddLives(lives);
            GameProgress.SaveNow();

            if (gained > 0)
            {
                RewardToast.Show(Message(completed, "+" + gained + (gained == 1 ? " vida" : " vidas")));
            }
            else
            {
                RewardToast.Show("Ya tenés la stamina completa");
            }
        }
    }

    static string Message(bool completed, string reward)
    {
        return completed ? reward : "Anuncio salteado: " + reward;
    }

    void IUnityAdsShowListener.OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
    {
        Debug.Log("Rewarded error: " + message);
        var onFinished = _onFinished;
        _pendingType = 0;
        _onFinished = null;
        RewardToast.Show("Anuncio no disponible, probá de nuevo");
        StartLoadRewarded();

        if (onFinished != null)
        {
            onFinished(false);
        }
    }

    void IUnityAdsShowListener.OnUnityAdsShowStart(string placementId)
    {

    }

}
