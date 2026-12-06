using UnityEngine;

public static class GameProgress
{
    static bool _loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoLoad()
    {
        LoadOnce();
    }

    public static void LoadOnce()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        SavePPrefs.ReadAll(false);
    }

    public static void SaveNow()
    {
        LoadOnce();
        SavePPrefs.WriteAll(new SaveData(), false);
        PlayerPrefs.Save();
    }
}
