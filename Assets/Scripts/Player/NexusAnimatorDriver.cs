using UnityEngine;

[DisallowMultipleComponent]
public class NexusAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private string speedParameter = "MoveSpeed";
    [SerializeField] private float smoothing = 10f;
    private float smoothedSpeed;

    public void SetTarget(Animator animator)
    {
        if (animator != null) targetAnimator = animator;
    }

    private void Awake()
    {
        // 338: corpo principal e o Animator da raiz (camo), nao o primeiro
        // filho (LowPoly verde duplicado).
        Animator rootAnimator = GetComponent<Animator>();
        if (rootAnimator != null && rootAnimator.runtimeAnimatorController != null)
            targetAnimator = rootAnimator;
        else if (targetAnimator == null) targetAnimator = GetComponentInChildren<Animator>();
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
        {
            // 339: teto abaixo do estado Run (>3). O clip de corrida do
            // operador virava o bot de cabeca para baixo no aparelho
            // (print 338); Walk acelerado le como corrida sem virar.
            targetAnimator.SetFloat(speedParameter, Mathf.Min(smoothedSpeed, 2.9f));
            targetAnimator.speed = smoothedSpeed > 0.1f
                ? Mathf.Clamp(smoothedSpeed / 2.6f, 1f, 1.7f) : 1f;
        }
    }
}