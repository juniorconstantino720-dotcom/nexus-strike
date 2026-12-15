using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Modelos Meshy (gerados pelo Gilson, plano gratuito CC BY 4.0 - credito:
/// Meshy) integrados ao Nexus Strike. Os GLB originais eram densos demais
/// para celular (pistola 261k faces); foram decimados fora do jogo
/// (pistola 12k, AWP 10k, SMG 12k, maos 14k, soldado 16k faces, textura
/// baseColor 1024) e viajam como base64 em Resources/Meshy/*.txt porque o
/// fluxo de push do projeto so aceita texto. Em runtime o glTFast
/// (com.unity.cloud.gltfast, ja no manifest) carrega os bytes.
///
/// Armas Meshy substituem o visual procedural da pistola/AWP/SMG com as
/// maos/antebracos segurando; o soldado Meshy vira o operador do lobby.
/// Bots continuam com o personagem original animado (o soldado Meshy nao
/// tem rig/animacao; nos bots ele deslizaria estatico). Qualquer falha de
/// carga mantem o visual anterior intacto (fallback). Nao toca
/// assinatura/login/gameplay, sem vibracao.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusMeshyAssets : MonoBehaviour
{
    // Mantem os imports vivos: materiais/texturas pertencem ao GltfImport.
    private static readonly List<GltfImport> Imports = new List<GltfImport>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindAnyObjectByType<NexusMeshyAssets>() == null)
        {
            GameObject go = new GameObject("NexusMeshyAssets");
            go.AddComponent<NexusMeshyAssets>();
        }
    }

    private async void Start()
    {
        try
        {
            await IntegrateAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning("NEXUS Meshy: integracao falhou, mantendo visuais atuais. " + e.Message);
        }
    }

    private async Task IntegrateAsync()
    {
        // Espera o sistema de armas montar os visuais (Awake dele roda no
        // mesmo frame, mas o lobby pode nascer depois).
        GameObject pistol = null;
        GameObject sniper = null;
        GameObject smg = null;
        for (int i = 0; i < 40 && (pistol == null || sniper == null || smg == null); i++)
        {
            FPSWeapon weapon = FindAnyObjectByType<FPSWeapon>();
            if (weapon != null)
            {
                if (pistol == null) pistol = FindChild(weapon.transform, "NEXUS_Weapon_Pistol");
                if (sniper == null) sniper = FindChild(weapon.transform, "NEXUS_Weapon_Sniper");
                if (smg == null) smg = FindChild(weapon.transform, "NEXUS_Weapon_SMG");
            }
            if (pistol == null || sniper == null || smg == null)
                await Task.Delay(250);
        }

        GltfImport hands = await LoadAsync("maos-fps");

        if (pistol != null)
            await AttachWeaponAsync(pistol, "pistola", 0.34f,
                new Vector3(0f, -0.02f, 0.16f), hands, new Vector3(0f, -0.13f, 0.02f));
        if (smg != null)
            await AttachWeaponAsync(smg, "smg", 0.72f,
                new Vector3(0f, -0.01f, 0.20f), hands, new Vector3(0f, -0.13f, 0.04f));
        if (sniper != null)
            await AttachWeaponAsync(sniper, "awp", 1.05f,
                new Vector3(0f, 0f, 0.30f), hands, new Vector3(0f, -0.13f, 0.06f));

        await AttachLobbySoldierAsync();
        Debug.Log("NEXUS Meshy: modelos integrados (pistola/AWP/SMG/maos/lobby).");
    }

    private static async Task<GltfImport> LoadAsync(string resourceName)
    {
        TextAsset asset = Resources.Load<TextAsset>("Meshy/" + resourceName);
        if (asset == null || string.IsNullOrEmpty(asset.text))
        {
            Debug.LogWarning("NEXUS Meshy: recurso ausente " + resourceName);
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(asset.text);
        }
        catch (Exception e)
        {
            Debug.LogWarning("NEXUS Meshy: base64 invalido " + resourceName + " " + e.Message);
            return null;
        }

        GltfImport gltf = new GltfImport();
        bool ok = await gltf.Load(bytes, new Uri("https://nexus.local/" + resourceName + ".glb"));
        if (!ok)
        {
            Debug.LogWarning("NEXUS Meshy: glTFast recusou " + resourceName);
            return null;
        }
        Imports.Add(gltf);
        return gltf;
    }

    private static async Task<GameObject> InstantiateAsync(
        GltfImport gltf, Transform parent, string holderName)
    {
        if (gltf == null || parent == null)
            return null;
        GameObject holder = new GameObject(holderName);
        holder.transform.SetParent(parent, false);
        bool ok = await gltf.InstantiateMainSceneAsync(holder.transform);
        if (!ok || holder.GetComponentsInChildren<Renderer>(true).Length == 0)
        {
            UnityEngine.Object.Destroy(holder);
            return null;
        }
        return holder;
    }

    private async Task AttachWeaponAsync(
        GameObject visual, string resourceName, float targetLength,
        Vector3 centerOffset, GltfImport hands, Vector3 handsCenter)
    {
        GltfImport gltf = await LoadAsync(resourceName);
        if (gltf == null)
            return;

        bool wasActive = visual.activeSelf;
        visual.SetActive(true);
        try
        {
            GameObject holder = await InstantiateAsync(
                gltf, visual.transform, "NEXUS_Meshy_" + resourceName);
            if (holder == null)
                return;

            // Modelos Meshy: cano em -X no glTF; o glTFast espelha X, logo
            // no Unity o cano fica em +X. Girar -90 em Y aponta o cano
            // para +Z (frente do viewmodel), mira para cima.
            holder.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            FitToLength(holder, targetLength);
            CenterOn(holder, visual.transform, centerOffset);
            TuneRenderers(holder, false);

            if (hands != null)
            {
                GameObject handsHolder = await InstantiateAsync(
                    hands, visual.transform, "NEXUS_Meshy_Maos");
                if (handsHolder != null)
                {
                    // Maos nascem alcancando o espectador (maos +Y/-Z,
                    // cotovelos -Y/+Z); 180 em Y poe maos para frente
                    // (+Z, segurando) e cotovelos para tras/baixo.
                    handsHolder.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    handsHolder.transform.localScale = Vector3.one * 0.26f;
                    CenterOn(handsHolder, visual.transform, handsCenter);
                    TuneRenderers(handsHolder, false);
                }
            }

            // So depois do Meshy pronto: desliga os filhos antigos
            // (procedural/Pistol2/luvas) inteiros, para nenhuma camada
            // que religa renderers ressuscitar o visual blocado por cima.
            for (int i = visual.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = visual.transform.GetChild(i);
                if (!child.name.StartsWith("NEXUS_Meshy_"))
                    child.gameObject.SetActive(false);
            }
        }
        finally
        {
            visual.SetActive(wasActive);
        }
    }

    private async Task AttachLobbySoldierAsync()
    {
        GameObject model = null;
        for (int i = 0; i < 40 && model == null; i++)
        {
            model = GameObject.Find("NEXUS_Lobby_Operator_Model");
            if (model == null)
                await Task.Delay(250);
        }
        if (model == null)
            return;

        GltfImport gltf = await LoadAsync("soldado-fps");
        if (gltf == null)
            return;

        bool wasActive = model.activeSelf;
        model.SetActive(true);
        try
        {
            Bounds original = WorldBounds(model);
            GameObject holder = await InstantiateAsync(
                gltf, model.transform, "NEXUS_Meshy_Soldado");
            if (holder == null)
                return;

            Bounds bounds = WorldBounds(holder);
            if (bounds.size.y < 0.01f)
            {
                UnityEngine.Object.Destroy(holder);
                return;
            }
            float targetHeight = original.size.y > 0.5f
                ? Mathf.Clamp(original.size.y, 1.55f, 1.95f)
                : 1.80f;
            float scale = targetHeight / bounds.size.y;
            holder.transform.localScale = Vector3.one * scale;

            bounds = WorldBounds(holder);
            Vector3 anchor = original.size.y > 0.5f
                ? new Vector3(original.center.x, original.min.y, original.center.z)
                : model.transform.position;
            holder.transform.position += new Vector3(
                anchor.x - bounds.center.x,
                anchor.y - bounds.min.y,
                anchor.z - bounds.center.z);
            TuneRenderers(holder, true);

            // Um personagem so no lobby: original sai, Meshy fica.
            for (int i = model.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = model.transform.GetChild(i);
                if (!child.name.StartsWith("NEXUS_Meshy_"))
                    child.gameObject.SetActive(false);
            }
            Transform[] all = holder.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                all[i].gameObject.layer = 5; // camada do lobby (R285)
        }
        finally
        {
            model.SetActive(wasActive);
        }
    }

    private static void FitToLength(GameObject holder, float targetLength)
    {
        Bounds bounds = WorldBounds(holder);
        float longest = Mathf.Max(bounds.size.x,
            Mathf.Max(bounds.size.y, bounds.size.z));
        if (longest < 0.001f)
            return;
        holder.transform.localScale = Vector3.one * (targetLength / longest);
    }

    private static void CenterOn(GameObject holder, Transform parent, Vector3 localOffset)
    {
        Bounds bounds = WorldBounds(holder);
        Vector3 target = parent.TransformPoint(localOffset);
        holder.transform.position += target - bounds.center;
    }

    private static Bounds WorldBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
        bool first = true;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            if (first)
            {
                bounds = renderers[i].bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }
        return bounds;
    }

    private static void TuneRenderers(GameObject root, bool castShadow)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            renderers[i].enabled = true;
            renderers[i].shadowCastingMode =
                castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderers[i].receiveShadows = castShadow;
            Collider[] colliders = renderers[i].GetComponentsInChildren<Collider>(true);
            for (int j = 0; j < colliders.Length; j++)
                colliders[j].enabled = false;
        }
    }

    private static GameObject FindChild(Transform root, string targetName)
    {
        if (root == null)
            return null;
        foreach (Transform child in root)
        {
            if (child.name == targetName)
                return child.gameObject;
            GameObject nested = FindChild(child, targetName);
            if (nested != null)
                return nested;
        }
        return null;
    }
}
