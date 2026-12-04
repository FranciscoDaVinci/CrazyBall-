using UnityEngine;

public class MovPlayer : MonoBehaviour, IObserverButtons
{
    public enum BallMoveType
    {
        Normal,
        Spike,
        Bounce
    }

    [SerializeField] BallMoveType ballType = BallMoveType.Normal;
    public float moveSpeed = 12f;
    [SerializeField] float jumpForce = 20f;
    [SerializeField] float dashForce = 14f;
    [SerializeField] float dashUpForce = 0f;
    [SerializeField] float dashCooldown = 0.45f;
    [SerializeField] float dashCoastTime = 0.4f;
    [SerializeField] VirtualJoystick moveJoystick;

    public float gravity = 6f;
    public AudioSource audioBall;

    [SerializeField] Rigidbody controller;
    Transform camTransform;
    Ray _jumpRay;
    float _jumpRayDis = 1.25f;
    float _nextDashTime;
    float _dashUntil;
    Vector3 _lastMoveDir = Vector3.forward;
    float _baseMoveSpeed;
    float _baseJumpForce;
    float _baseGravity;
    float _baseDashForce;
    float _baseDashCooldown;
    bool _baseCaptured;

    IObservableButtons _obsButtons;
    BallAnimDriver _ballAnim;

    public void Awake()
    {
        CaptureBaseValues();
        EnsureController();
        _ballAnim = GetComponent<BallAnimDriver>();
        _obsButtons = GetComponent<IObservableButtons>();
        if (_obsButtons != null)
        {
            _obsButtons.Suscribe(this);
        }
    }

    void OnEnable()
    {
        EnsureController();
        if (controller != null)
        {
            controller.isKinematic = false;
            controller.WakeUp();
        }

        if (camTransform == null && Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
    }

    void Start()
    {
        EnsureController();
        camTransform = Camera.main != null ? Camera.main.transform : null;

        if (RemoteConfigManager.IsReady)
        {
            ApplyCurrentRemoteSettings();
        }
        else
        {
            RemoteConfigManager.ConfigApplied += OnRemoteConfigApplied;
        }
    }

    void OnDestroy()
    {
        RemoteConfigManager.ConfigApplied -= OnRemoteConfigApplied;
        if (_obsButtons != null)
        {
            _obsButtons.Unsuscribe(this);
        }
    }

    void OnRemoteConfigApplied()
    {
        if (RemoteConfigManager.IsReady)
        {
            ApplyCurrentRemoteSettings();
        }
    }

    void CaptureBaseValues()
    {
        if (_baseCaptured)
        {
            return;
        }

        _baseMoveSpeed = moveSpeed;
        _baseJumpForce = jumpForce;
        _baseGravity = gravity;
        _baseDashForce = dashForce;
        _baseDashCooldown = dashCooldown;
        _baseCaptured = true;
    }

    void ApplyCurrentRemoteSettings()
    {
        ApplyRemoteSettings(
            RemoteConfigManager.PlayerMoveSpeedMult,
            RemoteConfigManager.PlayerJumpForceMult,
            RemoteConfigManager.PlayerGravityMult,
            RemoteConfigManager.PlayerDashForceMult,
            RemoteConfigManager.PlayerDashCooldownMult);
    }

    public void ApplyRemoteSettings(float moveMult, float jumpMult, float gravityMult, float dashForceMult, float dashCooldownMult)
    {
        CaptureBaseValues();
        moveSpeed = _baseMoveSpeed * moveMult;
        jumpForce = _baseJumpForce * jumpMult;
        gravity = _baseGravity * gravityMult;
        dashForce = _baseDashForce * dashForceMult;
        dashCooldown = _baseDashCooldown * dashCooldownMult;
    }

    void EnsureController()
    {
        if (controller == null)
        {
            controller = GetComponent<Rigidbody>();
        }
    }

    void FixedUpdate()
    {
        if (!isActiveAndEnabled || controller == null)
        {
            return;
        }

        if (camTransform == null && Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }

        Movement();
        Gravity();
        ApplySpikeRoll();
    }

    void OnCollisionStay(Collision collision)
    {
        // El solver de contacto con rocks mata el angularVelocity; lo reaplicamos.
        if (ballType == BallMoveType.Spike)
        {
            ApplySpikeRoll();
        }
    }

    void ApplySpikeRoll()
    {
        if (ballType != BallMoveType.Spike || controller == null)
        {
            return;
        }

        Vector3 horizontal = controller.velocity;
        horizontal.y = 0f;
        if (horizontal.sqrMagnitude < 0.0001f)
        {
            return;
        }

        float radius = 0.5f;
        var sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            float scale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
            radius = Mathf.Max(0.05f, sphere.radius * scale);
        }

        controller.angularVelocity = Vector3.Cross(Vector3.up, horizontal) / radius;
    }

