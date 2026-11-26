using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FPSPlayerController : MonoBehaviour
{
    [Header("Movement")] public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    [Header("Look")] public Transform playerCamera;
    public float mouseSensitivity = 0.08f;
    public float gamepadLookSensitivity = 140f;
    public float maxLookAngle = 85f;
    private CharacterController controller;
    private float verticalVelocity;
    private float pitch;
    [Header("Stealth & Footsteps")] public float crouchSpeed = 2.2f;
    public float walkNoiseRadius = 10f;
    public float sprintNoiseRadius = 24f;
    public float crouchNoiseRadius = 3f;
    private float footstepTimer;
    private float standingHeight = 1.8f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (playerCamera == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null) playerCamera = childCamera.transform;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        Touchscreen screen = Touchscreen.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        Vector2 look = Vector2.zero;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            look += mouse.delta.ReadValue() * mouseSensitivity;
        if (pad != null)
            look += pad.rightStick.ReadValue() * gamepadLookSensitivity * Time.deltaTime;
        if (screen != null) look += ReadTouchLook(screen);

        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        if (playerCamera != null) playerCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        transform.Rotate(Vector3.up * look.x);

        Vector2 moveInput = Vector2.zero;
        if (keyboard != null)
        {
            moveInput.x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            moveInput.y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        }
        if (pad != null) moveInput += pad.leftStick.ReadValue();
        if (screen != null) moveInput += ReadTouchMove(screen);
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        bool sprint = (keyboard != null && keyboard.leftShiftKey.isPressed) ||
                      (pad != null && pad.leftStickButton.isPressed);
        Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
        controller.Move(move * (sprint ? sprintSpeed : walkSpeed) * Time.deltaTime);

        bool jump = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                    (pad != null && pad.buttonSouth.wasPressedThisFrame) ||
                    (screen != null && TouchJumpPressed(screen));
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (controller.isGrounded && jump) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    Vector2 ReadTouchMove(Touchscreen screen)
    {
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed) continue;
            Vector2 p = touch.position.ReadValue();
            if (p.x < Screen.width * 0.42f && p.y < Screen.height * 0.72f)
            {
                Vector2 center = new Vector2(Screen.width * 0.18f, Screen.height * 0.22f);
                return Vector2.ClampMagnitude((p - center) / (Screen.height * 0.13f), 1f);
            }
        }
        return Vector2.zero;
    }

    Vector2 ReadTouchLook(Touchscreen screen)
    {
        Vector2 result = Vector2.zero;
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed) continue;
            Vector2 p = touch.position.ReadValue();
            if (p.x >= Screen.width * 0.42f && p.y > Screen.height * 0.28f &&
                touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Moved)
                result += touch.delta.ReadValue() * 0.12f;
        }
        return result;
    }

    bool TouchJumpPressed(Touchscreen screen)
    {
        foreach (var touch in screen.touches)
        {
            if (touch.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Began) continue;
            Vector2 p = touch.position.ReadValue();
            if (p.x > Screen.width * 0.72f && p.y < Screen.height * 0.28f) return true;
        }
        return false;
    }


void OnGUI()
    {
        if (!Application.isMobilePlatform) return;
        GUIStyle control = new GUIStyle(GUI.skin.box);
        control.fontSize = Mathf.Max(14, Screen.height / 48);
        control.alignment = TextAnchor.MiddleCenter;
        control.normal.textColor = Color.white;
        GUI.color = new Color(1f, 1f, 1f, 0.38f);
        float unit = Mathf.Min(Screen.width, Screen.height);
        float joy = unit * 0.16f;
        GUI.Box(new Rect(Screen.width * 0.18f - joy * 0.5f, Screen.height * 0.78f - joy * 0.5f, joy, joy), "MOVE", control);
        float fire = unit * 0.14f;
        GUI.Box(new Rect(Screen.width * 0.84f - fire * 0.5f, Screen.height * 0.48f - fire * 0.5f, fire, fire), "FIRE", control);
        float jump = unit * 0.12f;
        GUI.Box(new Rect(Screen.width * 0.84f - jump * 0.5f, Screen.height * 0.86f - jump * 0.5f, jump, jump), "JUMP", control);
        float reload = unit * 0.10f;
        GUI.Box(new Rect(Screen.width * 0.88f - reload * 0.5f, Screen.height * 0.12f - reload * 0.5f, reload, reload), "RELOAD", control);
        GUI.color = Color.white;
    }
}