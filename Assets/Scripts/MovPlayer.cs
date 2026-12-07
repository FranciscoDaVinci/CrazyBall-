using System.Collections.Generic;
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
    [SerializeField] float maxFallSpeed = 25f;
    [SerializeField] float normalSpeedBoost = 1.3f;
    [SerializeField] float bounceSpeedBoost = 1.2f;
    [SerializeField] float spikeSpeedFactor = 0.3643f;
    [SerializeField] float spikeAcceleration = 10f;
    [SerializeField] float spikeMaxClimbAngle = 14f;
    [SerializeField] float spikeMaxStepHeight = 0.16f;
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
    readonly List<ContactPoint> _contactBuffer = new List<ContactPoint>();
    readonly List<Vector3> _blockers = new List<Vector3>();

    IObservableButtons _obsButtons;
    BallAnimDriver _ballAnim;

    public void Awake()
    {
        EnsureController();
        ApplyBallProfile();
        CaptureBaseValues();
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
        _blockers.Clear();
        Gravity();
        CancelFallDrag();
        ApplySpikeRoll();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (ballType == BallMoveType.Spike)
        {
            CollectBlockers(collision);
        }
    }

    void OnCollisionStay(Collision collision)
    {
        // El solver de contacto con rocks mata el angularVelocity; lo reaplicamos.
        if (ballType == BallMoveType.Spike)
        {
            ApplySpikeRoll();
            CollectBlockers(collision);
        }
    }

    void CollectBlockers(Collision collision)
    {
        Rigidbody other = collision.rigidbody;
        if (other != null && !other.isKinematic)
        {
            return;
        }

        if (collision.collider.GetComponentInParent<SpikesActivation>() != null)
        {
            return;
        }

        float limit = Mathf.Cos(spikeMaxClimbAngle * Mathf.Deg2Rad);
        int count = collision.GetContacts(_contactBuffer);
        for (int i = 0; i < count; i++)
        {
            Vector3 normal = _contactBuffer[i].normal;
            if (normal.y >= limit || normal.y < -0.05f)
            {
                continue;
            }

            Vector3 horizontal = new Vector3(normal.x, 0f, normal.z);
            if (horizontal.sqrMagnitude < 0.0001f)
            {
                continue;
            }

            _blockers.Add(horizontal.normalized);
        }
    }

    float DriveAcceleration()
    {
        switch (ballType)
        {
            case BallMoveType.Normal:
                return moveSpeed * normalSpeedBoost;
            case BallMoveType.Bounce:
                return moveSpeed * bounceSpeedBoost;
            default:
                return moveSpeed;
        }
    }

    float SpikeTargetSpeed()
    {
        return moveSpeed * spikeSpeedFactor;
    }

    void ApplyBallProfile()
    {
        switch (ballType)
        {
            case BallMoveType.Normal:
                SetProfile(1f, 2f, 12f, 6f, 0f, 14f);
                break;
            case BallMoveType.Bounce:
                SetProfile(1f, 2f, 10f, 28f, 20f, 0f);
                break;
            case BallMoveType.Spike:
                SetProfile(100f, 10f, 10f, 8f, 0f, 0f);
                break;
        }
    }

    void SetProfile(float mass, float drag, float speed, float gravityValue, float jump, float dash)
    {
        if (controller != null)
        {
            controller.mass = mass;
            controller.drag = drag;
            controller.angularDrag = drag;
            controller.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        moveSpeed = speed;
        gravity = gravityValue;
        jumpForce = jump;
        dashForce = dash;
    }

    void DriveSpike(Vector3 dir)
    {
        float dt = Time.fixedDeltaTime;
        float damping = Mathf.Max(0.05f, 1f - controller.drag * dt);
        Vector3 velocity = controller.velocity;
        Vector3 current = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 desired = Vector3.MoveTowards(current, dir * SpikeTargetSpeed(), spikeAcceleration * dt);

        bool blocked = _blockers.Count > 0 && StepIsTooTall(dir);
        if (blocked)
        {
            for (int i = 0; i < _blockers.Count; i++)
            {
                float into = Vector3.Dot(desired, _blockers[i]);
                if (into < 0f)
                {
                    desired -= into * _blockers[i];
                }
            }
        }

        velocity.x = desired.x / damping;
        velocity.z = desired.z / damping;
        if (blocked && velocity.y > 0f)
        {
            velocity.y = 0f;
        }

        controller.velocity = velocity;
        controller.WakeUp();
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

        controller.angularVelocity = Vector3.Cross(Vector3.up, horizontal) / BallRadius();
    }

    float BallRadius()
    {
        float radius = 0.5f;
        var sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            float scale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
            radius = Mathf.Max(0.05f, sphere.radius * scale);
        }

        return radius;
    }

    bool StepIsTooTall(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
        {
            return true;
        }

        float radius = BallRadius();
        Vector3 origin = controller.position + Vector3.down * (radius - spikeMaxStepHeight);
        if (!Physics.Raycast(origin, dir.normalized, out RaycastHit hit, radius + 0.3f, ~0, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
        {
            return false;
        }

        return hit.collider.GetComponentInParent<SpikesActivation>() == null;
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
                    float side = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                    dir = right * side + forward * Input.GetAxis("Vertical");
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
            DriveSpike(dir);
        }
        else
        {
            controller.AddForce(dir * DriveAcceleration(), ForceMode.Acceleration);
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

    void CancelFallDrag()
    {
        float dt = Time.fixedDeltaTime;
        float damping = 1f - controller.drag * dt;
        if (controller.drag <= 0f || damping < 0.05f)
        {
            return;
        }

        float accelY = (controller.useGravity ? Physics.gravity.y : 0f) - gravity;
        Vector3 velocity = controller.velocity;
        float afterForces = velocity.y + accelY * dt;
        if (afterForces >= 0f)
        {
            return;
        }

        float target = Mathf.Max(afterForces, -maxFallSpeed);
        velocity.y = target / damping - accelY * dt;
        controller.velocity = velocity;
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
