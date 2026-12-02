using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameRespawn : SaveCheckPoints
{
    [SerializeField] GameObject player;
    public Transform smashPos1;
    public SphereCollider playerbox;
    public SphereCollider smashPosbox;
    public TextValuesIU text;
    [SerializeField] GameObject openAd;
    [SerializeField] Transform spawnPoint;
    public LifePlayer lifePlayer;
    public References reference;
    public MovPlayer movPlayer;
    static public bool inDanger;

    bool _loading;
    float _smashDelay = 0.5f;
    private void Start()
    {
        text.SetLife();
        if (RemoteConfigManager.IsReady)
        {
            ApplyRemoteSettings(RemoteConfigManager.EnemySmashDelay);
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
            ApplyRemoteSettings(RemoteConfigManager.EnemySmashDelay);
        }
    }

    public void ApplyRemoteSettings(float smashDelay)
    {
        _smashDelay = smashDelay;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Depth"))
        {
            RespawnPoint();
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Smash"))
        {
            var ballAnim = GetComponent<BallAnimDriver>();
            ballAnim?.PlayHit();
            ballAnim?.LockScale();
            transform.rotation = smashPos1.rotation;
            transform.localScale = smashPos1.localScale;
            playerbox.radius = smashPosbox.radius;
            Invoke(nameof(RespawnPoint), _smashDelay);
        }
    }

    void RespawnPoint()
    {
        reference.LoadRef();
        lifePlayer.RestLife(1);
        text.SetLife();

        if (LifePlayer.Lifes <= 0)
        {
            openAd.SetActive(true);
        }
        else
        {
            AdsManager.ShowDeathInterstitial();
        }
    }

    IEnumerator CorLoad()
    {
        _loading = true;

        if (_checkPoints.HaveReferences())
        {
            var data = _checkPoints.GoBack();

            player.transform.localScale = data.scale;
            playerbox.radius = data.radius;
            player.transform.position = data.position;
            inDanger = false;
            Debug.Log("Carga los parametros");
        }

        var ballAnim = GetComponent<BallAnimDriver>();
        ballAnim?.UnlockScale();

        yield return new WaitForSeconds(0.01f);

        _loading = false;
    }

    public override void Load()
    {
        StartCoroutine(CorLoad());
    }

    public override void Save()
    {
        if (_loading || !movPlayer.CanJump() || inDanger)
            return;

        _checkPoints.SetPoints(player.transform.localScale, playerbox.radius, player.transform.position);
    }
}
