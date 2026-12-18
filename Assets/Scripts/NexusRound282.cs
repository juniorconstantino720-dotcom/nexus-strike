using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 282 (Gilson tested 281): characters + updater polish, no haptics
/// (removed at call sites). Additive only: never deactivates player/camera/
/// bot GameObjects, only offending renderers. Fixes from prints: leftover
/// red capsule, floating nameplates, empty lobby pedestal, green blocky
/// knife. Existing systems (visuals, HUD, shop, modes, bots) are kept.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound282 : MonoBehaviour
{
    // CONGELADA na consolidacao 332: nao e instanciada desde a 285
    // (recriava procedural sobreposto). Nao reativar sem passar pelo
    // NexusBootstrap. Asset/codigo mantidos, nada deletado.
    public const bool Frozen332 = true;

    private float nextScanAt;
    private Material steelMat;
    private Material uniformMat;
    private Material vestMat;
    private Material skinMat;
    private Material darkMat;
    private GameObject lobbyFallback;

    private void Start()
    {
        Application.targetFrameRate = 60;
        steelMat = MakeMat(new Color(0.62f, 0.66f, 0.70f));
        uniformMat = MakeMat(new Color(0.30f, 0.34f, 0.26f));
        vestMat = MakeMat(new Color(0.16f, 0.20f, 0.18f));
        skinMat = MakeMat(new Color(0.72f, 0.54f, 0.42f));
        darkMat = MakeMat(new Color(0.08f, 0.09f, 0.10f));
        Scan();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 1f;
        Scan();
    }

    private void Scan()
    {
        HideRedCapsules();
        AlignPlates();
        FixKnife();
        EnsureLobbyCharacter();
    }

    private static Material MakeMat(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        return mat;
    }

    // Leftover plain red capsule (print): disable only that renderer.
    private static void HideRedCapsules()
    {
        MeshRenderer[] renderers =
            FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer r = renderers[i];
            if (r == null || !r.enabled)
                continue;
            MeshFilter filter = r.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                continue;
            if (!filter.sharedMesh.name.Contains("Capsule"))
                continue;
            if (r.transform.GetComponentInParent<NexusLobbyCharacter>() != null)
                continue;
            Material mat = r.sharedMaterial;
            if (mat == null)
                continue;
            Color c = Color.white;
            if (mat.HasProperty("_BaseColor"))
                c = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Color"))
                c = mat.GetColor("_Color");
            bool red = c.r > 0.45f && c.r > c.g * 1.8f && c.r > c.b * 1.8f;
            bool tall = r.bounds.size.y > 1.1f;
            if (red && tall)
                r.enabled = false;
        }
    }

    // Nameplates sat too high/floating: pin just above the helmet.
    private static void AlignPlates()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null)
                continue;
            Transform plate = bots[i].transform.Find("NEXUS_R12_Plate");
            if (plate == null)
                continue;
            plate.localPosition = new Vector3(0f, 1.96f, 0f);
            plate.localScale = Vector3.one * 0.85f;
        }
    }

    // Green blocky knife (print): steel blade material on knife visual.
    private void FixKnife()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != "NEXUS_Weapon_Knife")
                continue;
            MeshRenderer[] renderers = t.GetComponentsInChildren<MeshRenderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                MeshRenderer r = renderers[j];
                if (r == null || r.transform.name.Contains("Hands"))
                    continue;
                Material mat = r.sharedMaterial;
                if (mat == null)
                    continue;
                Color c = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    c = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    c = mat.GetColor("_Color");
                if (c.g > 0.35f && c.g > c.r * 1.6f)
                {
                    r.sharedMaterial = steelMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }
    }

    // Lobby pedestal empty (print): if no operator model is visible, put a
    // procedural soldier on the pedestal, parented to the camera like it.
    private void EnsureLobbyCharacter()
    {
        NexusLobbyUI lobby = NexusLobbyUI.Instance;
        Camera cam = Camera.main;
        if (lobby == null || !lobby.IsVisible || cam == null)
        {
            if (lobbyFallback != null)
                lobbyFallback.SetActive(false);
            return;
        }
        GameObject operatorModel = GameObject.Find("NEXUS_Lobby_Operator_Model");
        bool operatorVisible = operatorModel != null &&
            operatorModel.GetComponentsInChildren<Renderer>(false).Length > 0;
        if (operatorVisible)
        {
            if (lobbyFallback != null)
                lobbyFallback.SetActive(false);
            return;
        }
        if (lobbyFallback == null)
        {
            lobbyFallback = new GameObject("NEXUS_R282_Lobby_Soldier");
            lobbyFallback.transform.SetParent(cam.transform, false);
            BuildSoldier(lobbyFallback.transform);
        }
        lobbyFallback.SetActive(true);
        lobbyFallback.transform.localPosition = new Vector3(0f, -1.38f, 3.38f);
        lobbyFallback.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        lobbyFallback.transform.localScale = Vector3.one * 0.92f;
    }

    private void BuildSoldier(Transform s)
    {
        Part(s, new Vector3(-0.12f, 0.46f, 0f), new Vector3(0.16f, 0.92f, 0.19f), uniformMat);
        Part(s, new Vector3(0.12f, 0.46f, 0f), new Vector3(0.16f, 0.92f, 0.19f), uniformMat);
        Part(s, new Vector3(-0.12f, 0.05f, 0.04f), new Vector3(0.17f, 0.10f, 0.28f), darkMat);
        Part(s, new Vector3(0.12f, 0.05f, 0.04f), new Vector3(0.17f, 0.10f, 0.28f), darkMat);
        Part(s, new Vector3(0f, 1.20f, 0f), new Vector3(0.42f, 0.52f, 0.26f), uniformMat);
        Part(s, new Vector3(0f, 1.24f, 0.03f), new Vector3(0.44f, 0.38f, 0.30f), vestMat);
        Part(s, new Vector3(-0.30f, 1.16f, 0.10f), new Vector3(0.13f, 0.58f, 0.15f), uniformMat);
        Part(s, new Vector3(0.30f, 1.16f, 0.10f), new Vector3(0.13f, 0.58f, 0.15f), uniformMat);
        Part(s, new Vector3(0f, 1.62f, 0f), new Vector3(0.24f, 0.28f, 0.24f), skinMat);
        Part(s, new Vector3(0f, 1.77f, -0.01f), new Vector3(0.30f, 0.13f, 0.32f), vestMat);
        Part(s, new Vector3(0.10f, 1.28f, 0.42f), new Vector3(0.07f, 0.12f, 0.72f), darkMat);
    }

    private static void Part(Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "NEXUS_R282_Part";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        Collider col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
