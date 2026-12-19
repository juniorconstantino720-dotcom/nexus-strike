using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Round 284 (prints build 286 + Gilson: bots/jogadores devem usar o
/// MESMO personagem que estava antigamente no lobby).
///
/// Causa raiz: bots e lobby sempre nasceram do mesmo botPrefab
/// (NexusBotMatchSpawner.BotPrefab, instanciado no lobby como
/// NEXUS_Lobby_Operator_Model). O personagem original foi "tirado" pelas
/// camadas procedurais: a rodada 8 escondia os renderers do prefab quando
/// ele tinha menos de 4 renderers (modelo real com poucos renderers) e
/// construia um soldado de cubos; a rodada 283 escondia esse soldado e
/// construia outro, sem nunca religar o modelo original. No lobby, o
/// fallback da rodada 282 ficava na layer 0, mas a camera do lobby so
/// renderiza a layer 5 (cullingMask), entao o pedestal ficava vazio.
///
/// Esta camada RESTAURA o personagem original (nao inventa outro):
///  - bots: religa os renderers originais do prefab + Animator, esconde
///    apenas os soldados procedurais R8/R283 e o detalhe R12;
///  - lobby: religa o operador original na layer 5 e esconde o fallback;
///  - retangulos pretos nos predios viram vidro azul;
///  - maos/luvas do viewmodel nao sao pintadas pela skin (pistola verde
///    estranha no print) e a pistola sobe pra posicao visivel;
///  - sombra mais curta pra segurar 60 FPS.
/// Aditivo: nunca desativa player/camera/bot, sem vibracao.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound284 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao e mais instanciada; essencial
    // absorvido nos donos (Visuals/AssetDressing/Competitive/BotSpawner/
    // LobbyCharacter/WeaponSystem). Nada deletado.
    public const bool Frozen337 = true;
    private const int LobbyLayer = 5;
    private float nextScanAt;
    private Material glassMat;
    private Material gloveMat;
    private Material sleeveMat;

    private void Start()
    {
        if (Frozen337) { enabled = false; return; } // 337
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = Mathf.Min(QualitySettings.shadowDistance, 32f);
        glassMat = MakeMat(new Color(0.32f, 0.52f, 0.72f));
        gloveMat = MakeMat(new Color(0.16f, 0.17f, 0.16f));
        sleeveMat = MakeMat(new Color(0.30f, 0.34f, 0.27f));
        Scan();
    }

    private void Update()
    {
        if (Frozen337) return; // 337
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 0.5f;
        Scan();
    }

    private void Scan()
    {
        RestoreOriginalCharacters();
        RestoreLobbyOperator();
        FixBlackRectangles();
        FixViewmodel();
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
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.35f);
        return mat;
    }

    private static bool IsProcedural(Transform t)
    {
        while (t != null)
        {
            string n = t.name;
            if (n == "NEXUS_R8_Soldier" || n == "NEXUS_R283_Soldier" ||
                n == "NEXUS_R12_Detail" || n == "NEXUS_R282_Lobby_Soldier")
                return true;
            t = t.parent;
        }
        return false;
    }

    // Bots/jogadores: o personagem original do prefab (o mesmo do lobby)
    // volta a ser o visual; os soldados procedurais somem.
    private static void RestoreOriginalCharacters()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null)
                continue;
            Transform root = bots[i].transform;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            int original = 0;
            for (int j = 0; j < renderers.Length; j++)
            {
                Renderer r = renderers[j];
                if (r == null)
                    continue;
                string n = r.transform.name;
                if (n.StartsWith("NEXUS_R12_Plate"))
                    continue; // nameplate continua
                if (IsProcedural(r.transform))
                {
                    r.enabled = false;
                }
                else
                {
                    r.enabled = true;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    original++;
                }
            }
            // Sem modelo original nao ha o que restaurar: nao deixa o bot
            // invisivel, religa o procedural nesse caso extremo.
            if (original == 0)
            {
                for (int j = 0; j < renderers.Length; j++)
                    if (renderers[j] != null &&
                        !renderers[j].transform.name.StartsWith("NEXUS_R12_Plate"))
                        renderers[j].enabled = true;
                continue;
            }
            Animator[] animators = root.GetComponentsInChildren<Animator>(true);
            for (int j = 0; j < animators.Length; j++)
                if (animators[j] != null)
                    animators[j].enabled = true;
        }
    }

    // Lobby: operador original visivel no pedestal (layer 5, que e a
    // unica que a camera do lobby renderiza); fallback procedural some.
    private static void RestoreLobbyOperator()
    {
        GameObject fallback = GameObject.Find("NEXUS_R282_Lobby_Soldier");
        if (fallback != null)
        {
            Renderer[] fr = fallback.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < fr.Length; i++)
                if (fr[i] != null)
                    fr[i].enabled = false;
        }
        GameObject model = GameObject.Find("NEXUS_Lobby_Operator_Model");
        if (model == null)
            return;
        Transform[] all = model.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i] != null)
                all[i].gameObject.layer = LobbyLayer;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            renderers[i].enabled = true;
            renderers[i].shadowCastingMode = ShadowCastingMode.Off;
        }
        Animator[] animators = model.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
            if (animators[i] != null)
                animators[i].enabled = true;
    }

    // Retangulos pretos grandes nos predios: planos finos escuros viram
    // vidro azul em vez de buraco preto (collider/gameplay intactos).
    private void FixBlackRectangles()
    {
        MeshRenderer[] renderers =
            FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer r = renderers[i];
            if (r == null || !r.enabled)
                continue;
            Transform t = r.transform;
            if (t.GetComponentInParent<NexusBotAI>() != null)
                continue;
            if (t.GetComponentInParent<FPSPlayerController>() != null)
                continue;
            if (t.GetComponentInParent<FPSWeapon>() != null)
                continue;
            if (t.GetComponentInParent<Camera>() != null)
                continue;
            string n = t.name;
            if (n.StartsWith("NEXUS_R") || n.StartsWith("Dressing_") ||
                n.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;
            Bounds b = r.bounds;
            Vector3 size = b.size;
            float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float wide = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (thin > 0.25f || wide < 2f || size.y < 1.2f || b.center.y < 1.5f)
                continue;
            Material m = r.sharedMaterial;
            if (m == null)
                continue;
            Color c = m.HasProperty("_BaseColor")
                ? m.GetColor("_BaseColor") : m.color;
            float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            bool named = n.IndexOf("Window", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Plane", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Panel", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Quad", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (lum < 0.18f || named)
            {
                r.sharedMaterial = glassMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }

    // Viewmodel: skin nao pinta mao/luva/manga; pistola em posicao
    // visivel com as maos segurando (print: so um bloco verde no canto).
    private void FixViewmodel()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Transform[] all = cam.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || !t.name.StartsWith("NEXUS_Weapon_"))
                continue;
            if (!t.gameObject.activeInHierarchy)
                continue;
            if (t.name == "NEXUS_Weapon_Pistol")
                t.localPosition = new Vector3(-0.015f, 0.035f, 0.04f);
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                Renderer r = renderers[j];
                if (r == null)
                    continue;
                r.enabled = true;
                r.shadowCastingMode = ShadowCastingMode.Off;
                string n = r.transform.name;
                if (n.Contains("Glove") || n.Contains("Hand"))
                    r.sharedMaterial = gloveMat;
                else if (n.Contains("Sleeve"))
                    r.sharedMaterial = sleeveMat;
            }
        }
    }
}
