using UnityEngine;

[DisallowMultipleComponent]
public sealed class NexusWorldBoundsGuard : MonoBehaviour
{
    [SerializeField] private float horizontalLimit = 102f;
    [SerializeField] private float minimumHeight = -4f;
    [SerializeField] private float maximumHeight = 90f;
    [SerializeField] private float safeInteriorLimit = 98.5f;

    private CharacterController characterController;
    private Vector3 lastSafePosition;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        lastSafePosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 position = transform.position;
        bool outside = position.y < minimumHeight ||
                       position.y > maximumHeight ||
                       Mathf.Abs(position.x) > horizontalLimit ||
                       Mathf.Abs(position.z) > horizontalLimit;

        if (!outside)
        {
            // Only record positions inside the actual playable interior.
            // A character falling beyond the fence must not overwrite its last safe point.
            if (position.y >= -0.5f &&
                Mathf.Abs(position.x) <= safeInteriorLimit &&
                Mathf.Abs(position.z) <= safeInteriorLimit)
            {
                lastSafePosition = position;
            }
            return;
        }

        Vector3 destination = lastSafePosition;
        if (destination.y < 0f)
            destination.y = 0f;

        bool controllerWasEnabled = characterController != null && characterController.enabled;
        if (controllerWasEnabled)
            characterController.enabled = false;

        transform.position = destination;

        if (controllerWasEnabled)
            characterController.enabled = true;

        Debug.LogWarning("[NEXUS STRIKE] World bounds guard restored " + name + " to safe ground.");
    }
}
