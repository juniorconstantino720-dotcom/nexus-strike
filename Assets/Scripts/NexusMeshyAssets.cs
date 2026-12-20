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
/// Rodada 308: armas CC0 do pack "3D Low-Poly Guns Pack" (Polyy.AI,
/// CC0 1.0, https://polyyai.itch.io/3d-low-poly-guns-pack) substituem
/// pistola/SMG/sniper e dao rifle/shotgun de verdade (antes reusavam
/// SMG/AWP alongadas). Modelos low decimados (3-8k tris, textura 512)
/// em Resources/CC0/*.txt. Maos/lobby seguem Meshy CC BY 4.0.
/// 341: bots usam o soldado Meshy (o boneco 3D criado junto das armas;
/// Gilson rejeitou o boneco verde do prefab na 340). Ele nao tem rig,
/// entao o movimento ganha bob/lean procedural no holder; os corpos do
/// prefab (verde LowPoly + original) ficam escondidos e o respawn nao
/// os religa (guarda em NexusBotMatchSpawner.NormalizeSingleCharacter).
/// 343: maos novas com rig+animacao de verdade (pedido Gilson apos
/// video com downloads na descricao; YouTube retornou 429 aqui, entao
/// download livre equivalente): "PSX First Person Arms" de Drillimpact
/// (itch.io, CC0 1.0), luvas pretas, clips guard/knife/grab em
/// Resources/CC0/maos-cc0.txt. Substitui as maos Meshy (bloco unico sem
/// rig, grip nunca acertava); Meshy vira fallback se a carga falhar.
/// 346: personagem RIGADO de verdade nos bots/lobby (pedido Gilson):
/// "Infantry Soldier" by vinish.dev (https://vinish.dev/free-3d-models/),
/// CC BY 4.0, 17 ossos, clips Idle/Walk/Run em
/// Resources/Free3D/soldado-rigado.txt. Troca de clip por velocidade
/// do bot; Meshy sem rig vira fallback. Rifle CC0 na mao direita.
/// 350: bots invisiveis na 349 - o rigado (skinned) nao aparecia
/// no aparelho e o prefab estava escondido, entao nao sobrava
/// corpo nenhum. Meshy (provado visivel nos prints) volta a ser
/// o corpo dos bots/lobby, rigado vira fallback; o camo do
/// prefab fica visivel ate o Meshy vestir (nunca invisivel).
/// Maos maiores no grip e armas um pouco menores (proporcao).
/// 351: mao PSX era soco de boxe ao lado da arma (guard_idle =
/// guarda, maos simetricas +-0.22) e inimigo Meshy de bracos
/// abertos sem arma. Maos ganham IK de dois ossos pos-clip:
/// direita no grip/gatilho, esquerda no guarda-mao. Soldado
/// Meshy (sem rig) tem os bracos dobrados na malha (deformacao
/// por vertice em volta do ombro/cotovelo, cache compartilhado)
/// mirando com rifle CC0 no peito; pernas em passada nos bots.
/// 352: lobby vazio/cabeca baixa no video da 351 - o loop de
/// vestir bots tambem vestia o operador do lobby como bot
/// (layer 0, fora da camera do lobby que so ve a layer 5) e o
/// soldado do lobby so era anexado 1x no boot; Hide() destroi
/// o pivot e, ao voltar da partida, ninguem revestia. Agora o
/// operador e excluido do loop de bots e um loop proprio
/// reveste/forca layer 5 e rotacao em pe a cada segundo.
/// Qualquer falha de
/// carga mantem o visual anterior intacto (fallback). Nao toca
/// assinatura/login/gameplay, sem vibracao.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusMeshyAssets : MonoBehaviour
{
    // Mantem os imports vivos: materiais/texturas pertencem ao GltfImport.
    private static readonly List<GltfImport> Imports = new List<GltfImport>();

    // 341: bots vestidos com o soldado Meshy + bob/lean procedural.
    private sealed class BotDress
    {
        public GameObject Bot;
        public Transform Holder;
        public CharacterController Controller;
        public NexusBotAI Ai;
        public Vector3 BaseLocal;
        public Vector3 BaseScale;
        public float Phase;
        public float PrevYaw;
        public Animation Anim;
        public string Clip;
    }

    private readonly List<BotDress> dressedBots = new List<BotDress>();
    private readonly HashSet<GameObject> dressingBots =
        new HashSet<GameObject>();
    private GltfImport soldierImport;
    private GltfImport lobbyImport;
    private bool lobbyAttaching;
    private GltfImport botRifleImport;
    private bool soldierLoadFailed;
    // 357: alvos de treino da cena (Target_Dummy_*) sao capsulas
    // vermelhas autoradas; vestem o mesmo soldado Meshy dos bots.
    private readonly List<GameObject> targetDummies =
        new List<GameObject>();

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
        // 342: vestir bots desde o inicio (antes esperava armas+lobby
        // +props e o verde aparecia na partida). Playlist FPS mobile:
        // personagem legivel desde o primeiro frame.
        _ = DressBotsLoopAsync();
        // Espera o sistema de armas montar os visuais (Awake dele roda no
        // mesmo frame, mas o lobby pode nascer depois).
        GameObject pistol = null;
        GameObject sniper = null;
        GameObject smg = null;
        GameObject rifle = null;
        GameObject shotgun = null;
        GameObject knife = null;
        for (int i = 0; i < 40 && (pistol == null || sniper == null ||
             smg == null || rifle == null || shotgun == null || knife == null); i++)
        {
            FPSWeapon weapon = FindAnyObjectByType<FPSWeapon>();
            if (weapon != null)
            {
                if (pistol == null) pistol = FindChild(weapon.transform, "NEXUS_Weapon_Pistol");
                if (sniper == null) sniper = FindChild(weapon.transform, "NEXUS_Weapon_Sniper");
                if (smg == null) smg = FindChild(weapon.transform, "NEXUS_Weapon_SMG");
                if (rifle == null) rifle = FindChild(weapon.transform, "NEXUS_Weapon_AKM");
                if (shotgun == null) shotgun = FindChild(weapon.transform, "NEXUS_Weapon_Shotgun");
                if (knife == null) knife = FindChild(weapon.transform, "NEXUS_Weapon_Knife");
            }
            if (pistol == null || sniper == null || smg == null ||
                rifle == null || shotgun == null || knife == null)
                await Task.Delay(250);
        }

        // 343: maos rigadas CC0 primeiro; Meshy so como fallback.
        GltfImport hands = await LoadAsync("CC0/maos-cc0");
        bool riggedHands = hands != null;
        if (!riggedHands)
            hands = await LoadAsync("maos-fps");

        if (pistol != null)
            // 358 print 357: antebraco grande/laranja cobrindo a
            // mira. Mao menor e grips levemente separados.
            await AttachWeaponAsync(pistol, "CC0/pistola-cc0", 0.26f,
                new Vector3(0f, -0.02f, 0.16f), hands,
                new Vector3(0f, -0.020f, 0.075f), 0.105f,
                new Vector3(-8f, 180f, 0f), riggedHands);
        if (smg != null)
            await AttachWeaponAsync(smg, "CC0/smg-cc0", 0.47f,
                new Vector3(0f, -0.01f, 0.20f), hands,
                new Vector3(0f, -0.016f, 0.14f), 0.17f,
                new Vector3(-8f, 180f, 0f), riggedHands);
        if (sniper != null)
            await AttachWeaponAsync(sniper, "CC0/sniper-cc0", 0.79f,
                new Vector3(0f, 0f, 0.30f), hands,
                new Vector3(0f, -0.016f, 0.19f), 0.17f,
                new Vector3(-8f, 180f, 0f), riggedHands);
        // 308: rifle/shotgun CC0 de verdade (antes SMG/AWP reusadas).
        // Faca mantem lamina procedural detalhada + maos (pack PSX
        // CC0 tinha faca de 36 tris, pior que a atual).
        if (rifle != null)
            await AttachWeaponAsync(rifle, "CC0/rifle-cc0", 0.69f,
                new Vector3(0f, -0.01f, 0.26f), hands,
                new Vector3(0f, -0.014f, 0.17f), 0.175f,
                new Vector3(-8f, 180f, 0f), riggedHands);
        if (shotgun != null)
            await AttachWeaponAsync(shotgun, "CC0/shotgun-cc0", 0.58f,
                new Vector3(0.02f, -0.03f, 0.36f), hands,
                new Vector3(0f, -0.018f, 0.21f), 0.17f,
                new Vector3(-8f, 180f, 0f), riggedHands);
        if (knife != null)
            await AttachKnifeAsync(knife, hands, riggedHands);

        _ = LobbySoldierLoopAsync(); // 352: reveste a cada Show()
        await PlaceFree3DPropsAsync();
        Debug.Log("NEXUS: armas CC0 + maos rigadas CC0 + lobby/bots Meshy integrados.");
    }

    // 359 FPS/memoria: import compartilhado por recurso; prop
    // repetido (container/sacos) nao reimporta malha/material.
    private static readonly Dictionary<string, Task<GltfImport>>
        ImportCache = new Dictionary<string, Task<GltfImport>>();

    private static Task<GltfImport> LoadAsync(string resourceName)
    {
        Task<GltfImport> cached;
        if (ImportCache.TryGetValue(resourceName, out cached))
            return cached;
        Task<GltfImport> task = LoadAsyncUncached(resourceName);
        ImportCache[resourceName] = task;
        return task;
    }

    private static async Task<GltfImport> LoadAsyncUncached(string resourceName)
    {
        TextAsset asset = Resources.Load<TextAsset>(
            resourceName.Contains("/") ? resourceName : "Meshy/" + resourceName);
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
        Vector3 centerOffset, GltfImport hands, Vector3 handsCenter,
        float handsScale, Vector3 handsEuler, bool riggedHands,
        float thickness = 1f)
    {
        GltfImport gltf = await LoadAsync(resourceName);
        if (gltf == null)
            return;

        bool wasActive = visual.activeSelf;
        visual.SetActive(true);
        try
        {
            GameObject holder = await InstantiateAsync(
                gltf, visual.transform, "NEXUS_Meshy_" + resourceName.Replace("/", "_"));
            if (holder == null)
                return;

            // Meshy: cano em -X no glTF; glTFast espelha X, no Unity
            // cano em +X, girar -90 em Y aponta p/ +Z (frente).
            // CC0 Polyy: cano em +X no glTF (pistola em -X), logo
            // girar +90 em Y (pistola -90). Conferido na geometria.
            bool cc0 = resourceName.StartsWith("CC0/");
            float yaw = cc0 && !resourceName.Contains("pistola") ? 90f : -90f;
            holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            FitToLength(holder, targetLength);
            if (thickness != 1f)
            {
                Vector3 sc = holder.transform.localScale;
                holder.transform.localScale =
                    new Vector3(sc.x, sc.y * thickness, sc.z * thickness);
            }
            CenterOn(holder, visual.transform, centerOffset);
            // 334: bounds do CC0 nao podem cobrir a camera (tela preta
            // na shotgun). Revalida tamanho e afasta o centro do near clip.
            Bounds fitted = WorldBounds(holder);
            float longest = Mathf.Max(fitted.size.x,
                Mathf.Max(fitted.size.y, fitted.size.z));
            if (longest > targetLength * 1.02f && longest > 0.001f)
            {
                holder.transform.localScale *= targetLength / longest;
                CenterOn(holder, visual.transform, centerOffset);
            }
            TuneRenderers(holder, false);

            if (hands != null)
            {
                if (riggedHands)
                {
                    // 345 video 344: mao solta na lateral. Yaw gira
                    // o rig inteiro em volta do pivot e joga o meio
                    // das maos pro lado; yaw curto + compensacao no
                    // pivot (AttachRiggedHandsAsync) + escala menor.
                    bool pistolGrip = resourceName.Contains("pistola");
                    await AttachRiggedHandsAsync(visual, hands,
                        handsCenter, handsScale * 4.6f, 22f, "guard_idle",
                        pistolGrip ? 0.03f : 0.135f, false);
                }
                else
                {
                    GameObject handsHolder = await InstantiateAsync(
                        hands, visual.transform, "NEXUS_Meshy_Maos");
                    if (handsHolder != null)
                    {
                        handsHolder.transform.localRotation =
                            Quaternion.Euler(handsEuler);
                        handsHolder.transform.localScale =
                            Vector3.one * handsScale;
                        CenterOn(handsHolder, visual.transform, handsCenter);
                        TuneRenderers(handsHolder, false);
                        TintHands(handsHolder);
                    }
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


    // 343: braco rigado CC0 (Drillimpact). Geometria conferida fora
    // do jogo: camera do pack em (0,1.743,0), maos guard_idle em
    // (+-0.22,1.56,0.25). Pivot na camera do pack + yaw 45 graus poe
    // a mao esquerda a frente no guarda-mao e a direita atras no
    // grip/gatilho (diagonal de FPS de verdade, nao maos simetricas
    // de boxe). Clip inicial em loop; NexusRound304 troca os clips
    // (sacar/recarregar/faca) pelo Animation legacy do glTFast.
    private async Task AttachRiggedHandsAsync(GameObject visual,
        GltfImport hands, Vector3 handsCenter, float scale, float yaw,
        string idleClip, float gripHalf, bool knife)
    {
        GameObject pivot = new GameObject("NEXUS_Meshy_Maos");
        pivot.transform.SetParent(visual.transform, false);
        // 344: pivot calculado da geometria do pack (maos guard em
        // y~1.59, z~0.26, camera y=1.743): mao cai um pouco abaixo
        // do centro da arma, no grip, em qualquer escala. Antes os
        // offsets fixos (+0.15/-0.20) so batiam numa escala.
        // 345: compensa o deslocamento lateral do yaw: o meio das
        // maos (0, z=0.25*scale no pack) girado cai em
        // x=sin(yaw)*0.25*scale; sem compensar, uma mao voa pra
        // lateral solta e a outra some atras da arma (video 344).
        // 351: ombros atras/abaixo da arma (como corpo de verdade);
        // sem isso o IK dobra o braco em cima do grip.
        pivot.transform.localPosition = new Vector3(
            handsCenter.x - Mathf.Sin(yaw * Mathf.Deg2Rad) * 0.25f * scale,
            handsCenter.y - 0.065f + 0.153f * scale,
            handsCenter.z - 0.10f - 0.25f * scale *
                Mathf.Cos(yaw * Mathf.Deg2Rad));
        pivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        // Comprime a largura: fists do pack sao guarda de boxe
        // (x +-0.22); no rifle as maos ficam perto do corpo da arma.
        pivot.transform.localScale = new Vector3(0.72f, 1f, 1f);
        GameObject holder = await InstantiateAsync(
            hands, pivot.transform, "NEXUS_CC0_Bracos");
        if (holder == null)
        {
            UnityEngine.Object.Destroy(pivot);
            return;
        }
        holder.transform.localScale = Vector3.one * scale;
        holder.transform.localPosition = new Vector3(0f, -1.743f * scale, 0f);
        holder.transform.localRotation = Quaternion.identity;
        TuneRenderers(holder, false);
        TintRiggedHands(holder); // 358: pele laranja saturada do print
        Animation anim = holder.GetComponentInChildren<Animation>(true);
        if (anim != null)
            anim.cullingType = AnimationCullingType.AlwaysAnimate; // 350: clip nao congela/some por bounds
        if (anim != null && anim[idleClip] != null)
        {
            anim[idleClip].wrapMode = WrapMode.Loop;
            anim.Play(idleClip);
        }
        // 351: IK pos-clip poe cada mao no seu grip (direita atras
        // no gatilho, esquerda a frente no guarda-mao; pistola as
        // duas juntas; faca direita no cabo). Sem isso o clip de
        // guarda deixa os dois socos ao lado da arma flutuando.
        NexusGripPose pose = pivot.AddComponent<NexusGripPose>();
        pose.Visual = visual.transform;
        pose.Anim = anim;
        pose.Knife = knife;
        pose.GripRight = handsCenter + new Vector3(
            0.012f, -0.030f, -gripHalf);
        pose.GripLeft = handsCenter + new Vector3(
            -0.012f, knife ? -0.070f : -0.018f,
            knife ? 0.045f : gripHalf);
        pose.Bind(holder.transform);
    }

    // 358: multiplica a cor base das maos PSX uma vez (material
    // compartilhado do import; nome marca para nao escurecer de
    // novo a cada arma). Luva preta quase nao muda; pele perde
    // o laranja saturado do print 357.
    private static void TintRiggedHands(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] mats = renderers[i].sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                Material m = mats[j];
                if (m == null || m.name.Contains("359")) continue;
                string prop = m.HasProperty("_BaseColor") ? "_BaseColor"
                    : m.HasProperty("_Color") ? "_Color" : null;
                if (prop == null) continue;
                Color c = m.GetColor(prop);
                m.name = m.name + "359";
                // 359: pele ainda laranja no print 358.
                m.SetColor(prop, new Color(
                    c.r * 0.72f, c.g * 0.66f, c.b * 0.62f, c.a));
            }
        }
    }

    private async Task AttachKnifeAsync(GameObject visual, GltfImport hands, bool riggedHands)
    {
        bool wasActive = visual.activeSelf;
        visual.SetActive(true);
        try
        {
            GameObject holder = new GameObject("NEXUS_Meshy_Faca");
            holder.transform.SetParent(visual.transform, false);
            holder.transform.localPosition = new Vector3(0.02f, -0.06f, 0.06f);
            holder.transform.localRotation = Quaternion.Euler(-6f, -8f, 4f);
            Material steel = SimpleMat(new Color(0.72f, 0.76f, 0.80f), 0.75f);
            Material dark = SimpleMat(new Color(0.10f, 0.10f, 0.11f), 0.35f);
            Material grip = SimpleMat(new Color(0.16f, 0.15f, 0.13f), 0.15f);
            // Lamina afilada (caixa fina + ponta girada), fio, guarda,
            // cabo cilindrico e pomo: nada de "T" blocado dos prints.
            // 357 print 356: faca longa demais (0.49m). Lamina
            // tatica proporcional a mao: total ~0.36m.
            Part(holder.transform, PrimitiveType.Cube,
                new Vector3(0f, 0.012f, 0.125f),
                new Vector3(0.006f, 0.040f, 0.14f), steel, Vector3.zero);
            Part(holder.transform, PrimitiveType.Cube,
                new Vector3(0f, 0.004f, 0.205f),
                new Vector3(0.006f, 0.028f, 0.045f), steel,
                new Vector3(28f, 0f, 0f));
            Part(holder.transform, PrimitiveType.Cube,
                new Vector3(0f, -0.010f, 0.125f),
                new Vector3(0.007f, 0.006f, 0.13f), dark, Vector3.zero);
            Part(holder.transform, PrimitiveType.Cube,
                new Vector3(0f, 0f, 0.065f),
                new Vector3(0.055f, 0.018f, 0.016f), dark, Vector3.zero);
            Part(holder.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0f, -0.015f),
                new Vector3(0.034f, 0.075f, 0.034f), grip,
                new Vector3(90f, 0f, 0f));
            Part(holder.transform, PrimitiveType.Cylinder,
                new Vector3(0f, 0f, -0.095f),
                new Vector3(0.040f, 0.012f, 0.040f), dark,
                new Vector3(90f, 0f, 0f));
            TuneRenderers(holder, false);

            if (hands != null)
            {
                if (riggedHands)
                {
                    // Faca: clips knife_idle/knife_hit do pack CC0,
                    // mao direita no cabo, esquerda de guarda.
                    await AttachRiggedHandsAsync(visual, hands,
                        new Vector3(0.015f, -0.022f, 0.02f), 0.62f, 8f,
                        "knife_idle", 0.03f, true);
                }
                else
                {
                    GameObject handsHolder = await InstantiateAsync(
                        hands, visual.transform, "NEXUS_Meshy_Maos");
                    if (handsHolder != null)
                    {
                        handsHolder.transform.localRotation =
                            Quaternion.Euler(-16f, 180f, -10f);
                        handsHolder.transform.localScale = Vector3.one * 0.14f;
                        CenterOn(handsHolder, visual.transform,
                            new Vector3(0.015f, -0.022f, -0.01f));
                        TuneRenderers(handsHolder, false);
                        TintHands(handsHolder);
                    }
                }
            }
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

    private static Material SimpleMat(Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", smoothness > 0.5f ? 0.85f : 0.1f);
        return mat;
    }

    private static void Part(Transform parent, PrimitiveType type,
        Vector3 pos, Vector3 scale, Material mat, Vector3 euler)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = "NEXUS_Meshy_FacaParte";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // 340: 3D pronto/gratis ja no repo (ExternalAssets/Downloaded,
    // modelos militares GLB pequenos) implementado no mapa via
    // Resources/Free3D/*.txt + glTFast, mesmo caminho das armas CC0.
    // Nada procedural: torre/checkpoint/tanque/containers/sacos sao
    // modelo pronto, com colisao, fora das rotas (lado dos sites).
    private async Task PlaceFree3DPropsAsync()
    {
        Transform a = null;
        Transform b = null;
        for (int i = 0; i < 40 && (a == null || b == null); i++)
        {
            GameObject goA = GameObject.Find("Site_A");
            GameObject goB = GameObject.Find("Site_B");
            if (goA != null) a = goA.transform;
            if (goB != null) b = goB.transform;
            if (a == null || b == null) await Task.Delay(250);
        }
        if (a == null || b == null) return;
        if (GameObject.Find("NEXUS_Free3D") != null) return;
        GameObject root = new GameObject("NEXUS_Free3D");
        Vector3 mid = (a.position + b.position) * 0.5f;
        Vector3 dir = b.position - a.position;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
        float groundY = mid.y;
        await PlacePropAsync(root.transform, "Free3D/torre", 7f,
            a.position + side * 9f, groundY, 0f);
        await PlacePropAsync(root.transform, "Free3D/checkpoint", 4.5f,
            b.position - side * 9f, groundY, 180f);
        await PlacePropAsync(root.transform, "Free3D/tanque", 6.5f,
            mid - side * 10f, groundY, 30f);
        await PlacePropAsync(root.transform, "Free3D/container", 4.2f,
            mid + side * 10f + dir * 4f, groundY, 0f);
        await PlacePropAsync(root.transform, "Free3D/container", 4.2f,
            mid + side * 10f - dir * 4f, groundY, 90f);
        await PlacePropAsync(root.transform, "Free3D/sacos", 2.4f,
            a.position + side * 4.5f, groundY, 0f);
        await PlacePropAsync(root.transform, "Free3D/sacos", 2.4f,
            b.position - side * 4.5f, groundY, 180f);
        // 345 video 344: mapa vazio nas bordas/rotas. Mesmo 3D
        // pronto repetido (sem procedural, sem download novo):
        // cobertura nas duas rotas laterais e fundo no perimetro,
        // fora da linha central mid->sites. Posicoes relativas ao
        // eixo A-B, entao acompanham o tamanho real da arena.
        Vector3 half = (b.position - a.position) * 0.5f;
        half.y = 0f;
        float[] ts = { -0.8f, -0.45f, -0.1f, 0.25f, 0.6f, 0.9f };
        for (int i = 0; i < ts.Length; i++)
        {
            float sgn = i % 2 == 0 ? 1f : -1f;
            await PlacePropAsync(root.transform,
                i % 3 == 0 ? "Free3D/container" : "Free3D/sacos",
                i % 3 == 0 ? 4.2f : 2.4f,
                mid + half * ts[i] + side * (7.5f * sgn),
                groundY, i * 37f);
            await PlacePropAsync(root.transform, "Free3D/sacos", 2.4f,
                mid + half * ts[i] - side * (6f * sgn),
                groundY, 180f - i * 29f);
        }
        // Fundo/perimetro: torre e checkpoint altos fecham o
        // horizonte que no video era so chao e ceu.
        await PlacePropAsync(root.transform, "Free3D/torre", 8f,
            mid + side * 17f - half * 0.7f, groundY, 90f);
        await PlacePropAsync(root.transform, "Free3D/torre", 8f,
            mid - side * 17f + half * 0.7f, groundY, -90f);
        await PlacePropAsync(root.transform, "Free3D/checkpoint", 5f,
            mid + side * 16f + half * 0.55f, groundY, 180f);
        await PlacePropAsync(root.transform, "Free3D/checkpoint", 5f,
            mid - side * 16f - half * 0.55f, groundY, 0f);
        await PlacePropAsync(root.transform, "Free3D/container", 4.4f,
            a.position - dir * 8f + side * 5f, groundY, 45f);
        await PlacePropAsync(root.transform, "Free3D/container", 4.4f,
            b.position + dir * 8f - side * 5f, groundY, -45f);
        Debug.Log("NEXUS: props 3D prontos/gratis no mapa.");
    }

    private async Task PlacePropAsync(Transform parent, string resource,
        float targetLongest, Vector3 position, float groundY, float yaw)
    {
        GltfImport gltf = await LoadAsync(resource);
        if (gltf == null) return;
        GameObject holder = await InstantiateAsync(gltf, parent,
            "NEXUS_Free3D_" + resource.Replace("/", "_"));
        if (holder == null) return;
        holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        FitToLength(holder, targetLongest);
        Bounds bounds = WorldBounds(holder);
        Vector3 pos = position;
        pos.y = groundY + (holder.transform.position.y - bounds.min.y);
        holder.transform.position = pos;
        TuneRenderers(holder, true);
        DesaturateProp(holder); // 347: vermelho neon do print vira ferrugem
        bounds = WorldBounds(holder);
        float s = holder.transform.localScale.x;
        if (s > 0.0001f)
        {
            BoxCollider col = holder.AddComponent<BoxCollider>();
            col.center = (bounds.center - holder.transform.position) / s;
            col.size = bounds.size / s;
        }
    }

    // 347: prop pronto vinha vermelho/laranja saturado dominando a
    // tela (print 346). Dessatura 1x por material (nome marca).
    private static void DesaturateProp(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] mats = renderers[i].sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                Material m = mats[j];
                if (m == null || m.name.Contains("358")) continue;
                string prop = m.HasProperty("_BaseColor") ? "_BaseColor"
                    : m.HasProperty("_Color") ? "_Color" : null;
                if (prop == null) continue;
                Color c = m.GetColor(prop);
                float gray = (c.r + c.g + c.b) / 3f;
                // 358 print 357: container vermelho gigante com
                // cruz branca. Dessatura forte + tom ferrugem/
                // cinza em tudo (branco vira cinza quente).
                Color mixed = Color.Lerp(c,
                    new Color(gray, gray, gray, c.a), 0.78f);
                m.name = m.name + "358";
                m.SetColor(prop, new Color(
                    mixed.r * 0.74f, mixed.g * 0.64f,
                    mixed.b * 0.56f, c.a));
            }
        }
    }

    // 341: veste todo bot (inimigo, aliado, treino) com o soldado
    // Meshy criado junto das armas. Frente do GLB e +Z local (mesma
    // orientacao do operador do lobby), que e a frente do bot.
    private async Task DressBotsLoopAsync()
    {
        int tick = 0;
        while (this != null && !soldierLoadFailed)
        {
            tick++;
            try
            {
                // 344 FPS: registro de damageables, sem scan da
                // cena inteira a cada 0,5s (travada periodica).
                // Snapshot: a lista viva muda durante o await.
                System.Collections.Generic.List<FPSDamageable> bots =
                    new System.Collections.Generic.List<FPSDamageable>(
                        FPSDamageable.ActiveInstances);
                for (int i = 0; i < bots.Count; i++)
                {
                    if (bots[i] == null)
                        continue;
                    NexusBotAI ai = bots[i].GetComponent<NexusBotAI>();
                    if (ai == null)
                        continue;
                    // 358: excecao num bot nao pode travar o loop
                    // e deixar os seguintes de corpo verde visivel
                    // (print 357: verde deitado ao lado do Meshy).
                    try
                    {
                        await EnsureBotDressedAsync(ai.gameObject,
                            tick % 2 == 0);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("NEXUS Meshy: vestir bot " +
                            ai.name + " falhou. " + e.Message);
                    }
                }
                // 350: rede de seguranca a cada 2s - bot que nao
                // entrou no registro (inativo/sem damageable ativo)
                // tambem veste; sem isso ele ficava sem corpo.
                // 357 FPS: scan de cena inteiro so a cada ~6s
                // (antes 2s = travada periodica no print 356).
                if (tick % 8 == 0)
                {
                    NexusBotAI[] all = FindObjectsByType<NexusBotAI>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None);
                    for (int i = 0; i < all.Length; i++)
                        if (all[i] != null)
                        {
                            try
                            {
                                await EnsureBotDressedAsync(
                                    all[i].gameObject, true);
                            }
                            catch (Exception e)
                            {
                                Debug.LogWarning(
                                    "NEXUS Meshy: scan vestir " +
                                    all[i].name + " falhou. " +
                                    e.Message);
                            }
                        }
                    // 358: varredura do duplicado verde onde quer
                    // que ele esteja (filho de bot, alvo ou solto
                    // na cena): GameObject inteiro desligado.
                    Animator[] animators = FindObjectsByType<Animator>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None);
                    for (int i = 0; i < animators.Length; i++)
                    {
                        if (animators[i] == null)
                            continue;
                        if (animators[i].gameObject.name ==
                                "LowPolySoldier_Visual" &&
                            animators[i].gameObject.activeSelf)
                            animators[i].gameObject.SetActive(false);
                    }
                }
                // 357: capsula vermelha do print = Target_Dummy da
                // cena (sem NexusBotAI, nunca vestia). Mesmo soldado
                // Meshy + rifle; collider/dano do alvo intactos.
                if (targetDummies.Count == 0)
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        GameObject dummy = GameObject.Find(
                            "Target_Dummy_0" + i);
                        if (dummy != null)
                            targetDummies.Add(dummy);
                    }
                }
                for (int i = 0; i < targetDummies.Count; i++)
                    if (targetDummies[i] != null)
                    {
                        try
                        {
                            await EnsureBotDressedAsync(
                                targetDummies[i], tick % 2 == 0);
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning(
                                "NEXUS Meshy: vestir alvo falhou. " +
                                e.Message);
                        }
                    }
            }
            catch (Exception e)
            {
                Debug.LogWarning("NEXUS Meshy: vestir bots falhou. " + e.Message);
            }
            await Task.Delay(750);
        }
    }

    // 352: o operador do lobby e instancia do prefab de bot (tem
    // NexusBotAI/damageable), mas NAO e bot de partida: vesti-lo
    // aqui punha o corpo na layer 0 e a camera do lobby (so
    // layer 5) nao via ninguem no centro (video 351).
    private static bool IsLobbyOperator(GameObject go)
    {
        for (Transform t = go != null ? go.transform : null;
             t != null; t = t.parent)
            if (t.name == "NEXUS_Lobby_Operator_Model" ||
                t.name == "NEXUS_Lobby_Operator")
                return true;
        return false;
    }

    private async Task EnsureBotDressedAsync(GameObject bot,
        bool fullSweep = true)
    {
        if (bot == null || IsLobbyOperator(bot))
            return;
        GameObject dressed = FindChild(bot.transform,
            "NEXUS_Meshy_BotSoldier");
        // 358 print 357: corpo verde duplicado deitado/de cabeca
        // para baixo ao lado do Meshy. So desligar renderer nao
        // basta se algo religa o GameObject: duplicado verde
        // desligado por inteiro (GameObject + Animator) e todo
        // renderer nao-Meshy escondido. Varredura completa a
        // cada ~3 s (fullSweep) em vez de alocar arrays de
        // renderers por bot a cada 750 ms (custo/travada).
        if (fullSweep || dressed == null)
        {
            Transform[] parts =
                bot.GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < parts.Length; j++)
                if (parts[j].name == "LowPolySoldier_Visual" &&
                    parts[j].gameObject.activeSelf)
                    parts[j].gameObject.SetActive(false);
            Renderer[] allRs =
                bot.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < allRs.Length; j++)
            {
                if (allRs[j] == null) continue;
                bool isMeshy = dressed != null &&
                    (allRs[j].transform == dressed.transform ||
                     allRs[j].transform.IsChildOf(dressed.transform));
                if (!isMeshy && allRs[j].enabled)
                    allRs[j].enabled = false;
            }
            if (dressed != null)
            {
                Animator[] animators =
                    bot.GetComponentsInChildren<Animator>(true);
                for (int j = 0; j < animators.Length; j++)
                    if (animators[j] != null && animators[j].enabled)
                        animators[j].enabled = false;
            }
        }
        if (dressed != null)
        {
            // 348/350: respawn/culling nunca deixa bot invisivel.
            if (!dressed.activeSelf) dressed.SetActive(true);
            if (fullSweep)
            {
                Renderer[] dr =
                    dressed.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < dr.Length; j++)
                    if (dr[j] != null && !dr[j].enabled)
                        dr[j].enabled = true;
            }
            return;
        }
        await DressBotAsync(bot);
    }

    private async Task DressBotAsync(GameObject bot)
    {
        if (bot == null || dressingBots.Contains(bot))
            return;
        dressingBots.Add(bot);
        try
        {
            if (soldierImport == null)
            {
                // 350: Meshy primeiro (visivel no aparelho); o
                // rigado skinned sumia na partida (349).
                soldierImport = await LoadAsync("soldado-fps");
                if (soldierImport == null)
                    soldierImport = await LoadAsync("Free3D/soldado-rigado");
                if (soldierImport == null)
                {
                    // Sem o modelo, mantem o visual atual (fallback) e
                    // nao fica tentando/logando a cada meio segundo.
                    soldierLoadFailed = true;
                    ShowFallbackBots();
                    return;
                }
            }
            if (bot == null)
                return;
            GameObject holder = await InstantiateAsync(
                soldierImport, bot.transform, "NEXUS_Meshy_BotSoldier");
            if (holder == null)
                return;
            if (bot == null)
            {
                UnityEngine.Object.Destroy(holder);
                return;
            }
            holder.transform.localRotation = Quaternion.identity;
            holder.transform.localPosition = Vector3.zero;
            Bounds bounds = WorldBounds(holder);
            if (bounds.size.y < 0.01f)
            {
                UnityEngine.Object.Destroy(holder);
                return;
            }
            // 357: compensa escala do pai (alvo 0.8,1,0.8 nao
            // achata o soldado; bot com pai escala 1 nao muda).
            Vector3 parentScale = bot.transform.lossyScale;
            float fit = 1.80f / bounds.size.y;
            holder.transform.localScale = new Vector3(
                fit / Mathf.Max(0.01f, parentScale.x),
                fit / Mathf.Max(0.01f, parentScale.y),
                fit / Mathf.Max(0.01f, parentScale.z));
            bounds = WorldBounds(holder);
            holder.transform.position += new Vector3(
                bot.transform.position.x - bounds.center.x,
                bot.transform.position.y - bounds.min.y,
                bot.transform.position.z - bounds.center.z);
            PoseMeshySoldier(holder, true);
            TuneRenderers(holder, false); // 342: sombra de bot custa FPS
            holder.SetActive(true);
            Transform[] holderParts =
                holder.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < holderParts.Length; i++)
            {
                holderParts[i].gameObject.layer = 0;
                if (!holderParts[i].gameObject.activeSelf)
                    holderParts[i].gameObject.SetActive(true);
            }
            Animation rigAnim = holder.GetComponentInChildren<Animation>(true);
            if (rigAnim != null)
            {
                rigAnim.cullingType = AnimationCullingType.AlwaysAnimate; // 348: BasedOnRenderers + bounds do rig = bot invisivel
                PlayClip(rigAnim, "Idle", 1f);
            }
            // 351: rifle tambem no Meshy (antes so no rigado, entao
            // inimigo aparecia de bracos abertos e sem arma).
            await AttachBotRifleAsync(holder);
            if (bot == null)
            {
                UnityEngine.Object.Destroy(holder);
                return;
            }

            // Um boneco so: corpos do prefab (verde LowPoly e o
            // original) escondidos; animators deles desligados para
            // nenhum clip mexer no que nao aparece.
            Transform[] parts = bot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].name == "LowPolySoldier_Visual")
                    parts[i].gameObject.SetActive(false);
            Renderer[] renderers = bot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;
                bool isMeshy = renderers[i].transform == holder.transform ||
                    renderers[i].transform.IsChildOf(holder.transform);
                renderers[i].enabled = isMeshy;
            }
            Animator[] animators = bot.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
                if (animators[i] != null)
                    animators[i].enabled = false;

            dressedBots.Add(new BotDress
            {
                Bot = bot,
                Holder = holder.transform,
                Controller = bot.GetComponent<CharacterController>(),
                Ai = bot.GetComponent<NexusBotAI>(),
                BaseLocal = holder.transform.localPosition,
                BaseScale = holder.transform.localScale,
                Phase = UnityEngine.Random.Range(0f, 6.28f),
                Anim = rigAnim,
                Clip = rigAnim != null ? "Idle" : null
            });
        }
        finally
        {
            if (bot != null)
                dressingBots.Remove(bot);
        }
    }

    // 346: clip do rig por nome, loop, com velocidade do passo.
    private static void PlayClip(Animation anim, string clip, float speed)
    {
        if (anim == null || anim[clip] == null) return;
        anim[clip].wrapMode = WrapMode.Loop;
        anim[clip].speed = speed;
        anim.CrossFade(clip, 0.18f);
    }

    // 346: rifle CC0 na mao direita do rig (modelo nao traz arma).
    private async Task AttachBotRifleAsync(GameObject holder)
    {
        if (FindChild(holder.transform, "NEXUS_Bot_Rifle") != null)
            return;
        GameObject handGo = FindChild(holder.transform, "Hand_R");
        Transform hand = handGo != null ? handGo.transform
            : holder.transform;
        if (botRifleImport == null)
            botRifleImport = await LoadAsync("CC0/rifle-cc0");
        if (botRifleImport == null || holder == null) return;
        GameObject rifle = await InstantiateAsync(
            botRifleImport, hand, "NEXUS_Bot_Rifle");
        if (rifle == null) return;
        rifle.transform.rotation = Quaternion.LookRotation(
            holder.transform.forward, Vector3.up) *
            Quaternion.Euler(0f, 90f, 0f);
        FitToLength(rifle, 0.78f);
        Bounds rb = WorldBounds(rifle);
        // 358: centroides das maos medidos na malha deformada
        // (simulacao fora do jogo): direita (0.03,0.38,0.22),
        // esquerda (-0.03,0.40,0.41) locais. Rifle centrado
        // entre elas, apontado pra frente, grip atras e
        // guarda-mao a frente dentro do comprimento da arma.
        Vector3 grip = handGo != null
            ? hand.position + holder.transform.forward * 0.20f
                + Vector3.down * 0.04f
            : holder.transform.TransformPoint(
                new Vector3(0.08f, 0.46f, 0.28f));
        rifle.transform.position += grip - rb.center;
        TuneRenderers(rifle, false);
    }

    // 342: animacao procedural do soldado Meshy (sem rig, 1 mesh):
    // passo com bob+sway lateral, inclinacao de corrida, lean na curva,
    // respiracao parado e mira (pitch) andando. Braco nao dobra sem
    // rig - corpo inteiro le como locomocao, nao deslize em T-pose.
    private void Update()
    {
        for (int i = dressedBots.Count - 1; i >= 0; i--)
        {
            BotDress dress = dressedBots[i];
            if (dress.Bot == null || dress.Holder == null)
            {
                dressedBots.RemoveAt(i);
                continue;
            }
            float speed = dress.Controller != null
                ? new Vector3(dress.Controller.velocity.x, 0f,
                    dress.Controller.velocity.z).magnitude
                : 0f;
            float move = Mathf.Clamp01(speed / 4f);
            // 346: rigado anima pelos clips Idle/Walk/Run conforme
            // a velocidade real; sem bob procedural por cima (o
            // passo ja vem do clip, senao desliza/treme).
            if (dress.Anim != null)
            {
                string clip = speed < 0.3f ? "Idle"
                    : speed < 2.6f ? "Walk" : "Run";
                float clipSpeed = clip == "Idle" ? 1f
                    : clip == "Walk"
                        ? Mathf.Clamp(speed / 1.6f, 0.7f, 1.4f)
                        : Mathf.Clamp(speed / 4.2f, 0.8f, 1.35f);
                if (dress.Clip != clip)
                {
                    dress.Clip = clip;
                    PlayClip(dress.Anim, clip, clipSpeed);
                }
                else if (dress.Anim[clip] != null)
                    dress.Anim[clip].speed = clipSpeed;
                dress.Holder.localPosition = dress.BaseLocal;
                dress.Holder.localRotation = Quaternion.identity;
                dress.Holder.localScale = dress.BaseScale;
                continue;
            }
            dress.Phase += Time.deltaTime * (2.2f + speed * 2.4f);
            float step = Mathf.Sin(dress.Phase);
            float bob = Mathf.Abs(Mathf.Cos(dress.Phase)) * 0.055f * move
                + Mathf.Sin(Time.time * 1.6f + dress.Phase) * 0.006f * (1f - move);
            float yaw = dress.Bot.transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(dress.PrevYaw, yaw);
            dress.PrevYaw = yaw;
            // 344 animacao de combate no corpo inteiro (Meshy sem
            // rig): mira inclinando pra frente, recoil ao atirar,
            // flinch ao levar tiro, crouch de vida baixa parado.
            bool combat = dress.Ai != null && dress.Ai.IsInCombat;
            float shotAgo = dress.Ai != null
                ? Time.time - dress.Ai.LastShotAt : 10f;
            float recoilKick = shotAgo < 0.18f
                ? Mathf.Sin(shotAgo / 0.18f * Mathf.PI) : 0f;
            float hitAgo = dress.Ai != null
                ? Time.time - dress.Ai.LastDamagedAt : 10f;
            float flinch = hitAgo < 0.25f
                ? Mathf.Sin(hitAgo / 0.25f * Mathf.PI) : 0f;
            bool crouch = combat && move < 0.25f && dress.Ai != null &&
                dress.Ai.HealthFraction < 0.45f;
            float crouchBlend = crouch ? 1f : 0f;
            dress.Holder.localScale = new Vector3(
                dress.BaseScale.x,
                dress.BaseScale.y * (1f - 0.13f * crouchBlend),
                dress.BaseScale.z);
            dress.Holder.localPosition = dress.BaseLocal
                + Vector3.up * bob
                + Vector3.right * (step * 0.03f * move)
                - Vector3.forward * (recoilKick * 0.035f);
            // 355: pitch total chegava a 22 graus = soldado
            // curvado "dinossauro". Em pe, inclinacao curta.
            dress.Holder.localRotation = Quaternion.Euler(
                Mathf.Clamp(speed * 0.7f, 0f, 3f) + step * 0.7f * move
                    + (combat ? 2f : 0f) + crouchBlend * 4f
                    - recoilKick * 4.5f - flinch * 7f,
                step * 4f * move + flinch * 9f,
                step * 2.6f * move - Mathf.Clamp(turn * 0.35f, -6f, 6f)
                    + flinch * 6f);
        }
    }


    // 351: soldado Meshy nao tem rig e nasce de bracos abertos
    // (A-pose, maos em +-0.58). Dobra os bracos na malha: vertices
    // do braco giram em volta do ombro e depois do cotovelo ate as
    // maos cairem no grip (tras) e no guarda-mao (frente) do rifle
    // no peito. Pernas em passada (bots) girando em volta do quadril.
    // Malha deformada em cache compartilhado: 1x por modelo, nao por bot.
    private static readonly Dictionary<string, Mesh> PosedMeshes =
        new Dictionary<string, Mesh>();

    private static void PoseMeshySoldier(GameObject holder, bool stride)
    {
        MeshFilter[] filters =
            holder.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            Mesh src = filters[i].sharedMesh;
            if (src == null || src.vertexCount < 1000)
                continue;
            string key = src.name + "|" + src.vertexCount + "|" + stride
                + "|359";
            Mesh posed;
            if (!PosedMeshes.TryGetValue(key, out posed) || posed == null)
            {
                posed = DeformSoldierMesh(src, stride);
                PosedMeshes[key] = posed;
            }
            if (posed != null)
                filters[i].sharedMesh = posed;
        }
    }

    private static float Smooth01(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // 358: deformacao refeita com a geometria real do GLB
    // (medida fora do jogo): malha 1,896 m centrada, maos em
    // (+-0.55, 0.06, 0.17) - a versao anterior assumia mao em
    // z=0 e alvo longe demais pro braco (0,47 m), entao a mao
    // caia a x+-0,32 com braco caido e rifle vertical no peito
    // (prints 356/357). Agora: IK de dois ossos por lado com
    // polo pra fora/baixo/tras, mapeamento por frame de
    // segmento (ao longo escala, perpendicular preserva, sem
    // esticar o personagem) e alvos dentro do alcance:
    // direita no grip, esquerda no guarda-mao. Simulado nos
    // vertices reais: centroides das maos caem nos grips.
    private static void SegmentFrame(Vector3 a, Vector3 b,
        out Vector3 dir, out Vector3 u, out Vector3 v)
    {
        dir = (b - a).normalized;
        u = Vector3.Cross(Vector3.forward, dir).normalized;
        if (u.sqrMagnitude < 0.001f)
            u = Vector3.right;
        v = Vector3.Cross(dir, u);
    }

    private static Vector3 MapSegment(Vector3 p,
        Vector3 a0, Vector3 b0, Vector3 a, Vector3 b)
    {
        Vector3 d0, u0, v0, d, u, v;
        SegmentFrame(a0, b0, out d0, out u0, out v0);
        SegmentFrame(a, b, out d, out u, out v);
        Vector3 rel = p - a0;
        float ratio = Vector3.Distance(a, b) /
            Mathf.Max(0.001f, Vector3.Distance(a0, b0));
        return a + d * (Vector3.Dot(rel, d0) * ratio)
            + u * Vector3.Dot(rel, u0)
            + v * Vector3.Dot(rel, v0);
    }

    private static Vector3 MapSegmentNormal(Vector3 n,
        Vector3 a0, Vector3 b0, Vector3 a, Vector3 b)
    {
        Vector3 d0, u0, v0, d, u, v;
        SegmentFrame(a0, b0, out d0, out u0, out v0);
        SegmentFrame(a, b, out d, out u, out v);
        return (d * Vector3.Dot(n, d0)
            + u * Vector3.Dot(n, u0)
            + v * Vector3.Dot(n, v0)).normalized;
    }

    private static Mesh DeformSoldierMesh(Mesh src, bool stride)
    {
        Vector3[] verts = src.vertices;
        Vector3[] normals = src.normals;
        bool hasNormals = normals != null && normals.Length == verts.Length;
        for (int side = -1; side <= 1; side += 2)
        {
            // Juntas medidas na malha (local, altura 1,896).
            // 359 preview renderizado (frente/lado/costas):
            // juntas anatomicas medidas (ombro 0.21/0.50,
            // cotovelo 0.38/0.30, mao 0.50/0.08) e rifle no
            // ombro deslocado; alvo da 358 era baixo/centrado
            // (maos na cintura, rifle "gravata" de frente).
            Vector3 shoulder0 = new Vector3(side * 0.21f, 0.50f, 0f);
            Vector3 wrist0 = new Vector3(side * 0.50f, 0.08f, 0.15f);
            Vector3 elbow0 = new Vector3(side * 0.38f, 0.30f, 0.08f);
            Vector3 shoulder = shoulder0;
            Vector3 wrist = side > 0
                ? new Vector3(0.12f, 0.40f, 0.22f)  // grip/gatilho
                : new Vector3(0.03f, 0.42f, 0.40f); // guarda-mao
            float upperLen = Vector3.Distance(shoulder0, elbow0);
            float foreLen = Vector3.Distance(elbow0, wrist0);
            float reach = Vector3.Distance(shoulder, wrist);
            float proj = (upperLen * upperLen + reach * reach
                - foreLen * foreLen) / (2f * reach);
            float height = Mathf.Sqrt(Mathf.Max(
                upperLen * upperLen - proj * proj, 0f));
            Vector3 dirSW = (wrist - shoulder).normalized;
            Vector3 pole = new Vector3(side * 0.8f, -0.7f, -0.25f);
            pole = (pole - dirSW * Vector3.Dot(pole, dirSW)).normalized;
            Vector3 elbow = shoulder + dirSW * proj + pole * height;
            Vector3 axis = wrist0 - shoulder0;
            float axisLen2 = axis.sqrMagnitude;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i];
                if (side * p.x <= 0.17f || p.y <= -0.15f || p.y >= 0.62f)
                    continue;
                float w = Smooth01(0.17f, 0.27f, side * p.x);
                float t = Mathf.Clamp01(
                    Vector3.Dot(p - shoulder0, axis) / axisLen2);
                float w2 = Smooth01(0.42f, 0.58f, t);
                Vector3 q1 = MapSegment(p, shoulder0, elbow0,
                    shoulder, elbow);
                Vector3 q2 = MapSegment(p, elbow0, wrist0,
                    elbow, wrist);
                Vector3 q = Vector3.Lerp(q1, q2, w2);
                verts[i] = Vector3.Lerp(p, q, w);
                if (hasNormals)
                {
                    Vector3 n1 = MapSegmentNormal(normals[i],
                        shoulder0, elbow0, shoulder, elbow);
                    Vector3 n2 = MapSegmentNormal(normals[i],
                        elbow0, wrist0, elbow, wrist);
                    Vector3 n = Vector3.Lerp(n1, n2, w2).normalized;
                    normals[i] = Vector3.Lerp(
                        normals[i], n, w).normalized;
                }
            }
            if (!stride)
                continue;
            Vector3 hip = new Vector3(side * 0.11f, -0.12f, 0f);
            Quaternion legRot = Quaternion.Euler(
                side > 0 ? 16f : -16f, 0f, 0f);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i];
                if (side * p.x <= 0f || p.y >= -0.10f)
                    continue;
                float w = Mathf.Clamp01((-0.10f - p.y) / 0.20f);
                verts[i] = Vector3.Lerp(
                    p, hip + legRot * (p - hip), w);
                if (hasNormals)
                    normals[i] = Vector3.Lerp(
                        normals[i], legRot * normals[i], w).normalized;
            }
        }
        Mesh mesh = UnityEngine.Object.Instantiate(src);
        mesh.name = src.name + "_posed359";
        mesh.vertices = verts;
        if (hasNormals)
            mesh.normals = normals;
        mesh.RecalculateBounds();
        return mesh;
    }

    // Sem o modelo Meshy: mostra o corpo camo do prefab (nunca o verde).
    private static void ShowFallbackBots()
    {
        // 357: alvo sem modelo volta a mostrar a capsula (fallback
        // visivel e melhor que alvo invisivel).
        for (int i = 1; i <= 3; i++)
        {
            GameObject dummy = GameObject.Find("Target_Dummy_0" + i);
            if (dummy == null) continue;
            Renderer[] drs =
                dummy.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < drs.Length; j++)
                if (drs[j] != null) drs[j].enabled = true;
        }
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null) continue;
            Transform[] parts = bots[i].GetComponentsInChildren<Transform>(true);
            Transform low = null;
            for (int j = 0; j < parts.Length; j++)
                if (parts[j].name == "LowPolySoldier_Visual") low = parts[j];
            Renderer[] rs = bots[i].GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < rs.Length; j++)
                if (rs[j] != null)
                    rs[j].enabled = low == null ||
                        !(rs[j].transform == low || rs[j].transform.IsChildOf(low));
        }
    }

    // 352: loop do operador do lobby. Hide() destroi o pivot;
    // cada Show() cria um modelo novo sem o soldado Meshy, e o
    // anexo unico do boot nunca voltava (lobby vazio ao retornar
    // da partida). Aqui: modelo sem soldado reveste; com
    // soldado, forca ativo/layer 5/em pe (sem pitch/roll herdado
    // de camera/pivot = cabeca baixa).
    private async Task LobbySoldierLoopAsync()
    {
        while (this != null)
        {
            try
            {
                GameObject model =
                    GameObject.Find("NEXUS_Lobby_Operator_Model");
                if (model != null)
                {
                    // Residuo de vestido-como-bot sai fora.
                    GameObject asBot = FindChild(model.transform,
                        "NEXUS_Meshy_BotSoldier");
                    if (asBot != null)
                        UnityEngine.Object.Destroy(asBot);
                    GameObject holder = FindChild(model.transform,
                        "NEXUS_Meshy_Soldado");
                    if (holder == null)
                    {
                        if (!lobbyAttaching)
                            await AttachLobbySoldierAsync(model);
                    }
                    else
                    {
                        if (!holder.activeSelf) holder.SetActive(true);
                        holder.transform.localRotation =
                            Quaternion.identity;
                        Transform[] parts = holder
                            .GetComponentsInChildren<Transform>(true);
                        for (int i = 0; i < parts.Length; i++)
                        {
                            parts[i].gameObject.layer = 5;
                            if (!parts[i].gameObject.activeSelf)
                                parts[i].gameObject.SetActive(true);
                        }
                        Renderer[] rs = holder
                            .GetComponentsInChildren<Renderer>(true);
                        for (int i = 0; i < rs.Length; i++)
                            if (rs[i] != null && !rs[i].enabled)
                                rs[i].enabled = true;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("NEXUS Meshy: lobby falhou. " +
                    e.Message);
            }
            await Task.Delay(1000);
        }
    }

    private async Task AttachLobbySoldierAsync(GameObject model)
    {
        if (model == null || lobbyAttaching)
            return;
        lobbyAttaching = true;
        try
        {
            if (lobbyImport == null)
            {
                lobbyImport = await LoadAsync("soldado-fps");
                if (lobbyImport == null)
                    lobbyImport = await LoadAsync(
                        "Free3D/soldado-rigado");
            }
            if (lobbyImport == null || model == null)
                return;
            GltfImport gltf = lobbyImport;

            bool wasActive = model.activeSelf;
            model.SetActive(true);
            try
            {
                Bounds original = WorldBounds(model);
                GameObject holder = await InstantiateAsync(
                    gltf, model.transform, "NEXUS_Meshy_Soldado");
                if (holder == null || model == null)
                    return;

                // 306: quem vira de frente e o pivot do lobby
                // (160 graus); o GLB fica na orientacao natural.
                holder.transform.localRotation = Quaternion.identity;
                holder.transform.localPosition = Vector3.zero;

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
                    ? new Vector3(original.center.x,
                        original.min.y, original.center.z)
                    : model.transform.position;
                holder.transform.position += new Vector3(
                    anchor.x - bounds.center.x,
                    anchor.y - bounds.min.y,
                    anchor.z - bounds.center.z);
                PoseMeshySoldier(holder, false);
                TuneRenderers(holder, true);
                Animation lobbyAnim =
                    holder.GetComponentInChildren<Animation>(true);
                if (lobbyAnim != null)
                {
                    lobbyAnim.cullingType =
                        AnimationCullingType.AlwaysAnimate;
                    PlayClip(lobbyAnim, "Idle", 1f);
                }
                await AttachBotRifleAsync(holder);
                if (model == null)
                    return;

                // Um personagem so no lobby: original sai, Meshy fica.
                for (int i = model.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = model.transform.GetChild(i);
                    if (!child.name.StartsWith("NEXUS_Meshy_"))
                        child.gameObject.SetActive(false);
                }
                Transform[] all =
                    holder.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                    all[i].gameObject.layer = 5; // camada do lobby
            }
            finally
            {
                if (model != null)
                    model.SetActive(wasActive);
            }
        }
        finally
        {
            lobbyAttaching = false;
        }
    }

    // 306: maos Meshy vinham palidas/brancas no video; tom de pele/
    // luva tatica multiplicando a textura, sem trocar material.
    private static void TintHands(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material[] mats = renderers[i].sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                if (mats[j] == null) continue;
                Color tint = new Color(0.78f, 0.62f, 0.48f, 1f);
                if (mats[j].HasProperty("_BaseColor"))
                    mats[j].SetColor("_BaseColor", tint);
                else if (mats[j].HasProperty("_Color"))
                    mats[j].SetColor("_Color", tint);
            }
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
            // 344 FPS: skinned fora da tela nao atualiza osso/bounds.
            SkinnedMeshRenderer skinned =
                renderers[i] as SkinnedMeshRenderer;
            if (skinned != null)
            {
                // 348 BOTS SUMIRAM: bounds do bind-pose do GLB nao
                // acompanham escala/posicao do holder; com
                // updateWhenOffscreen=false a camera culla o bot
                // inteiro mesmo na frente do jogador (print 347).
                skinned.updateWhenOffscreen = true;
                skinned.quality = SkinQuality.Bone2;
                skinned.localBounds = new Bounds(Vector3.zero,
                    new Vector3(4f, 4f, 4f));
            }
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

/// <summary>
/// 351: IK de dois ossos pos-clip das maos PSX. O clip guard_idle
/// e guarda de boxe (socos simetricos ao lado da arma); aqui cada
/// mao e levada ao seu grip no LateUpdate (depois do Animation):
/// direita atras no grip/gatilho, esquerda a frente no guarda-mao.
/// Cotovelo com polo para fora/baixo/tras, como FPS de verdade.
/// Faca: durante golpe/saque o clip manda, IK so no idle.
/// </summary>
public sealed class NexusGripPose : MonoBehaviour
{
    public Transform Visual;
    public Animation Anim;
    public bool Knife;
    public Vector3 GripRight;
    public Vector3 GripLeft;

    private Transform upperR, foreR, handR;
    private Transform upperL, foreL, handL;

    public void Bind(Transform root)
    {
        upperR = Find(root, "upper_arm.R");
        foreR = Find(root, "forearm.R");
        handR = Find(root, "hand.R");
        upperL = Find(root, "upper_arm.L");
        foreL = Find(root, "forearm.L");
        handL = Find(root, "hand.L");
    }

    private static Transform Find(Transform root, string target)
    {
        if (root == null)
            return null;
        foreach (Transform child in root)
        {
            if (child.name == target)
                return child;
            Transform nested = Find(child, target);
            if (nested != null)
                return nested;
        }
        return null;
    }

    private void LateUpdate()
    {
        if (Visual == null || !Visual.gameObject.activeInHierarchy)
            return;
        if (Knife && Anim != null &&
            (Anim.IsPlaying("knife_hit_01") ||
             Anim.IsPlaying("knife_hit_02") ||
             Anim.IsPlaying("knife_draw")))
            return;
        Solve(upperR, foreR, handR,
            Visual.TransformPoint(GripRight), 1f);
        Solve(upperL, foreL, handL,
            Visual.TransformPoint(GripLeft), -1f);
    }

    private void Solve(Transform upper, Transform fore, Transform hand,
        Vector3 target, float side)
    {
        if (upper == null || fore == null || hand == null)
            return;
        Vector3 shoulder = upper.position;
        Vector3 elbow = fore.position;
        Vector3 wrist = hand.position;
        float a = Vector3.Distance(shoulder, elbow);
        float b = Vector3.Distance(elbow, wrist);
        if (a < 0.001f || b < 0.001f)
            return;
        Vector3 toTarget = target - shoulder;
        float dist = Mathf.Clamp(toTarget.magnitude, 0.02f,
            a + b - 0.002f);
        Vector3 dir = toTarget.normalized;
        float proj = (a * a + dist * dist - b * b) / (2f * dist);
        float height = Mathf.Sqrt(Mathf.Max(a * a - proj * proj, 0f));
        Vector3 pole = Visual.TransformDirection(
            new Vector3(side * 0.55f, -1f, -0.50f));
        pole = (pole - dir * Vector3.Dot(pole, dir)).normalized;
        if (pole.sqrMagnitude < 0.001f)
            pole = Vector3.down;
        Vector3 elbowWanted = shoulder + dir * proj + pole * height;
        upper.rotation = Quaternion.FromToRotation(
            (elbow - shoulder).normalized,
            (elbowWanted - shoulder).normalized) * upper.rotation;
        elbow = fore.position;
        wrist = hand.position;
        fore.rotation = Quaternion.FromToRotation(
            (wrist - elbow).normalized,
            (target - elbow).normalized) * fore.rotation;
        // Pulso: palma virada para dentro/baixo abraçando o grip,
        // nao soco de frente. Gira em volta do eixo da arma.
        hand.rotation = Quaternion.AngleAxis(
            side * 38f, Visual.forward) * hand.rotation;
    }
}
