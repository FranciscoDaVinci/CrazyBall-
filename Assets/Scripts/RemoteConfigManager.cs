using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.RemoteConfig;

public class RemoteConfigManager : MonoBehaviour
{
    public struct userAttributes { }
    public struct appAttributes { }

    public static RemoteConfigManager Instance { get; private set; }
    public static bool IsReady { get; private set; }
    public static event Action ConfigApplied;

    public static float PlayerMoveSpeedMult { get; private set; } = 1f;
    public static float PlayerJumpForceMult { get; private set; } = 1f;
    public static float PlayerGravityMult { get; private set; } = 1f;
    public static float PlayerDashForceMult { get; private set; } = 1f;
    public static float PlayerDashCooldownMult { get; private set; } = 1f;
    public static float EnemyPressSpeed { get; private set; } = 1f;
    public static float EnemySmashDelay { get; private set; } = 0.5f;
    public static int MaxLives { get; private set; } = 10;
    public static float SkinPriceMultiplier { get; private set; } = 1f;
    public static float LifeRechargeSeconds { get; private set; } = -1f;
    public static float InterstitialCooldownSeconds { get; private set; } = -1f;
    public static string MenuConfirmMessage { get; private set; } = DefaultMenuConfirmMessage;

    const string KeyPlayerMoveSpeedMult = "player_move_speed_mult";
    const string KeyPlayerJumpForceMult = "player_jump_force_mult";
    const string KeyPlayerGravityMult = "player_gravity_mult";
    const string KeyPlayerDashForceMult = "player_dash_force_mult";
    const string KeyPlayerDashCooldownMult = "player_dash_cooldown_mult";
    const string KeyEnemyPressSpeed = "enemy_press_speed";
    const string KeyEnemySmashDelay = "enemy_smash_delay";
    const string KeyMaxLives = "max_lives";
    const string KeySkinPriceMultiplier = "skin_price_multiplier";
    const string KeyLifeRechargeSeconds = "life_recharge_seconds";
    const string KeyInterstitialCooldownSeconds = "interstitial_cooldown_seconds";
    const string KeyMenuConfirmMessage = "menu_confirm_message";
    const string DefaultMenuConfirmMessage = "¿Volver al menú principal?";

    const float MinMultiplier = 0.1f;
    const float MaxMultiplier = 5f;

    // Apagado: no fetch, no pisa Inspector. Para la entrega: ponelo en true.
    [SerializeField] bool fetchOnStart = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null)
        {
            return;
        }

        var existing = FindObjectOfType<RemoteConfigManager>();
        if (existing == null)
        {
            var go = new GameObject("RemoteConfigManager");
            go.AddComponent<RemoteConfigManager>();
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (!fetchOnStart)
        {
            Debug.LogWarning("RemoteConfigManager APAGADO (fetchOnStart=false). Se usan valores locales del Inspector.");
        }
    }

    async void Start()
    {
        if (!fetchOnStart)
        {
            return;
        }

        await FetchRemoteConfigAsync();
    }

    public async Task FetchRemoteConfigAsync()
    {
        try
        {
            await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            RemoteConfigService.Instance.FetchCompleted -= OnFetchCompleted;
            RemoteConfigService.Instance.FetchCompleted += OnFetchCompleted;
            await RemoteConfigService.Instance.FetchConfigsAsync(new userAttributes(), new appAttributes());
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Remote Config no disponible, se usan valores locales: " + exception.Message);
            IsReady = false;
        }
    }

    void OnFetchCompleted(ConfigResponse response)
    {
        if (response.status == ConfigRequestStatus.Success)
        {
            ReadRemoteValues();
            IsReady = true;
            Debug.Log("Remote Config cargado correctamente");
        }
        else
        {
            IsReady = false;
            Debug.LogWarning("Remote Config fallo: " + response.status);
        }

        ApplyToGameplay();
        ConfigApplied?.Invoke();
    }

    void ReadRemoteValues()
    {
        var config = RemoteConfigService.Instance.appConfig;

        PlayerMoveSpeedMult = ReadMultiplier(config, KeyPlayerMoveSpeedMult);
        PlayerJumpForceMult = ReadMultiplier(config, KeyPlayerJumpForceMult);
        PlayerGravityMult = ReadMultiplier(config, KeyPlayerGravityMult);
        PlayerDashForceMult = ReadMultiplier(config, KeyPlayerDashForceMult);
        PlayerDashCooldownMult = ReadMultiplier(config, KeyPlayerDashCooldownMult);
        EnemyPressSpeed = ReadMultiplier(config, KeyEnemyPressSpeed);
        EnemySmashDelay = Mathf.Max(0f, config.GetFloat(KeyEnemySmashDelay, EnemySmashDelay));
        MaxLives = Mathf.Max(1, config.GetInt(KeyMaxLives, MaxLives));
        SkinPriceMultiplier = config.GetFloat(KeySkinPriceMultiplier, SkinPriceMultiplier);

        var recharge = config.GetFloat(KeyLifeRechargeSeconds, -1f);
        LifeRechargeSeconds = recharge > 0f ? Mathf.Clamp(recharge, 5f, 3600f) : -1f;

        var cooldown = config.GetFloat(KeyInterstitialCooldownSeconds, -1f);
        InterstitialCooldownSeconds = cooldown >= 0f ? Mathf.Clamp(cooldown, 0f, 3600f) : -1f;

        var message = config.GetString(KeyMenuConfirmMessage, DefaultMenuConfirmMessage);
        MenuConfirmMessage = string.IsNullOrWhiteSpace(message) ? DefaultMenuConfirmMessage : message;
    }

    static float ReadMultiplier(RuntimeConfig config, string key)
    {
        return Mathf.Clamp(config.GetFloat(key, 1f), MinMultiplier, MaxMultiplier);
    }

    void ApplyToGameplay()
    {
        if (!IsReady)
        {
            return;
        }

        var players = FindObjectsOfType<MovPlayer>(true);
        foreach (var player in players)
        {
            player.ApplyRemoteSettings(PlayerMoveSpeedMult, PlayerJumpForceMult, PlayerGravityMult, PlayerDashForceMult, PlayerDashCooldownMult);
        }

        var lifePlayers = FindObjectsOfType<LifePlayer>(true);
        foreach (var lifePlayer in lifePlayers)
        {
            lifePlayer.ApplyRemoteSettings(MaxLives, LifeRechargeSeconds);
        }

        if (AdsManager.instance != null)
        {
            AdsManager.instance.ApplyRemoteSettings(InterstitialCooldownSeconds);
        }

        var skins = FindObjectsOfType<ValueSkins>(true);
        foreach (var skin in skins)
        {
            skin.ApplyRemoteSettings(SkinPriceMultiplier);
        }

        var respawns = FindObjectsOfType<GameRespawn>(true);
        foreach (var respawn in respawns)
        {
            respawn.ApplyRemoteSettings(EnemySmashDelay);
        }

        ApplyPressMachineSettings();
    }

    void ApplyPressMachineSettings()
    {
        var smashZones = GameObject.FindGameObjectsWithTag("Smash");
        foreach (var smashZone in smashZones)
        {
            var animator = smashZone.GetComponentInParent<Animator>();
            if (animator != null)
            {
                animator.speed = EnemyPressSpeed;
            }
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsReady)
        {
            ApplyPressMachineSettings();
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            if (RemoteConfigService.Instance != null)
            {
                RemoteConfigService.Instance.FetchCompleted -= OnFetchCompleted;
            }

            Instance = null;
        }
    }
}
