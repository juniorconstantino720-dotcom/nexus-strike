using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 306 (video Gilson 2026-12-16: lobby ainda piscando com disco
/// branco gigante, painel atras e operador de costas; gameplay com
/// modelo verde gigante e maos flutuando). "Da pra melhorar bem mais,
/// capricha."
///
/// O lobby foi refeito limpo no NexusLobbyCharacter (sem painel, sem
/// disco/pedestal/aneis, sem particulas, camera parada, operador de
/// frente). Esta camada, rodando por ultimo, garante que nenhuma
/// camada antiga recrie/religue essas pecas, mantem o visual Meshy
/// das armas sem o procedural verde ressuscitar por cima, esconde
/// renderers verdes gigantes fora de escala no mapa e segura o FPS.
/// Sem login/assinatura/vibracao, sem copiar IP.
/// </summary>
[DefaultExecutionOrder(32000)]
[DisallowMultipleComponent]
public sealed class NexusRound306 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextScanAt;
    private bool tuned;

    private static readonly string[] LobbyJunk =
    {
        "NEXUS_Lobby_Backdrop", "NEXUS_Lobby_Pedestal",
        "NEXUS_Lobby_Pedestal_Cyan_Ring", "NEXUS_Lobby_Pedestal_Orange_Ring",
        "NEXUS_Lobby_Floor_Shadow", "NEXUS_Lobby_Ambient_Particles",
        "R304_LobbyStage"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound306>() == null)
        {
            GameObject go = new GameObject("NexusRound306");
            go.AddComponent<NexusRound306>();
        }
    }

    private void LateUpdate()
    {
        CleanLobby();
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 3f; // 309: scan raro, sem hitch
        if (!tuned)
        {
            tuned = true;
            TunePerformance();
        }
        KeepMeshyWeaponsClean();
        HideGiantGreen();
    }

    // Todo frame, barato: se alguma camada antiga recriar disco/painel
    // do lobby, ele some no mesmo frame, sem piscar.
    private static void CleanLobby()
    {
        for (int i = 0; i < LobbyJunk.Length; i++)
        {
            GameObject junk = GameObject.Find(LobbyJunk[i]);
            if (junk != null && junk.activeSelf)
                junk.SetActive(false);
        }
    }

    private static void TunePerformance()
    {
        if (Application.targetFrameRate < 60)
            Application.targetFrameRate = 60;
        QualitySettings.shadowDistance =
            Mathf.Min(QualitySettings.shadowDistance, 26f);
        QualitySettings.shadowResolution =
            UnityEngine.ShadowResolution.Low;
    }

    // Arma com Meshy: filhos procedurais antigos (rifle verde/blocado)
    // ficam desligados de vez; so Meshy + props de animacao aparecem.
    private static void KeepMeshyWeaponsClean()
    {
        FPSWeapon weapon = FindAnyObjectByType<FPSWeapon>();
        if (weapon == null)
            return;
        for (int c = 0; c < weapon.transform.childCount; c++)
        {
            Transform visual = weapon.transform.GetChild(c);
            if (!visual.name.StartsWith("NEXUS_Weapon_"))
                continue;
            bool hasMeshy = false;
            for (int i = 0; i < visual.childCount; i++)
                if (visual.GetChild(i).name.StartsWith("NEXUS_Meshy_"))
                    hasMeshy = true;
            if (!hasMeshy)
                continue;
            for (int i = 0; i < visual.childCount; i++)
            {
                Transform child = visual.GetChild(i);
                if (child.name.StartsWith("NEXUS_Meshy_") ||
                    child.name.StartsWith("R304_"))
                    continue;
                if (child.gameObject.activeSelf)
                    child.gameObject.SetActive(false);
            }
        }
    }

    // Modelo verde gigante fora de escala visto no video (maior que um
    // predio, no meio da rua): renderer verde dominante com bounds
    // enormes some. Arvores/props normais tem bounds pequenos e ficam.
    private static void HideGiantGreen()
    {
        Renderer[] renderers =
            FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled)
                continue;
            Vector3 size = r.bounds.size;
            if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 4.5f)
                continue;
            string n = r.transform.name;
            if (n.StartsWith("NEXUS_Lobby") || n.StartsWith("NEXUS_Weapon") ||
                n.StartsWith("NEXUS_Meshy"))
                continue;
            Material m = r.sharedMaterial;
            if (m == null || m.mainTexture != null)
                continue;
            Color c = m.HasProperty("_BaseColor")
                ? m.GetColor("_BaseColor")
                : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
            if (c.g > 0.45f && c.g > c.r * 1.35f && c.g > c.b * 1.35f)
                r.enabled = false;
        }
    }
}
