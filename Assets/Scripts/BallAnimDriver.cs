using UnityEngine;

/// <summary>
/// Squash visual solo para Bounce. Deforma un hijo visual (no el Rigidbody)
/// y al aterrizar aplasta contra el piso anclando la base.
/// </summary>
[RequireComponent(typeof(Animator))]
public class BallAnimDriver : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");
    static readonly int DashHash = Animator.StringToHash("Dash");
    static readonly int JumpHash = Animator.StringToHash("Jump");
    static readonly int LandHash = Animator.StringToHash("Land");
    static readonly int HitHash = Animator.StringToHash("Hit");

    static readonly int LandStateHash = Animator.StringToHash("Land");
    static readonly int DashStateHash = Animator.StringToHash("Dash");
    static readonly int HitStateHash = Animator.StringToHash("Hit");
    static readonly int AirHash = Animator.StringToHash("Air");

    [SerializeField] Animator animator;
    [SerializeField] MovPlayer movPlayer;
    [SerializeField] Rigidbody body;
    [SerializeField] Transform visual;
    [SerializeField] float visualRadius = 0.5f;
    [SerializeField] float moveSpeedThreshold = 0.35f;
    [SerializeField] float squashLerp = 18f;

    MeshRenderer _rootRenderer;
    MeshRenderer _visualRenderer;
    Transform _mesh;
    bool _usingVisualProxy;
    bool _wasGrounded = true;
    Vector3 _targetMul = Vector3.one;
    Vector3 _currentMul = Vector3.one;
    bool _scaleLocked;
    float _landBoost;

    void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (movPlayer == null)
        {
            movPlayer = GetComponent<MovPlayer>();
        }

        if (body == null)
        {
            body = GetComponent<Rigidbody>();
        }

        EnsureVisualProxy();
    }

    void OnEnable()
    {
        _wasGrounded = true;
        _targetMul = Vector3.one;
        _currentMul = Vector3.one;
        _landBoost = 0f;
        ApplyVisualPose(_currentMul);
    }

    void OnDisable()
    {
        ApplyVisualPose(Vector3.one);
    }

    public void CaptureBaseScale()
    {
        // La física queda en el root; el visual vuelve a neutro.
        if (_scaleLocked)
        {
            return;
        }

        _targetMul = Vector3.one;
        _currentMul = Vector3.one;
        _landBoost = 0f;
        ApplyVisualPose(_currentMul);
    }

    public void PlayDash()
    {
        if (animator != null)
        {
            animator.SetTrigger(DashHash);
        }
    }

    public void PlayJump()
    {
        if (animator != null)
        {
            animator.SetTrigger(JumpHash);
        }
    }

    public void PlayHit()
    {
        if (animator != null)
        {
            animator.SetTrigger(HitHash);
        }
    }

    public void LockScale()
    {
        _scaleLocked = true;
        ApplyVisualPose(Vector3.one);
        SetProxyVisible(false);
    }

    public void UnlockScale()
    {
        _scaleLocked = false;
        SetProxyVisible(true);
        CaptureBaseScale();
    }

    void Update()
    {
        if (animator == null || !isActiveAndEnabled || _scaleLocked)
        {
            return;
        }

        SyncSkinToVisual();

        bool grounded = movPlayer != null && movPlayer.CanJump();
        float horizontalSpeed = 0f;
        float verticalSpeed = 0f;
        if (body != null)
        {
            Vector3 v = body.velocity;
            horizontalSpeed = new Vector3(v.x, 0f, v.z).magnitude;
            verticalSpeed = v.y;
        }

        animator.SetBool(GroundedHash, grounded);
        animator.SetFloat(SpeedHash, horizontalSpeed);

        if (grounded && !_wasGrounded)
        {
            animator.SetTrigger(LandHash);
            // Más impacto = más aplastado al tocar el piso.
            float impact = Mathf.Clamp01((-verticalSpeed - 2f) / 14f);
            _landBoost = Mathf.Lerp(0.55f, 1f, impact);
        }

        _wasGrounded = grounded;
        UpdateSquashTarget(horizontalSpeed, grounded);

        if (_landBoost > 0f)
        {
            _landBoost = Mathf.MoveTowards(_landBoost, 0f, Time.deltaTime * 2.2f);
        }
    }

    void LateUpdate()
    {
        if (!isActiveAndEnabled || _scaleLocked || visual == null)
        {
            return;
        }

        _currentMul = Vector3.Lerp(_currentMul, _targetMul, Time.deltaTime * squashLerp);
        ApplyVisualPose(_currentMul);
    }

    void UpdateSquashTarget(float horizontalSpeed, bool grounded)
    {
        var info = animator.GetCurrentAnimatorStateInfo(0);
        int state = info.shortNameHash;

        if (state == HitStateHash || info.IsName("Hit"))
        {
            _targetMul = new Vector3(1.45f, 0.32f, 1.45f);
            return;
        }

        if (state == LandStateHash || info.IsName("Land") || _landBoost > 0.05f)
        {
            // Aplasta la zona que toca el piso (Y abajo, XZ se abren).
            float crush = Mathf.Lerp(0.62f, 0.34f, _landBoost);
            float spread = Mathf.Lerp(1.18f, 1.55f, _landBoost);
            _targetMul = new Vector3(spread, crush, spread);
            return;
        }

        if (state == DashStateHash || info.IsName("Dash"))
        {
            _targetMul = new Vector3(0.75f, 0.75f, 1.35f);
            return;
        }

        if (!grounded || state == AirHash || info.IsName("Air"))
        {
            // Estirón suave en el aire (rebote).
            _targetMul = new Vector3(0.88f, 1.18f, 0.88f);
            return;
        }

        // En piso, sin idle/move squash continuo: forma neutra.
        _targetMul = Vector3.one;
    }

    void ApplyVisualPose(Vector3 mul)
    {
        if (visual == null)
        {
            return;
        }

        if (_mesh == null)
        {
            visual.localScale = mul;
            visual.localPosition = new Vector3(0f, visualRadius * (mul.y - 1f), 0f);
            visual.localRotation = Quaternion.identity;
            return;
        }

        float lift = visualRadius * transform.lossyScale.y * (mul.y - 1f);
        visual.SetPositionAndRotation(transform.position + Vector3.up * lift, Quaternion.identity);
        visual.localScale = mul;
        _mesh.localPosition = Vector3.zero;
        _mesh.rotation = transform.rotation;
    }

    void EnsureVisualProxy()
    {
        _rootRenderer = GetComponent<MeshRenderer>();

        if (visual != null)
        {
            BindVisualRenderer();
            _usingVisualProxy = visual != transform && _rootRenderer != null;
            return;
        }

        var existing = transform.Find("BallVisual");
        if (existing != null)
        {
            visual = existing;
            BindVisualRenderer();
            _usingVisualProxy = _rootRenderer != null;
            if (_usingVisualProxy)
            {
                _rootRenderer.enabled = false;
            }

            return;
        }

        var meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null || _rootRenderer == null || meshFilter.sharedMesh == null)
        {
            visual = transform;
            _usingVisualProxy = false;
            return;
        }

        var holder = new GameObject("BallVisual");
        holder.layer = gameObject.layer;
        visual = holder.transform;
        visual.SetParent(transform, false);
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one;

        var meshObject = new GameObject("BallMesh");
        meshObject.layer = gameObject.layer;
        _mesh = meshObject.transform;
        _mesh.SetParent(visual, false);

        var proxyFilter = meshObject.AddComponent<MeshFilter>();
        proxyFilter.sharedMesh = meshFilter.sharedMesh;

        _visualRenderer = meshObject.AddComponent<MeshRenderer>();
        _visualRenderer.sharedMaterials = _rootRenderer.sharedMaterials;
        _visualRenderer.shadowCastingMode = _rootRenderer.shadowCastingMode;
        _visualRenderer.receiveShadows = _rootRenderer.receiveShadows;
        _visualRenderer.lightProbeUsage = _rootRenderer.lightProbeUsage;
        _visualRenderer.reflectionProbeUsage = _rootRenderer.reflectionProbeUsage;

        _rootRenderer.enabled = false;
        _usingVisualProxy = true;
    }

    void BindVisualRenderer()
    {
        _visualRenderer = visual.GetComponentInChildren<MeshRenderer>(true);
        if (_visualRenderer != null && _visualRenderer.transform != visual)
        {
            _mesh = _visualRenderer.transform;
        }
    }

    void SetProxyVisible(bool showProxy)
    {
        if (!_usingVisualProxy)
        {
            return;
        }

        if (_visualRenderer != null)
        {
            _visualRenderer.enabled = showProxy;
        }

        if (_rootRenderer != null)
        {
            _rootRenderer.enabled = !showProxy;
        }
    }

    void SyncSkinToVisual()
    {
        if (!_usingVisualProxy || _rootRenderer == null || _visualRenderer == null)
        {
            return;
        }

        // SkinsLoader escribe en el Renderer raíz (aunque esté apagado).
        var rootMats = _rootRenderer.sharedMaterials;
        var visualMats = _visualRenderer.sharedMaterials;
        if (rootMats == null || rootMats.Length == 0)
        {
            return;
        }

        bool same = visualMats != null && visualMats.Length == rootMats.Length;
        if (same)
        {
            for (int i = 0; i < rootMats.Length; i++)
            {
                if (visualMats[i] != rootMats[i])
                {
                    same = false;
                    break;
                }
            }
        }

        if (!same)
        {
            _visualRenderer.sharedMaterials = rootMats;
        }
    }
}
