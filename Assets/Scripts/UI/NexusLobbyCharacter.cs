using UnityEngine;

/// <summary>
/// Shows a live 3D operator in the lobby, like the reference tactical shooters.
/// Uses the existing soldier prefab; no new imported assets required.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusLobbyCharacter : MonoBehaviour
{
    private GameObject model;
    private Transform pivot;
    private bool shown;
    private float phase;

    public bool IsShown => shown;

    public void Show()
    {
        if (shown)
            return;
        shown = true;
        phase = 0f;

        Camera camera = Camera.main;
        if (camera == null)
            return;

        NexusBotMatchSpawner spawner = FindObjectOfType<NexusBotMatchSpawner>();
        GameObject prefab = spawner != null ? spawner.BotPrefab : null;
        if (prefab == null)
            return;

        pivot = new GameObject("NEXUS_Lobby_Operator").transform;
        pivot.SetParent(transform, false);

        model = Instantiate(prefab, pivot);
        model.name = "NEXUS_Lobby_Operator_Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        MonoBehaviour[] behaviours = model.GetComponentsInChildren<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is NexusBotAI || behaviours[i] is FPSPlayerController ||
                behaviours[i] is FPSWeapon || behaviours[i] is NexusPlayerHealth ||
                behaviours[i] is CharacterController)
                behaviours[i].enabled = false;
        }

        Collider[] colliders = model.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        PositionInFrontOf(camera);
    }

    public void Hide()
    {
        shown = false;
        if (pivot != null)
            Destroy(pivot.gameObject);
        pivot = null;
        model = null;
    }

    private void PositionInFrontOf(Camera camera)
    {
        if (pivot == null || camera == null)
            return;
        Vector3 target = camera.transform.position + camera.transform.forward * 4.2f + Vector3.down * 1.35f;
        pivot.position = target;
        pivot.rotation = Quaternion.Euler(0f, camera.transform.eulerAngles.y + 180f, 0f);
        float scale = Mathf.Clamp(Camera.main.fieldOfView / 65f, 0.85f, 1.35f);
        pivot.localScale = Vector3.one * scale;
    }

    private void Update()
    {
        if (!shown || pivot == null)
            return;
        phase += Time.unscaledDeltaTime;
        pivot.localRotation = Quaternion.Euler(
            0f, 180f + Mathf.Sin(phase * 0.55f) * 5f, Mathf.Sin(phase * 0.7f) * 0.6f);
    }

    private void OnDestroy()
    {
        Hide();
    }
}
