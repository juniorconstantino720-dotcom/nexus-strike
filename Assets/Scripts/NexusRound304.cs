using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Rodada 304 (feedback Gilson: maos nao seguram na arma nem na faca,
/// sem animacoes, tela piscando ao trocar de arma e ao atacar de faca,
/// lobby precisa parecer jogo pronto).
///
/// Camada aditiva de animacao procedural do viewmodel: opera so no
/// transform do visual ativo (filho do FPSWeapon), em LateUpdate, sem
/// tocar gameplay/assinatura/login e sem vibracao. Animacoes: sacar/
/// trocar, recarregar (arma inclina, carregador sai e volta, ferrolho
/// no fim), ADS centralizado, recoil com recuperacao elastica, idle
/// sway/respiracao, bob de andar, inclinacao de corrida, inspecionar
/// (faca gira na mao), ciclo do ferrolho da AWP apos o tiro e swing
/// da faca em arco. O grip das maos Meshy por arma fica em
/// NexusMeshyAssets (posicao/rotacao/escala por arma, faca inclusa).
///
/// Anti-flicker: nada aqui liga/desliga renderer, material ou luz;
/// so transform. As outras causas (governor de resolucao pulando,
/// ApplySkin clonando material a cada troca, scan religando
/// renderers) foram corrigidas nos arquivos donos.
/// </summary>
[DisallowMultipleComponent]
public sealed class NexusRound304 : MonoBehaviour
{
    private static readonly string[] VisualNames =
    {
        "NEXUS_Weapon_AKM", "NEXUS_Weapon_Pistol", "NEXUS_Weapon_Sniper",
        "NEXUS_Weapon_Knife", "NEXUS_Weapon_SMG", "NEXUS_Weapon_Shotgun"
    };
    // Duracao de recarga por slot (espelha ConfigureHandling).
    private static readonly float[] ReloadSeconds =
        { 1.9f, 1.3f, 2.6f, 0.6f, 1.5f, 2.4f };

    private FPSWeapon weapon;
    private NexusWeaponSystem system;
    private FPSPlayerController player;
    private CharacterController controller;
    private Transform visual;
    private int lastIndex = -1;
    private int lastAmmo = -1;
    private float drawStartedAt = -10f;
    private float shotAt = -10f;
    private float swingStartedAt = -10f;
    private float nextSwingAt;
    private float recoil;
    private float recoilVel;
    private float adsBlend;
    private float bobPhase;
    private float inspectStartedAt = -10f;
    private GameObject magProp;
    private GameObject boltProp;
    private float lobbyNextScanAt;
    private bool lobbyDressed;
    // 343: clips das maos rigadas CC0 (guard/knife) via Animation.
    private Animation handsAnim;
    private Transform handsVisual;
    private string handsClip;
    private int knifeHitSide;

    // 337: sem RuntimeInitialize proprio. Dono unico da animacao do
    // viewmodel, instanciado em ordem deterministica pelo NexusBootstrap.
    internal static void Boot()
    {
        if (FindAnyObjectByType<NexusRound304>() == null)
        {
            GameObject go = new GameObject("NexusRound304");
            go.AddComponent<NexusRound304>();
        }
    }

    private void LateUpdate()
    {
        DressLobby();
        if (!Resolve())
            return;

        int index = system.CurrentIndex;
        float now = Time.time;

        if (index != lastIndex)
        {
            // Sacar: comeca baixo e inclinado, sobe assentando.
            lastIndex = index;
            drawStartedAt = now;
            recoil = 0f;
            recoilVel = 0f;
            lastAmmo = weapon.ammo;
            visual = FindVisual(index);
            EnsureProps();
        }
        if (visual == null)
            visual = FindVisual(index);
        if (visual == null)
            return;

        // Tiro detectado pela municao: recoil + ferrolho da AWP.
        if (index != 3 && weapon.ammo < lastAmmo)
        {
            shotAt = now;
            recoilVel += index == 2 ? 7f : index == 5 ? 6f : 3.2f;
        }
        lastAmmo = weapon.ammo;

        // Faca: swing em arco ao atacar (mesmo gatilho do melee).
        if (index == 3)
        {
            Touchscreen screen = Touchscreen.current;
            Mouse mouse = Mouse.current;
            bool pressed = NexusMobileControls.FireHeld(screen) ||
                (mouse != null && mouse.leftButton.isPressed &&
                 !Application.isMobilePlatform);
            if (pressed && now >= nextSwingAt)
            {
                swingStartedAt = now;
                nextSwingAt = now + 0.55f;
            }
        }

        // Inspecionar com tecla I (desktop) alem do sistema existente:
        // aqui so a faca/arma gira suave sem conflitar (offset somado).
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.iKey.wasPressedThisFrame)
            inspectStartedAt = now;

        // Mola do recoil: sobe rapido, volta com leve overshoot.
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        recoilVel += (-recoil * 90f - recoilVel * 11f) * dt;
        recoil += recoilVel * dt;

        bool aiming = player != null && player.IsAiming && index != 3;
        adsBlend = Mathf.MoveTowards(adsBlend, aiming ? 1f : 0f, dt * 7f);
        float hip = 1f - adsBlend;

        float speed = 0f;
        if (controller != null)
        {
            Vector3 v = controller.velocity;
            speed = new Vector2(v.x, v.z).magnitude;
        }
        bool sprinting = player != null && player.IsSprinting && speed > 3f;
        bobPhase += dt * (3.5f + speed * 1.7f);
        float bobAmp = Mathf.Clamp01(speed / 4.5f) * 0.016f * hip;
        float swayT = now * 1.25f;

        Vector3 pos = Vector3.zero;
        Vector3 euler = Vector3.zero;

        // Idle sway + respiracao (some no ADS).
        pos += new Vector3(
            Mathf.Sin(swayT * 0.9f) * 0.004f,
            Mathf.Sin(swayT * 1.35f) * 0.0035f, 0f) * hip;
        euler += new Vector3(
            Mathf.Sin(swayT * 1.1f) * 0.7f,
            Mathf.Sin(swayT * 0.8f) * 0.9f, 0f) * hip;

        // Bob de andar/correr.
        pos += new Vector3(
            Mathf.Sin(bobPhase) * bobAmp,
            -Mathf.Abs(Mathf.Cos(bobPhase)) * bobAmp * 1.2f, 0f);
        euler.z += Mathf.Sin(bobPhase) * bobAmp * 160f;

        // Corrida: arma atravessa o peito, cano pra cima-esquerda.
        if (sprinting && !aiming)
        {
            pos += new Vector3(-0.05f, -0.045f, -0.03f);
            euler += new Vector3(-14f, 32f, 20f);
        }

        // ADS: mira no centro da tela, sway minimo.
        pos += new Vector3(-0.205f, 0.055f, -0.06f) * adsBlend;
        euler += new Vector3(0f, 4f, 0f) * adsBlend;

        // Recoil: empurra pra tras e levanta o cano.
        pos.z -= recoil * 0.012f;
        pos.y += recoil * 0.004f;
        euler.x -= recoil * 2.6f;

        // Sacar/trocar (0.38s, faca mais rapida e girando).
        float drawDur = index == 3 ? 0.30f : 0.38f;
        float drawT = Mathf.Clamp01((now - drawStartedAt) / drawDur);
        if (drawT < 1f)
        {
            float e = 1f - drawT;
            e *= e;
            pos += new Vector3(0.03f, -0.20f, -0.05f) * e;
            euler += new Vector3(38f, -10f, index == 3 ? -55f : 12f) * e;
        }

        // Recarregar: inclina, desce, carregador sai/volta, ferrolho.
        UpdateReload(index, now, ref pos, ref euler);

        // Ferrolho da AWP apos cada tiro (0.25-0.75s).
        UpdateBolt(index, now);

        // Swing da faca: arco lateral com retorno.
        if (index == 3)
        {
            float st = (now - swingStartedAt) / 0.42f;
            if (st >= 0f && st < 1f)
            {
                float arc = Mathf.Sin(st * Mathf.PI);
                float sweep = Mathf.Sin((st - 0.5f) * Mathf.PI);
                pos += new Vector3(-0.16f * arc, 0.05f * arc, 0.17f * arc);
                euler += new Vector3(-32f * arc, -58f * sweep, -70f * arc);
            }
        }

        // Inspecionar: levanta e gira mostrando o lado (1.8s).
        float it = (now - inspectStartedAt) / 1.8f;
        if (it >= 0f && it < 1f)
        {
            float env = Mathf.Sin(it * Mathf.PI);
            pos += new Vector3(-0.07f, 0.06f, -0.05f) * env;
            euler += new Vector3(-10f, 42f, 16f) * env;
        }

        visual.localPosition = pos;
        visual.localRotation = Quaternion.Euler(euler);
        UpdateHandsClip(index, now, sprinting, aiming);
    }

    // 343: animacao das maos novas (pack CC0 rigado): sacar com
    // guard_draw/knife_draw, idle guard_idle/knife_idle em loop,
    // corrida relax, golpe de faca knife_hit_01/02 alternando.
    // Recarga mantem guard_idle (grab.L do pack joga o braco direito
    // pra T-pose) e o carregador/ferrolho ja animam acima.
    private void UpdateHandsClip(int index, float now,
        bool sprinting, bool aiming)
    {
        if (handsVisual != visual)
        {
            handsVisual = visual;
            handsAnim = visual != null
                ? visual.GetComponentInChildren<Animation>(true) : null;
            handsClip = null;
        }
        if (handsAnim == null)
            return;
        string clip;
        bool loop = true;
        float drawT = (now - drawStartedAt) / 0.63f;
        if (index == 3)
        {
            float st = (now - swingStartedAt) / 0.70f;
            if (st >= 0f && st < 1f)
            {
                clip = knifeHitSide == 0 ? "knife_hit_01" : "knife_hit_02";
                loop = false;
            }
            else if (drawT >= 0f && drawT < 1f)
            {
                clip = "knife_draw";
                loop = false;
            }
            else clip = "knife_idle";
        }
        else if (drawT >= 0f && drawT < 1f)
        {
            clip = "guard_draw";
            loop = false;
        }
        else if (sprinting && !aiming) clip = "relax";
        else clip = "guard_idle";
        if (clip == handsClip && handsAnim.IsPlaying(clip))
            return;
        if (handsAnim[clip] == null)
            return;
        if (index == 3 && clip.StartsWith("knife_hit"))
            knifeHitSide = 1 - knifeHitSide;
        handsClip = clip;
        handsAnim[clip].wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
        handsAnim[clip].speed = index == 3 && clip.StartsWith("knife_hit")
            ? 1.5f : 1f;
        handsAnim.CrossFade(clip, 0.12f);
    }

    private void UpdateReload(int index, float now,
        ref Vector3 pos, ref Vector3 euler)
    {
        bool reloading = index != 3 && weapon.IsReloading;
        if (magProp != null && magProp.activeSelf != reloading)
            magProp.SetActive(reloading);
        if (!reloading)
            return;

        float total = ReloadSeconds[Mathf.Clamp(index, 0, 5)];
        float t = Mathf.Clamp01(1f - weapon.ReloadRemaining / total);
        float env = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI);
        pos += new Vector3(0.02f, -0.07f, -0.04f) * env;
        euler += new Vector3(16f, -18f, 24f) * env;

        // Carregador: desce e some no meio, volta subindo no fim.
        if (magProp != null)
        {
            float magT;
            if (t < 0.35f) magT = t / 0.35f;              // saindo
            else if (t < 0.6f) magT = 1f;                  // fora
            else magT = 1f - (t - 0.6f) / 0.4f;           // entrando
            magProp.transform.localPosition = new Vector3(
                0f, -0.16f - magT * 0.20f, index == 1 ? -0.02f : 0.10f);
            magProp.transform.localRotation =
                Quaternion.Euler(magT * 22f, 0f, 0f);
        }
        // Ferrolho/alavanca no trecho final.
        if (boltProp != null)
        {
            float boltT = Mathf.Clamp01((t - 0.78f) / 0.22f);
            float pull = Mathf.Sin(boltT * Mathf.PI);
            boltProp.transform.localPosition = new Vector3(
                0.055f, 0.02f, 0.02f - pull * 0.07f);
        }
    }

    private void UpdateBolt(int index, float now)
    {
        if (boltProp == null)
            return;
        bool show = index == 2 || (index != 3 && weapon.IsReloading);
        if (boltProp.activeSelf != show)
            boltProp.SetActive(show);
        if (index != 2)
            return;
        float t = (now - shotAt - 0.22f) / 0.55f;
        float pull = (t >= 0f && t < 1f) ? Mathf.Sin(t * Mathf.PI) : 0f;
        boltProp.transform.localPosition = new Vector3(
            0.055f + pull * 0.03f, 0.03f, 0.05f - pull * 0.09f);
        boltProp.transform.localRotation =
            Quaternion.Euler(0f, 0f, -pull * 38f);
    }

    private void EnsureProps()
    {
        if (visual == null)
            return;
        if (magProp == null || magProp.transform.parent != visual)
        {
            magProp = MakeProp(visual, "R304_MagProp",
                new Vector3(0.045f, 0.17f, 0.06f),
                new Color(0.10f, 0.10f, 0.11f));
            magProp.SetActive(false);
        }
        if (boltProp == null || boltProp.transform.parent != visual)
        {
            boltProp = MakeProp(visual, "R304_BoltProp",
                new Vector3(0.018f, 0.018f, 0.075f),
                new Color(0.16f, 0.16f, 0.17f));
            boltProp.SetActive(false);
        }
    }

    private static GameObject MakeProp(Transform parent, string name,
        Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = color;
                r.sharedMaterial = mat;
            }
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return go;
    }

    private bool Resolve()
    {
        if (weapon == null) weapon = FindAnyObjectByType<FPSWeapon>();
        if (system == null) system = FindAnyObjectByType<NexusWeaponSystem>();
        if (player == null) player = FindAnyObjectByType<FPSPlayerController>();
        if (controller == null && player != null)
            controller = player.GetComponent<CharacterController>();
        return weapon != null && system != null;
    }

    private Transform FindVisual(int index)
    {
        if (index < 0 || index >= VisualNames.Length)
            return null;
        Transform[] all = weapon.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == VisualNames[index])
                return all[i];
        return null;
    }

    // ---------- lobby: sem palco duplicado (305) ----------
    // O lobby ja tem pedestal/aneis/backdrop proprios
    // (NexusLobbyCharacter). O palco R304 duplicava disco/painel sobre
    // eles: z-fighting, disco branco estourado e piscada no lobby
    // (video Gilson 2026-12-16). Agora so remove o palco antigo se
    // existir, uma vez, sem criar nada nem alternar renderer/luz.
    private void DressLobby()
    {
        if (lobbyDressed || Time.unscaledTime < lobbyNextScanAt)
            return;
        lobbyNextScanAt = Time.unscaledTime + 1.5f;
        GameObject old = GameObject.Find("R304_LobbyStage");
        if (old != null)
            Destroy(old);
        if (GameObject.Find("NEXUS_Lobby_Operator") != null)
            lobbyDressed = true;
    }

    private static void MakeDisc(Transform parent, string name,
        Vector3 pos, Vector3 scale, Color color, bool emissive)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (r != null)
        {
            r.sharedMaterial = StageMat(color, emissive);
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private static Material StageMat(Color color, bool emissive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.6f);
        }
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.35f);
        return mat;
    }
}
