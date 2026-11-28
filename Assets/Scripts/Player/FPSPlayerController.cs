using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FPSPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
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

    [Header("Crouch")]
    [SerializeField] private float crouchHeightMultiplier = 0.62f;
    [SerializeField] private float crouchCameraDrop = 0.38f;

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

    public bool IsCrouching => crouching;
    public bool IsAiming => aiming;
    public bool IsSprinting => sprinting;
    public bool IsMoving => planarVelocity.sqrMagnitude > 0.04f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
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

        if (!Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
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

        if ((keyboard != null && (keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame)) ||
            NexusMobileControls.CrouchPressed(screen))
            crouching = !crouching;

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

        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.Euler(pitch - recoilPitch, 0f, 0f);
            Vector3 cameraPosition = cameraStartLocalPosition;
            if (crouching)
                cameraPosition.y -= crouchCameraDrop;
            playerCamera.localPosition = Vector3.Lerp(
                playerCamera.localPosition, cameraPosition, 14f * Time.deltaTime);
        }

        transform.Rotate(Vector3.up * (look.x + recoilYaw), Space.Self);
        recoilPitch = Mathf.MoveTowards(recoilPitch, 0f, 20f * Time.deltaTime);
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

        sprinting = !crouching && moveInput.y > 0.15f &&
                    ((keyboard != null && keyboard.leftShiftKey.isPressed) ||
                     (pad != null && pad.leftStickButton.isPressed));

        float speed = crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
        Vector3 desiredVelocity = (transform.right * moveInput.x + transform.forward * moveInput.y) * speed;
        planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, acceleration * Time.deltaTime);
        if (moveInput.sqrMagnitude < 0.001f)
            planarVelocity = Vector3.MoveTowards(planarVelocity, Vector3.zero, acceleration * 1.35f * Time.deltaTime);

        bool jump = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                    (pad != null && pad.buttonSouth.wasPressedThisFrame) ||
                    NexusMobileControls.JumpPressed(screen);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        if (controller.isGrounded && jump && !crouching)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (viewCamera != null)
        {
            float wantedFov = aiming ? aimFieldOfView : normalFieldOfView;
            viewCamera.fieldOfView = Mathf.Lerp(
                viewCamera.fieldOfView, wantedFov, aimTransitionSpeed * Time.deltaTime);
        }
    }

    public void ApplyWeaponRecoil(float verticalKick, float horizontalKick)
    {
        recoilPitch = Mathf.Clamp(recoilPitch + Mathf.Max(0f, verticalKick), 0f, 7f);
        recoilYaw = Mathf.Clamp(recoilYaw + horizontalKick, -2.2f, 2.2f);
    }
}

