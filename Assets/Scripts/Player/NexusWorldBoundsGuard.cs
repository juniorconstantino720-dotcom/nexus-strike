using UnityEngine;

[DisallowMultipleComponent]
public sealed class NexusWorldBoundsGuard : MonoBehaviour
{
    [Header("Playable Area")]
    [SerializeField, Min(1f)] private float horizontalLimit = 99f;
    [SerializeField] private float minimumHeight = -4f;
    [SerializeField] private float maximumHeight = 90f;
    [SerializeField, Min(1f)] private float safeInteriorLimit = 98.5f;

    private CharacterController characterController;
    private Vector3 lastSafePosition;

    private void OnValidate()
    {
        horizontalLimit = Mathf.Max(1f, horizontalLimit);
        safeInteriorLimit = Mathf.Clamp(safeInteriorLimit, 1f, Mathf.Max(1f, horizontalLimit - 0.5f));
        maximumHeight = Mathf.Max(minimumHeight + 1f, maximumHeight);
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        lastSafePosition = transform.position;

        // Never keep an invalid initial position as the recovery point.
        if (Mathf.Abs(lastSafePosition.x) > safeInteriorLimit ||
            Mathf.Abs(lastSafePosition.z) > safeInteriorLimit ||
            lastSafePosition.y < -0.5f ||
            lastSafePosition.y > maximumHeight)
        {
            lastSafePosition.x = Mathf.Clamp(lastSafePosition.x, -safeInteriorLimit, safeInteriorLimit);
            lastSafePosition.z = Mathf.Clamp(lastSafePosition.z, -safeInteriorLimit, safeInteriorLimit);
            lastSafePosition.y = Mathf.Clamp(lastSafePosition.y, 0f, maximumHeight);
        }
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
            // Keep a recovery point well inside the collision perimeter.
            // This also protects against a missed collision or a physics edge case.
            if (position.y >= -0.5f &&
                position.y <= maximumHeight &&
                Mathf.Abs(position.x) <= safeInteriorLimit &&
                Mathf.Abs(position.z) <= safeInteriorLimit)
            {
                lastSafePosition = position;
            }

            return;
        }

        Vector3 destination = lastSafePosition;
        destination.y = Mathf.Max(0f, destination.y);

        bool controllerWasEnabled = characterController != null && characterController.enabled;
        if (controllerWasEnabled)
            characterController.enabled = false;

        transform.position = destination;

        if (controllerWasEnabled)
            characterController.enabled = true;

        Debug.LogWarning("[NEXUS STRIKE] World bounds guard restored " + name + " to safe ground.");
    }
}
