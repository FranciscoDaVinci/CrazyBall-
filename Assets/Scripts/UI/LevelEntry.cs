using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LevelEntry
{
    public const int Cost = 1;

    public static bool IsLevel(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("Level ", StringComparison.Ordinal);
    }

    public static string NameOf(int buildIndex)
    {
        var path = SceneUtility.GetScenePathByBuildIndex(buildIndex);
        return string.IsNullOrEmpty(path) ? string.Empty : System.IO.Path.GetFileNameWithoutExtension(path);
    }

    public static void Request(string sceneName, Action proceed)
    {
        if (!IsLevel(sceneName))
        {
            proceed();
            return;
        }

        if (LifePlayer.TrySpend(Cost))
        {
            GameProgress.SaveNow();
            proceed();
            return;
        }

        ShowNoStamina();
    }

    public static string FormatTime(int seconds)
    {
        seconds = Mathf.Max(0, seconds);
        return (seconds / 60) + ":" + (seconds % 60).ToString("00");
    }

    static void ShowNoStamina()
    {
        var wait = Mathf.CeilToInt(LifePlayer.SecondsToNext());
        ConfirmationManager.Show(
            "Sin stamina. La próxima vida llega en " + FormatTime(wait) + ". ¿Ver un anuncio para recuperar?",
            WatchAd);
    }

    static void WatchAd()
    {
        if (!AdsManager.ShowRewardedForStamina())
        {
            RewardToast.Show("Anuncio no disponible");
        }
    }
}
