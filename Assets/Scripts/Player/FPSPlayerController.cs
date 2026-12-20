using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FPSPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float silentWalkSpeed = 3.6f;
    public float crouchSpeed = 2.2f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    [SerializeField] private float acceleration = 18f;

    [Header("Look")]
    public Transform playerCamera;
    public float mouseSensitivity = 0.08f;
    public float gamepadLookSensitivity = 140f;
    public float maxLookAngle = 85f;
    [SerializeField] private float aimFieldOfView = 60f;
    [SerializeField] private float aimTransitionSpeed = 14f;
    [SerializeField, Range(0f, 8f)] private float sprintFieldOfViewBoost = 4.5f;
    [SerializeField, Range(0f, 0.08f)] private float walkBobAmplitude = 0.018f;
    [SerializeField, Range(0f, 0.08f)] private float sprintBobAmplitude = 0.034f;
    [SerializeField, Range(2f, 18f)] private float cameraBobFrequency = 8.5f;

    [Header("Crouch")]
    [SerializeField] private float crouchHeightMultiplier = 0.62f;
    [SerializeField] private float crouchCameraDrop = 0.38f;

    [Header("Advanced Movement")]
    [SerializeField] private bool bunnyHop = false;
    [SerializeField] private float airControl = 0.55f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float slideSpeed = 10.5f;
    [SerializeField] private float slideDuration = 0.55f;
    [SerializeField] private float slideCooldown = 1.1f;

    private CharacterController controller;
    private Camera viewCamera;
    private float verticalVelocity;
    private float pitch;
    private float recoilPitch;
    private float recoilYaw;
    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 cameraStartLocalPosition;
    private float normalFieldOfView;
    private Vector3 planarVelocity;
    private bool crouching;
    private bool aiming;
    private bool sprinting;
    private bool silentWalking;
    private bool sliding;
    private float lastGroundedAt;
    private float lastJumpPressedAt;
    private float slideUntil;
    private float nextSlideAt;
    private Vector3 slideDirection;
    private readonly Collider[] standCheckResults = new Collider[12];
    private float trauma;
    private float strafeLean;
    private float landDip;
    private float lookRoll;
    private float cameraBobPhase;
    private bool wasGrounded = true;
    private float nextAimAssistScanAt;
    private FPSDamageable aimAssistTarget;
    private NexusWeaponSystem weaponSystemCache;
    public bool IsScoped => aiming && weaponSystemCache != null && weaponSystemCache.IsSniperEquipped;

    [Header("Feedback")]
    [SerializeField] private float traumaDecay = 1.7f;
    [SerializeField] private float maxShakePitch = 1.6f;
    [SerializeField] private float maxShakeYaw = 1.1f;
    [SerializeField] private float maxShakeRoll = 1.4f;

    public static FPSPlayerController Instance { get; private set; }

    public bool IsCrouching => crouching || sliding;
    public bool IsAiming => aiming;
    public bool IsSprinting => sprinting || sliding;
    public bool IsSilentWalking => silentWalking && !sliding;
    public bool IsSliding => sliding;
    public bool IsMoving => planarVelocity.sqrMagnitude > 0.04f;
    public bool IsGrounded => controller != null && controller.isGrounded;

    private void OnValidate()
    {
        walkSpeed = Mathf.Clamp(walkSpeed, 0.5f, 12f);
        sprintSpeed = Mathf.Clamp(sprintSpeed, walkSpeed, 16f);
        silentWalkSpeed = Mathf.Clamp(silentWalkSpeed, 0.25f, walkSpeed);
        crouchSpeed = Mathf.Clamp(crouchSpeed, 0.25f, walkSpeed);
        jumpHeight = Mathf.Clamp(jumpHeight, 0f, 3.5f);
        gravity = Mathf.Clamp(gravity, -40f, -5f);
        acceleration = Mathf.Clamp(acceleration, 1f, 40f);
        mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.005f, 0.5f);
        gamepadLookSensitivity = Mathf.Clamp(gamepadLookSensitivity, 20f, 300f);
        maxLookAngle = Mathf.Clamp(maxLookAngle, 45f, 89f);
        airControl = Mathf.Clamp01(airControl);
        coyoteTime = Mathf.Clamp(coyoteTime, 0f, 0.3f);
        jumpBufferTime = Mathf.Clamp(jumpBufferTime, 0f, 0.3f);
        slideDuration = Mathf.Clamp(slideDuration, 0.2f, 1.2f);
        slideCooldown = Mathf.Clamp(slideCooldown, 0.25f, 3f);
    }

    private void Awake()
    {
        Instance = this;
        controller = GetComponent<CharacterController>();
        if (GetComponent<NexusWorldBoundsGuard>() == null)
            gameObject.AddComponent<NexusWorldBoundsGuard>();

        standingHeight = controller.height;
        standingCenter = controller.center;

        if (playerCamera == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
                playerCamera = childCamera.transform;
        }

        if (playerCamera != null)
        {
            cameraStartLocalPosition = playerCamera.localPosition;
            viewCamera = playerCamera.GetComponent<Camera>();
            if (viewCamera != null)
                normalFieldOfView = viewCamera.fieldOfView;
        }

        ConfigureFirstPersonBodyVisibility();

        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void ConfigureFirstPersonBodyVisibility()
    {
        if (viewCamera == null || playerCamera == null)
            return;

        // SampleScene already excludes layer 8 from the first-person camera.
        // The operator prefab instance only overrides its root layer in YAML;
        // its nested mesh objects otherwise remain on Default and render inside
        // the player's own camera. Apply the same layer to the full body subtree,
        // while preserving the camera child hierarchy that contains the weapon.
        const int firstPersonBodyLayer = 8;
        if ((viewCamera.cullingMask & (1 << firstPersonBodyLayer)) != 0)
            return;

        foreach (Transform child in transform)
        {
            if (child == playerCamera || playerCamera.IsChildOf(child))
                continue;

            SetLayerRecursively(child.gameObject, firstPersonBodyLayer);
        }
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        if (root == null)
            return;

        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        Touchscreen screen = Touchscreen.current;

        if (!Application.isMobilePlatform && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (!Application.isMobilePlatform && mouse != null && mouse.leftButton.wasPressedThisFrame &&
            Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        bool crouchToggle = (keyboard != null && (keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame)) ||
                            NexusMobileControls.CrouchPressed(screen);
        if (crouchToggle && !sliding)
        {
            if (crouching)
                crouching = CanStandUp();
            else
                crouching = true;
        }

        if (weaponSystemCache == null)
            weaponSystemCache = GetComponentInChildren<NexusWeaponSystem>();
        aiming = (mouse != null && mouse.rightButton.isPressed) ||
                 (pad != null && pad.leftTrigger.ReadValue() > 0.35f) ||
                 NexusMobileControls.AimHeld(screen);

        Vector2 look = Vector2.zero;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked && !Application.isMobilePlatform)
            look += mouse.delta.ReadValue() * mouseSensitivity;
        if (pad != null)
            look += pad.rightStick.ReadValue() * gamepadLookSensitivity * Time.deltaTime;
        if (screen != null)
            look += NexusMobileControls.ReadLook(screen);
        // Gyro adds on top of touch (never replaces it); off by default.
        look += NexusMobileControls.ReadGyroLook(aiming);
        // Subtle touch aim assist: friction + gentle magnetism near a valid,
        // visible enemy. Mobile only, toggleable in Settings.
        if (Application.isMobilePlatform && NexusMobileControls.AimAssistEnabled)
            look = ApplyAimAssist(look);
        // Dedicated sniper scope: much finer sensitivity while scoped.
        if (IsScoped)
            look *= 0.42f;

        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        if (playerCamera != null)
        {
            trauma = Mathf.Max(0f, trauma - traumaDecay * Time.unscaledDeltaTime);
            float shake = trauma * trauma;
            float shakeTime = Time.unscaledTime * 26f;
            float shakePitch = Mathf.Sin(shakeTime * 2.3f) * maxShakePitch * shake;
            float shakeYaw = Mathf.Sin(shakeTime * 1.7f) * maxShakeYaw * shake;
            float shakeRoll = Mathf.Sin(shakeTime * 1.1f) * maxShakeRoll * shake;

            // 354 realista (padroes de FPS, codigo proprio): lean ao
            // strafar, roll de inercia do olhar e dip de pouso.
            float strafeLocal = transform.InverseTransformDirection(
                planarVelocity).x;
            strafeLean = Mathf.Lerp(strafeLean,
                Mathf.Clamp(-strafeLocal * 0.38f, -2.4f, 2.4f),
                7f * Time.deltaTime);
            lookRoll = Mathf.Lerp(lookRoll,
                Mathf.Clamp(-look.x * 0.55f, -1.6f, 1.6f),
                6f * Time.deltaTime);
            landDip = Mathf.MoveTowards(landDip, 0f, 0.55f * Time.deltaTime);
            playerCamera.localRotation = Quaternion.Euler(
                pitch - recoilPitch + shakePitch + landDip * 22f, shakeYaw,
                shakeRoll + strafeLean + lookRoll);
            Vector3 cameraPosition = cameraStartLocalPosition;
            if (crouching || sliding)
                cameraPosition.y -= crouchCameraDrop;

            // Subtle, speed-scaled locomotion feedback adds weight without
            // making mobile aiming uncomfortable or producing large camera sway.
            float horizontalSpeed = new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude;
            if (controller.isGrounded && horizontalSpeed > 0.35f && !sliding)
            {
                float speedRatio = Mathf.Clamp01(horizontalSpeed / Mathf.Max(0.1f, sprintSpeed));
                cameraBobPhase += Time.deltaTime * cameraBobFrequency * Mathf.Lerp(0.75f, 1.2f, speedRatio);
                float amplitude = sprinting ? sprintBobAmplitude : walkBobAmplitude;
                if (crouching) amplitude *= 0.65f;
                if (aiming) amplitude *= 0.30f;
                cameraPosition.y += Mathf.Sin(cameraBobPhase * 2f) * amplitude;
                cameraPosition.x += Mathf.Cos(cameraBobPhase) * amplitude * 0.24f;
            }
            cameraPosition.y -= landDip;
            if (aiming && controller.isGrounded && horizontalSpeed < 1.2f)
            {
                // Respiracao no ADS: micro movimento, some ao andar.
                float breath = IsScoped ? 1.6f : 1f;
                cameraPosition.y += Mathf.Sin(Time.time * 1.7f) * 0.0038f * breath;
                cameraPosition.x += Mathf.Cos(Time.time * 1.13f) * 0.0028f * breath;
            }
            cameraPosition += new Vector3(shakeYaw * 0.0018f, shakePitch * 0.0018f, 0f);
            playerCamera.localPosition = Vector3.Lerp(
                playerCamera.localPosition, cameraPosition, 14f * Time.deltaTime);
        }

        transform.Rotate(Vector3.up * (look.x + recoilYaw), Space.Self);
        recoilPitch = Mathf.MoveTowards(recoilPitch, 0f, 26f * Time.deltaTime);
        recoilYaw = Mathf.MoveTowards(recoilYaw, 0f, 24f * Time.deltaTime);

        float wantedHeight = crouching ? standingHeight * crouchHeightMultiplier : standingHeight;
        controller.height = Mathf.Lerp(controller.height, wantedHeight, 14f * Time.deltaTime);
        controller.center = new Vector3(standingCenter.x, controller.height * 0.5f, standingCenter.z);

        Vector2 moveInput = Vector2.zero;
        if (keyboard != null)
        {
            moveInput.x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            moveInput.y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        }
        if (pad != null)
            moveInput += pad.leftStick.ReadValue();
        if (screen != null)
            moveInput += NexusMobileControls.ReadMove(screen);
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        // Analog mobile input now supports a genuine low-noise walking pace.
        // Keyboard players retain the familiar full-speed WASD movement.
        silentWalking = !crouching && !sliding &&
                        moveInput.sqrMagnitude > 0.01f &&
                        moveInput.magnitude <= 0.45f &&
                        screen != null;
        sprinting = !crouching && !sliding && !aiming && moveInput.y > 0.15f &&
                    ((keyboard != null && keyboard.leftShiftKey.isPressed) ||
                     (pad != null && pad.leftStickButton.isPressed) ||
                     (screen != null && moveInput.magnitude > 0.75f));

        bool slidePressed = (keyboard != null && keyboard.leftAltKey.wasPressedThisFrame) ||
                            (pad != null && pad.rightStickButton.wasPressedThisFrame) ||
                            NexusMobileControls.SlidePressed(screen);
        if (slidePressed && sprinting && !crouching && !sliding && controller.isGrounded &&
            Time.time >= nextSlideAt && planarVelocity.sqrMagnitude > 1f)
        {
            sliding = true;
            slideUntil = Time.time + slideDuration;
            nextSlideAt = Time.time + slideCooldown;
            slideDirection = planarVelocity.normalized;
            if (slideDirection.sqrMagnitude < 0.01f)
                slideDirection = transform.forward;
        }
        if (sliding && (Time.time >= slideUntil || !controller.isGrounded))
            sliding = false;

        float speed = sliding ? slideSpeed : crouching ? crouchSpeed :
            (silentWalking ? silentWalkSpeed : (sprinting ? sprintSpeed : walkSpeed));
        // Round 7: knife out = faster movement (tactical FPS rule).
        if (!sliding && weaponSystemCache != null && weaponSystemCache.IsMelee)
            speed *= 1.12f;
        Vector3 desiredVelocity = sliding
            ? slideDirection * speed
            : (transform.right * moveInput.x + transform.forward * moveInput.y) * speed;
        float control = controller.isGrounded ? acceleration : acceleration * airControl;
        planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, control * Time.deltaTime);
        if (sliding)
            planarVelocity = Vector3.MoveTowards(planarVelocity, slideDirection * speed, 5f * Time.deltaTime);
        else if (moveInput.sqrMagnitude < 0.001f)
            planarVelocity = Vector3.MoveTowards(planarVelocity, Vector3.zero, acceleration * 1.8f * Time.deltaTime);

        bool jumpPressed = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                           (pad != null && pad.buttonSouth.wasPressedThisFrame) ||
                           NexusMobileControls.JumpPressed(screen);
        bool jumpHeld = (keyboard != null && keyboard.spaceKey.isPressed) ||
                        (pad != null && pad.buttonSouth.isPressed) ||
                        NexusMobileControls.JumpHeld(screen);
        if (jumpPressed)
            lastJumpPressedAt = Time.time;
        if (controller.isGrounded)
            lastGroundedAt = Time.time;

        if (controller.isGrounded && verticalVelocity < -4f && !wasGrounded)
        {
            landDip = Mathf.Clamp((-verticalVelocity - 4f) * 0.008f, 0f, 0.085f);
            if (verticalVelocity < -9f)
                AddTrauma(Mathf.Clamp01((-verticalVelocity - 9f) / 14f) * 0.35f);
        }
        wasGrounded = controller.isGrounded;
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        bool bufferedJump = Time.time - lastJumpPressedAt <= jumpBufferTime;
        bool canJump = Time.time - lastGroundedAt <= coyoteTime && !sliding && !crouching;
        if (canJump && bufferedJump && (!bunnyHop || jumpHeld))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            lastJumpPressedAt = -100f;
            lastGroundedAt = -100f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (viewCamera != null)
        {
            float wantedFov = IsScoped ? 27f : aiming ? aimFieldOfView :
                normalFieldOfView + (sprinting ? sprintFieldOfViewBoost : 0f);
            viewCamera.fieldOfView = Mathf.Lerp(
                viewCamera.fieldOfView, wantedFov, aimTransitionSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// Conservative mobile aim assist. Only acts while the player is already
    /// moving the aim (or holding ADS), only toward a living enemy-team
    /// target inside a narrow cone with clear line of sight, and never
    /// faster than a few degrees per second, so it cannot lock on, track
    /// through walls, or fight the player's own input.
    /// </summary>
    private Vector2 ApplyAimAssist(Vector2 look)
    {
        if (playerCamera == null)
            return look;

        bool activelyAiming = aiming || look.sqrMagnitude > 0.0004f;
        if (!activelyAiming)
            return look;

        // Rescan at 15 Hz; magnetism below runs every frame on the cached
        // target so motion stays smooth without raycasting every frame.
        if (Time.time >= nextAimAssistScanAt)
        {
            nextAimAssistScanAt = Time.time + 0.066f;
            aimAssistTarget = FindAimAssistTarget();
        }

        if (aimAssistTarget == null || aimAssistTarget.health <= 0 ||
            !aimAssistTarget.gameObject.activeInHierarchy)
            return look;

        Vector3 origin = playerCamera.position;
        Vector3 point = aimAssistTarget.transform.position + Vector3.up * 1.05f;
        Vector3 toTarget = point - origin;
        float distance = toTarget.magnitude;
        if (distance < 1.5f || distance > 65f)
            return look;

        Vector3 direction = toTarget / distance;
        float angle = Vector3.Angle(playerCamera.forward, direction);
        float cone = aiming ? 6.5f : 4f;
        if (angle > cone || angle < 0.05f)
            return look;

        // Friction: slow the player's own look near the target so small
        // thumb movements stop overshooting, stronger in ADS.
        float closeness = 1f - angle / cone;
        look *= Mathf.Lerp(1f, aiming ? 0.62f : 0.78f, closeness);

        // Magnetism: pull a fraction of the remaining angle, capped in
        // degrees/second and scaled by closeness. Yaw is applied around
        // world up, pitch around the camera right axis.
        float maxPullPerSecond = aiming ? 10f : 6f;
        float pull = Mathf.Min(angle * (aiming ? 2.2f : 1.4f) * Time.deltaTime,
            maxPullPerSecond * Time.deltaTime) * (0.35f + 0.65f * closeness);

        Vector3 axis = Vector3.Cross(playerCamera.forward, direction);
        if (axis.sqrMagnitude < 0.000001f)
            return look;
        axis.Normalize();

        // Decompose the pull into yaw/pitch look deltas. look.x rotates the
        // body (yaw, +right); look.y is subtracted from pitch (+looks down
        // in Euler terms, matching touch drag up = look up).
        float yawPull = Vector3.Dot(axis, Vector3.up) * pull;
        float pitchPull = -Vector3.Dot(axis, playerCamera.right) * pull;
        look.x += yawPull;
        look.y += pitchPull;
        return look;
    }

    private FPSDamageable FindAimAssistTarget()
    {
        Vector3 origin = playerCamera.position;
        Vector3 forward = playerCamera.forward;
        int ownTeam = NexusTeamMember.ResolveTeam(gameObject);
        float cone = aiming ? 7.5f : 5f;
        FPSDamageable best = null;
        float bestScore = float.MaxValue;

        System.Collections.Generic.IReadOnlyList<FPSDamageable> candidates =
            FPSDamageable.ActiveInstances;
        for (int i = 0; i < candidates.Count; i++)
        {
            FPSDamageable candidate = candidates[i];
            if (candidate == null || candidate.health <= 0 ||
                !candidate.gameObject.activeInHierarchy ||
                candidate.transform.IsChildOf(transform))
                continue;

            int candidateTeam = NexusTeamMember.ResolveTeam(candidate.gameObject);
            if (candidateTeam < 0 || (ownTeam >= 0 && candidateTeam == ownTeam))
                continue;

            Vector3 point = candidate.transform.position + Vector3.up * 1.05f;
            Vector3 delta = point - origin;
            float distance = delta.magnitude;
            if (distance < 1.5f || distance > 65f)
                continue;

            float angle = Vector3.Angle(forward, delta / distance);
            if (angle > cone)
                continue;

            // Line of sight: the first thing hit toward the chest must be
            // the candidate itself, so assist never works through cover.
            if (Physics.Raycast(origin, delta / distance, out RaycastHit hit,
                    distance + 0.2f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<FPSDamageable>() != candidate)
                continue;

            float score = angle + distance * 0.02f;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best;
    }

    private bool CanStandUp()
    {
        if (controller == null)
            return true;

        Vector3 scale = transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float height = Mathf.Max(standingHeight * Mathf.Abs(scale.y), radius * 2f);
        Vector3 center = transform.TransformPoint(standingCenter);
        Vector3 up = transform.up;
        Vector3 bottom = center - up * (height * 0.5f - radius);
        Vector3 top = center + up * (height * 0.5f - radius);

        int count = Physics.OverlapCapsuleNonAlloc(
            bottom, top, radius * 0.95f, standCheckResults,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        // If the buffer fills, fail safely rather than standing through geometry.
        if (count >= standCheckResults.Length)
            return false;

        for (int i = 0; i < count; i++)
        {
            Collider other = standCheckResults[i];
            if (other == null || other == controller || other.transform.IsChildOf(transform))
                continue;
            return false;
        }

        return true;
    }

    public void ApplyWeaponRecoil(float verticalKick, float horizontalKick)
    {
        recoilPitch = Mathf.Clamp(recoilPitch + Mathf.Max(0f, verticalKick), 0f, 7f);
        recoilYaw = Mathf.Clamp(recoilYaw + horizontalKick, -2.2f, 2.2f);
    }

    public void AddTrauma(float amount)
    {
        if (amount > 0f)
            trauma = Mathf.Clamp01(trauma + amount);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}