    Vector3 GetDirection()
    {
        Vector3 dir = Vector3.zero;
        Vector3 right = camTransform != null ? camTransform.right : Vector3.right;
        Vector3 forward = camTransform != null ? camTransform.forward : Vector3.forward;

        right.y = 0f;
        forward.y = 0f;
        right.Normalize();
        forward.Normalize();

        if (ControlManager.Instance != null)
        {
            switch (ControlManager.Instance.CurrentMode)
            {
                case ControlMode.Keyboard:
                    dir = right * Input.GetAxis("Horizontal") + forward * Input.GetAxis("Vertical");
                    break;

                case ControlMode.Mobile:
                    if (moveJoystick != null)
                    {
                        dir = right * moveJoystick.InputDirection.x + forward * moveJoystick.InputDirection.z;
                    }
                    break;
            }
        }
        else
        {
            dir = right * Input.GetAxis("Horizontal") + forward * Input.GetAxis("Vertical");
            if (moveJoystick != null && moveJoystick.InputDirection != Vector3.zero)
            {
                dir = right * moveJoystick.InputDirection.x + forward * moveJoystick.InputDirection.z;
            }
        }

        dir.y = 0f;
        if (dir.magnitude > 1f)
        {
            dir.Normalize();
        }

        if (dir.sqrMagnitude > 0.01f)
        {
            _lastMoveDir = dir.normalized;
        }

        return dir;
    }

    void Movement()
    {
        if (TutorialManager.Instance != null)
        {
            int step = TutorialManager.Instance.GetCurrentStep();
            if (step > 0 && step < 4)
            {
                // No pisar el dash: el freeze del tutorial lo mataba al instante.
                if (Time.time >= _dashUntil)
                {
                    controller.velocity = new Vector3(0f, controller.velocity.y, 0f);
                }

                UpdateRollSound();
                return;
            }
        }

        Vector3 dir = GetDirection();
        if (dir.magnitude > 0.1f)
        {
            TutorialManager.Instance?.CompleteMove();
        }

        if (dir.sqrMagnitude <= 0.01f)
        {
            UpdateRollSound();
            return;
        }

        if (ballType == BallMoveType.Spike)
        {
            Vector3 velocity = controller.velocity;
            velocity.x = dir.x * moveSpeed;
            velocity.z = dir.z * moveSpeed;
            controller.velocity = velocity;
            controller.WakeUp();
        }
        else
        {
            controller.AddForce(dir * moveSpeed, ForceMode.Acceleration);
        }

        UpdateRollSound();
    }

    void UpdateRollSound()
    {
        if (audioBall != null)
        {
            audioBall.enabled = controller.velocity.magnitude > 0.1f && CanJump();
        }
    }

    public void PressButton(string button)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (button == "Jump")
        {
            Jump();
        }

        if (button == "Dash")
        {
            Dash();
        }
    }

    public void Jump()
    {
        if (!isActiveAndEnabled || controller == null)
        {
            return;
        }

        if (TutorialManager.Instance != null && !TutorialManager.Instance.CanJump())
        {
            // En Normal el botón Jump hace dash; el tutorial de salto es con Bounce.
            if (ballType == BallMoveType.Normal)
            {
                Dash();
            }
            return;
        }

        switch (ballType)
        {
            case BallMoveType.Normal:
                Dash();
                break;
            case BallMoveType.Bounce:
                TryBounceJump();
                TutorialManager.Instance?.CompleteJump();
                break;
            case BallMoveType.Spike:
                break;
        }
    }

    public void Dash()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.CanUseDash())
        {
            return;
        }

        if (TryDash())
        {
            _ballAnim?.PlayDash();
            TutorialManager.Instance?.CompleteDash();
        }
    }

    bool TryDash()
    {
        if (Time.time < _nextDashTime || !CanJump() || controller == null)
        {
            return false;
        }

        Vector3 dashDir;
        if (TutorialManager.Instance != null && TutorialManager.Instance.ForceDashWorldForward())
        {
            dashDir = Vector3.forward;
        }
        else
        {
            dashDir = GetDirection();
            if (dashDir.sqrMagnitude < 0.01f)
            {
                dashDir = _lastMoveDir;
            }

            if (dashDir.sqrMagnitude < 0.01f)
            {
                Vector3 forward = camTransform != null ? camTransform.forward : Vector3.forward;
                forward.y = 0f;
                dashDir = forward.normalized;
            }

            if (dashDir.sqrMagnitude < 0.01f)
            {
                return false;
            }

            dashDir = dashDir.normalized;
        }
        // Dash horizontal: sin mini-salto.
        controller.velocity = new Vector3(0f, 0f, 0f);
        Vector3 dashVel = dashDir * dashForce;
        if (dashUpForce > 0f)
            dashVel += Vector3.up * dashUpForce;
        controller.AddForce(dashVel, ForceMode.VelocityChange);
        _nextDashTime = Time.time + dashCooldown;
        _dashUntil = Time.time + dashCoastTime;
        return true;
    }

    void TryBounceJump()
    {
        if (!CanJump())
        {
            return;
        }

        Vector3 velocity = controller.velocity;
        velocity.y = 0f;
        controller.velocity = velocity;
        controller.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        _ballAnim?.PlayJump();
    }

    public bool CanJump()
    {
        _jumpRay = new Ray(transform.position, Vector3.down);
        return Physics.Raycast(_jumpRay, _jumpRayDis);
    }

    void Gravity()
    {
        controller.AddForce(Vector3.down * gravity, ForceMode.Acceleration);
    }

    public void PrepareAfterSwitch(Vector3 worldPosition, Vector3 velocity)
    {
        EnsureController();
        transform.position = worldPosition;

        if (controller == null)
        {
            return;
        }

        controller.isKinematic = false;
        controller.position = worldPosition;
        controller.velocity = velocity;
        controller.angularVelocity = Vector3.zero;
        controller.WakeUp();
        _ballAnim?.CaptureBaseScale();
    }
}
