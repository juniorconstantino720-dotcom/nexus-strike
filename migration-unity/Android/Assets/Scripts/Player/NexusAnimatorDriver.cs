using UnityEngine;

[DisallowMultipleComponent]
public class NexusAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private string speedParameter = "MoveSpeed";
    [SerializeField] private float smoothing = 10f;
    private float smoothedSpeed;

    private void Awake()
    {
        if (targetAnimator == null) targetAnimator = GetComponentInChildren<Animator>();
        if (characterController == null) characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled) return;
        float speed = characterController != null
            ? new Vector3(characterController.velocity.x, 0f, characterController.velocity.z).magnitude
            : 0f;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        if (targetAnimator.runtimeAnimatorController != null)
            targetAnimator.SetFloat(speedParameter, smoothedSpeed);
    }
}