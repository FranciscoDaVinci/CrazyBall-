using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameRespawn : SaveCheckPoints
{
    const float MinCheckpointAge = 1.5f;
    const float RespawnGrace = 0.75f;
    const float DangerWindow = 2.5f;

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

    static float _dangerSince;
    static float _lastRespawn = -100f;

    bool _loading;
    bool _smashed;
    float _smashDelay = 0.5f;
    Vector3 _restScale;
    float _restRadius;
    Rigidbody _body;
    RigidbodyConstraints _restConstraints;

    public static void ResetSceneState()
    {
        inDanger = false;
        _lastRespawn = -100f;
    }

    public static void MarkDanger()
    {
        inDanger = true;
        _dangerSince = Time.time;
    }

    protected override void Awake()
    {
        _restScale = player.transform.localScale;
        _restRadius = playerbox.radius;
        _body = player.GetComponent<Rigidbody>();
        _restConstraints = _body != null ? _body.constraints : RigidbodyConstraints.None;
        _checkPoints = reference != null ? reference.History : new CheckPoints();
    }

    private void Start()
    {
        if (!_checkPoints.HaveReferences())
        {
            _checkPoints.SetPoints(_restScale, _restRadius, player.transform.position);
        }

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
    private void OnCollisionStay(Collision collision)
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
            if (InGrace() || IsInvoking(nameof(RespawnPoint)))
            {
                return;
            }

            var ballAnim = GetComponent<BallAnimDriver>();
            ballAnim?.PlayHit();
            ballAnim?.LockScale();
            transform.rotation = smashPos1.rotation;
            transform.localScale = smashPos1.localScale;
            playerbox.radius = smashPosbox.radius;
            FreezeForSmash();
            Invoke(nameof(RespawnPoint), _smashDelay);
        }
    }

    void OnDisable()
    {
        if (!_smashed)
        {
            return;
        }

        ReleaseSmash();
        player.transform.localScale = _restScale;
        playerbox.radius = _restRadius;
        GetComponent<BallAnimDriver>()?.UnlockScale();
    }

    void FreezeForSmash()
    {
        _smashed = true;

        if (movPlayer != null)
        {
            movPlayer.enabled = false;
        }

        if (_body != null)
        {
            _body.velocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
        }
    }

    void ReleaseSmash()
    {
        if (!_smashed)
        {
            return;
        }

        _smashed = false;

        if (_body != null)
        {
            _body.constraints = _restConstraints;
        }

        if (movPlayer != null)
        {
            movPlayer.enabled = true;
        }
    }

    static bool InGrace()
    {
        return Time.time - _lastRespawn < RespawnGrace;
    }

    void RespawnPoint()
    {
        if (InGrace())
        {
            return;
        }

        _lastRespawn = Time.time;
        CancelInvoke(nameof(RespawnPoint));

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
        ReleaseSmash();

        if (_checkPoints.HaveReferences())
        {
            var data = _checkPoints.GoBack(MinCheckpointAge);

            player.transform.localScale = _restScale;
            playerbox.radius = _restRadius;
            player.transform.position = data.position;

            if (_body != null)
            {
                _body.position = data.position;
                _body.velocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            inDanger = false;
            Debug.Log("Carga los parametros");
        }

        var ballAnim = GetComponent<BallAnimDriver>();
        ballAnim?.UnlockScale();

        yield return new WaitForSeconds(0.01f);

        _loading = false;
    }

    bool UnderPress()
    {
        Vector3 center = player.transform.position + Vector3.up * 5f;

        foreach (Collider other in Physics.OverlapBox(center, new Vector3(0.7f, 5.5f, 0.7f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
        {
            if (other.CompareTag("Smash"))
                return true;
        }

        return false;
    }

    bool StandingOnHazard()
    {
        return Physics.Raycast(player.transform.position, Vector3.down, out RaycastHit hit, 1.25f, ~0, QueryTriggerInteraction.Ignore)
            && (hit.collider.GetComponent<BreakableGlass>() != null || hit.collider.GetComponent<SpikeLaunch>() != null);
    }

    public override void Load()
    {
        StartCoroutine(CorLoad());
    }

    public override void Save()
    {
        if (inDanger && Time.time - _dangerSince > DangerWindow)
        {
            inDanger = false;
        }

        if (_loading || inDanger || !movPlayer.CanJump() || StandingOnHazard() || UnderPress())
            return;

        _checkPoints.SetPoints(_restScale, _restRadius, player.transform.position);
    }
}
