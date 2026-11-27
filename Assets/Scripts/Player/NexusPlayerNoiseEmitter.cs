using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class NexusPlayerNoiseEmitter : MonoBehaviour
{
    [Header("Footstep hearing radii")]
    [SerializeField] private float walkRadius = 10f;
    [SerializeField] private float sprintRadius = 24f;
    [SerializeField] private float crouchRadius = 3f;
    [SerializeField] private float walkInterval = 0.48f;
    [SerializeField] private float sprintInterval = 0.30f;
    [SerializeField] private float crouchInterval = 0.72f;
    [Header("Crouch")]
    [SerializeField] private float crouchSpeed = 2.2f;
    [SerializeField] private float crouchHeightMultiplier = 0.62f;

    private CharacterController controller;
    private FPSPlayerController movement;
    private float standingHeight;
    private float standingSpeed;
    
    private Vector3 previousPosition;
private float footstepTimer;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<FPSPlayerController>();
        
        previousPosition = transform.position;
standingHeight = controller.height;
        if (movement != null) standingSpeed = movement.walkSpeed;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool crouching = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed);
        bool sprinting = keyboard != null && keyboard.leftShiftKey.isPressed && !crouching;

        float wantedHeight = crouching ? standingHeight * crouchHeightMultiplier : standingHeight;
        controller.height = Mathf.Lerp(controller.height, wantedHeight, 12f * Time.deltaTime);
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
        if (movement != null)
            movement.walkSpeed = crouching ? crouchSpeed : standingSpeed;

        Vector3 frameDelta = transform.position - previousPosition;
        previousPosition = transform.position;
        Vector3 planarVelocity = new Vector3(frameDelta.x, 0f, frameDelta.z) / Mathf.Max(Time.deltaTime, 0.0001f);
        if (!controller.isGrounded || planarVelocity.magnitude < 0.25f)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer -= Time.deltaTime;
        if (footstepTimer > 0f) return;

        float radius = crouching ? crouchRadius : (sprinting ? sprintRadius : walkRadius);
        string kind = crouching ? "crouch_step" : (sprinting ? "sprint_step" : "footstep");
        NexusNoiseSystem.Emit(transform.position, radius, transform, kind);
        footstepTimer = crouching ? crouchInterval : (sprinting ? sprintInterval : walkInterval);
    }
}