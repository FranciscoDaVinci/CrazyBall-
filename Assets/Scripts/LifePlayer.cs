using System;
using System.Collections;
using UnityEngine;


public class LifePlayer : MonoBehaviour
{
    public const int DefaultMaxLife = 10;
    public const float DefaultRechargeSeconds = 30f;

    public static int Lifes;
    public static int maxLife;
    public static float RechargeSeconds = DefaultRechargeSeconds;
    public static DateTime next;
    public int maxLifeValue;
    public float rechargeTime;
    public TextValuesIU txtValue;
    Coroutine corrutine;

    public static void SyncConfig()
    {
        if (maxLife <= 0)
        {
            maxLife = DefaultMaxLife;
        }

        if (RechargeSeconds <= 0f)
        {
            RechargeSeconds = DefaultRechargeSeconds;
        }

        if (RemoteConfigManager.IsReady)
        {
            maxLife = Mathf.Max(1, RemoteConfigManager.MaxLives);
            if (RemoteConfigManager.LifeRechargeSeconds > 0f)
            {
                RechargeSeconds = RemoteConfigManager.LifeRechargeSeconds;
            }
        }

        if (Lifes > maxLife)
        {
            Lifes = maxLife;
        }
    }

    public static void CatchUp()
    {
        SyncConfig();

        var now = DateTime.Now;
        if (Lifes >= maxLife)
        {
            Lifes = maxLife;
            next = now;
            return;
        }

        var step = (double)RechargeSeconds;
        if (next > now)
        {
            var limit = now.AddSeconds(step);
            if (next > limit)
            {
                next = limit;
            }

            return;
        }

        var gained = 1d + Math.Floor((now - next).TotalSeconds / step);
        Lifes = (int)Math.Min((double)maxLife, Lifes + gained);
        next = Lifes >= maxLife ? now : next.AddSeconds(gained * step);
    }

    public static bool TrySpend(int amount)
    {
        CatchUp();

        if (Lifes < amount)
        {
            return false;
        }

        var wasFull = Lifes >= maxLife;
        Lifes -= amount;

        if (wasFull || next <= DateTime.Now)
        {
            next = DateTime.Now.AddSeconds(RechargeSeconds);
        }

        return true;
    }

    public static int AddLives(int amount)
    {
        SyncConfig();

        var before = Lifes;
        Lifes = Mathf.Min(maxLife, Lifes + amount);

        if (Lifes >= maxLife)
        {
            next = DateTime.Now;
        }

        return Lifes - before;
    }

    public static float SecondsToNext()
    {
        if (Lifes >= maxLife)
        {
            return 0f;
        }

        return Mathf.Max(0f, (float)(next - DateTime.Now).TotalSeconds);
    }

    public void Start()
    {
        if (RemoteConfigManager.IsReady)
        {
            ApplyRemoteSettings(RemoteConfigManager.MaxLives, RemoteConfigManager.LifeRechargeSeconds);
        }
        else
        {
            maxLife = maxLifeValue;
            if (rechargeTime > 0f)
            {
                RechargeSeconds = rechargeTime;
            }
            RemoteConfigManager.ConfigApplied += OnRemoteConfigApplied;
        }

        corrutine = StartCoroutine(UpdateLife());
        RefreshText();
    }

    void OnDestroy()
    {
        RemoteConfigManager.ConfigApplied -= OnRemoteConfigApplied;
    }

    void OnRemoteConfigApplied()
    {
        if (RemoteConfigManager.IsReady)
        {
            ApplyRemoteSettings(RemoteConfigManager.MaxLives, RemoteConfigManager.LifeRechargeSeconds);
        }
    }

    public void ApplyRemoteSettings(int maxLives, float rechargeSeconds = -1f)
    {
        maxLifeValue = maxLives;
        maxLife = maxLives;
        if (rechargeSeconds > 0f)
        {
            rechargeTime = rechargeSeconds;
        }
        if (rechargeTime > 0f)
        {
            RechargeSeconds = rechargeTime;
        }
        if (Lifes > maxLife)
        {
            Lifes = maxLife;
        }

        RefreshText();
    }

    void RefreshText()
    {
        if (txtValue != null)
        {
            txtValue.SetLife();
        }
    }

    IEnumerator UpdateLife()
    {
        while (Lifes < maxLife)
        {
            CatchUp();
            RefreshText();
            yield return new WaitForEndOfFrame();
        }
        corrutine = null;
    }

    public void RechargeLife(int value)
    {
        AddLives(value);
        GameProgress.SaveNow();
        RefreshText();
    }


    public void RestLife(int value)
    {
        CatchUp();

        if (Lifes - value >= 0)
        {
            Lifes -= value;
        }

        if (Lifes < maxLife)
        {
            if (DateTime.Now >= next)
            {
                next = DateTime.Now.AddSeconds(RechargeSeconds);
            }

            if (corrutine == null)
            {
                corrutine = StartCoroutine(UpdateLife());
            }
        }

        GameProgress.SaveNow();
        RefreshText();
    }
}
