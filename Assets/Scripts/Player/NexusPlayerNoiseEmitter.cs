using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class NexusPlayerNoiseEmitter : MonoBehaviour
{
    [Header("Footstep hearing radii")]
    [SerializeField] private float walkRadius = 10f;
    [SerializeField] private float sprintRadius = 24f;
    [SerializeField] private float silentWalkRadius = 4.5f;
    [SerializeField] private float crouchRadius = 3f;
    [SerializeField] private float walkInterval = 0.48f;
    [SerializeField] private float sprintInterval = 0.30f;
    [SerializeField] private float silentWalkInterval = 0.62f;
    [SerializeField] private float crouchInterval = 0.72f;

    private CharacterController controller;
    private FPSPlayerController movement;
    private float footstepTimer;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<FPSPlayerController>();
    }

    private void Update()
    {
        if (controller == null || !controller.enabled || !controller.isGrounded)
            return;

        Vector3 velocity = controller.velocity;
        velocity.y = 0f;
        if (velocity.magnitude < 0.35f)
        {
            footstepTimer = 0f;
            return;
        }

        bool crouching = movement != null && movement.IsCrouching;
        bool sprinting = movement != null && movement.IsSprinting;
        bool silentWalking = movement != null && movement.IsSilentWalking;
        footstepTimer -= Time.deltaTime;
        if (footstepTimer > 0f)
            return;

        float radius = crouching ? crouchRadius :
            (silentWalking ? silentWalkRadius : (sprinting ? sprintRadius : walkRadius));
        string kind = crouching ? "crouch_step" :
            (silentWalking ? "silent_step" : (sprinting ? "sprint_step" : "footstep"));
        NexusNoiseSystem.Emit(transform.position, radius, transform, kind);
        NexusGameAudio.PlayFootstep(transform.position,
            crouching ? 0.18f : (sprinting ? 0.65f : (silentWalking ? 0.22f : 0.42f)));
        footstepTimer = crouching ? crouchInterval :
            (silentWalking ? silentWalkInterval : (sprinting ? sprintInterval : walkInterval));
    }
}
