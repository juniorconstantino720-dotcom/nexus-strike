using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Rodada 320 (Gilson: usar GameDev + outros repos de agentes e
/// aplicar MUITO mais, salto grande). Ideias sintetizadas de
/// awesome-gamedev-agent-skills (game-feel, fps-shooter, game-ui-ux,
/// game-visuals, level-design, audio-design, performance) e de
/// colecoes Unity iOS (bootstrap unico, hot path sem alocacao,
/// feedback em camadas). Nenhum codigo/instalador de terceiros.
/// Camada aditiva: lobby com palco luminoso girando, mapa com
/// bandeiras A/B, faixas luminosas, lampadas, poeira, barricadas e
/// pilhas de caixas, bots com faixa de time pulsante, HUD de
/// killstreak/missao diaria/recompensa, sons ambientes procedurais
/// (vento + acorde do lobby) e dicas de objetivo. Sem warmup
/// (tela preta 313), sem login/assinatura/vibracao/IP copiada.
/// </summary>
[DefaultExecutionOrder(33300)]
[DisallowMultipleComponent]
public sealed class NexusRound320 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextScanAt;
    private int lastSessionKills = -1;
    private int lastHealth = -1;
    private float bannerUntil;
    private string bannerText = "";
    private GUIStyle bannerStyle;
    private GUIStyle tipStyle;
    private Transform lobbyRing;
    private readonly Light[] lamps = new Light[4];
    private AudioSource ambient;
    private AudioSource lobbyMusic;
    private bool rewardChecked;
    private float tipUntil;
    private int tipIndex;
    private static readonly string[] Tips =
    {
        "DICA: mire na cabeca para dano maior",
        "DICA: agache para andar em silencio",
        "DICA: troque para a faca para correr mais",
        "DICA: recarregue atras de cobertura",
        "DICA: ouca os passos para localizar inimigos",
        "DICA: granada de luz cega os bots",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound320>() == null)
        {
            GameObject go = new GameObject("NexusRound320");
            go.AddComponent<NexusRound320>();
        }
    }

    private void Start()
    {
        LobbyStage();
        MapDressing();
        Flags();
        Dust();
        AmbientAudio();
        DailyReward();
    }

    private void Update()
    {
        if (lobbyRing != null)
        {
            NexusLobbyCharacter lobby =
                FindAnyObjectByType<NexusLobbyCharacter>();
            bool shown = lobby != null && lobby.IsShown;
            lobbyRing.gameObject.SetActive(shown);
            if (shown)
                lobbyRing.Rotate(0f, 14f * Time.unscaledDeltaTime, 0f);
            if (lobbyMusic != null)
                lobbyMusic.mute = !shown;
        }
        WatchKillsAndHealth();
        if (Time.unscaledTime < nextScanAt)
            return;
        nextScanAt = Time.unscaledTime + 3f;
        BotStrips();
        CullDistant();
    }

    // ---------- Progressao: recompensa diaria uma vez por dia ----------
    private void DailyReward()
    {
        if (rewardChecked)
            return;
        rewardChecked = true;
        string today = DateTime.UtcNow.ToString("yyyyMMdd");
        if (PlayerPrefs.GetString("nexus_daily_reward", "") == today)
            return;
        PlayerPrefs.SetString("nexus_daily_reward", today);
        PlayerPrefs.Save();
        NexusAccountProgression.AddCredits(150);
        NexusAccountProgression.AddXP(40);
        ShowBanner("RECOMPENSA DIARIA  +150 creditos  +40 XP", 4.5f);
    }

    private void WatchKillsAndHealth()
    {
        int kills = NexusAccountProgression.SessionKills;
        if (lastSessionKills >= 0 && kills > lastSessionKills)
        {
            int streak = kills;
            if (streak == 2) ShowBanner("DOUBLE KILL", 2.2f);
            else if (streak == 3) ShowBanner("TRIPLE KILL", 2.4f);
            else if (streak == 4) ShowBanner("QUAD KILL", 2.6f);
            else if (streak >= 5) ShowBanner("IMPARAVEL x" + streak, 2.8f);
            else ShowBanner("ELIMINACAO  +" + (25 + streak * 5) + " XP", 1.8f);
        }
        lastSessionKills = kills;

        NexusPlayerHealth hp = FindAnyObjectByType<NexusPlayerHealth>();
        if (hp != null)
        {
            if (lastHealth > 0 && hp.CurrentHealth <= 0)
                ShowBanner("VOCE CAIU - respawn em instantes", 2.5f);
            else if (lastHealth > 30 && hp.CurrentHealth <= 30 &&
                     hp.CurrentHealth > 0)
                ShowBanner("VIDA BAIXA - procure cobertura", 2f);
            lastHealth = hp.CurrentHealth;
        }
        if (Time.unscaledTime > tipUntil)
        {
            tipUntil = Time.unscaledTime + 18f;
            tipIndex = (tipIndex + 1) % Tips.Length;
        }
    }

    private void ShowBanner(string text, float seconds)
    {
        bannerText = text;
        bannerUntil = Time.unscaledTime + seconds;
    }

    private void OnGUI()
    {
        // 322: banner/dica nao sobrepoe menu do lobby/login.
        NexusLobbyCharacter lobby322 =
            FindAnyObjectByType<NexusLobbyCharacter>();
        if ((lobby322 != null && lobby322.IsShown) ||
            FindAnyObjectByType<NexusAccountUI>() != null)
            return;
        if (bannerStyle == null)
        {
            bannerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
            };
            tipStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
            };
        }
        float w = Screen.width;
        float h = Screen.height;
        bannerStyle.fontSize = Mathf.Max(15, (int)(h * 0.032f));
        tipStyle.fontSize = Mathf.Max(11, (int)(h * 0.02f));
        if (Time.unscaledTime < bannerUntil)
        {
            float a = Mathf.Clamp01(bannerUntil - Time.unscaledTime);
            GUI.color = new Color(0f, 0f, 0f, 0.45f * a);
            GUI.DrawTexture(new Rect(w * 0.22f, h * 0.16f, w * 0.56f, h * 0.07f),
                Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.72f, 0.25f, a);
            GUI.Label(new Rect(w * 0.22f, h * 0.165f, w * 0.56f, h * 0.06f),
                bannerText, bannerStyle);
            GUI.color = Color.white;
        }
        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        bool inLobby = (lobby != null && lobby.IsShown) || FindAnyObjectByType<NexusAccountUI>() != null;
        if (!inLobby)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            GUI.Label(new Rect(w * 0.3f, h * 0.88f, w * 0.4f, h * 0.04f),
                Tips[tipIndex], tipStyle);
            GUI.color = Color.white;
        }
    }

    // ---------- Lobby: anel de luz girando + paineis ----------
    private void LobbyStage()
    {
        GameObject root = new GameObject("Nexus320LobbyStage");
        lobbyRing = root.transform;
        Material glow = GlowMat(new Color(0.72f, 0.48f, 0.22f), 0.5f);
        Material glowBlue = GlowMat(new Color(0.3f, 0.48f, 0.6f), 0.5f);
        for (int i = 0; i < 16; i++)
        {
            float ang = i * Mathf.PI * 2f / 16f;
            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.name = "LobbyRingSeg";
            seg.transform.SetParent(root.transform, false);
            seg.transform.localPosition =
                new Vector3(Mathf.Cos(ang) * 2.4f, 0.06f, Mathf.Sin(ang) * 2.4f);
            seg.transform.localRotation =
                Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            seg.transform.localScale = new Vector3(0.85f, 0.05f, 0.14f);
            StripCollider(seg);
            seg.GetComponent<MeshRenderer>().sharedMaterial =
                i % 2 == 0 ? glow : glowBlue;
        }
        for (int i = 0; i < 6; i++)
        {
            float ang = i * Mathf.PI * 2f / 6f;
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "LobbyPost";
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition =
                new Vector3(Mathf.Cos(ang) * 3.1f, 1.1f, Mathf.Sin(ang) * 3.1f);
            post.transform.localScale = new Vector3(0.09f, 2.2f, 0.09f);
            StripCollider(post);
            post.GetComponent<MeshRenderer>().sharedMaterial = glowBlue;
        }
        root.transform.position = new Vector3(0f, 0f, 6f);
    }

    // ---------- Mapa: barricadas, caixas, lampadas, faixas ----------
    private void MapDressing()
    {
        Material concrete = FlatMat(new Color(0.62f, 0.60f, 0.55f));
        Material crate = FlatMat(new Color(0.55f, 0.42f, 0.28f));
        Material metal = FlatMat(new Color(0.30f, 0.38f, 0.45f));
        Material strip = GlowMat(new Color(0.72f, 0.5f, 0.26f), 0.45f);
        Vector3[] barriers =
        {
            new Vector3(-8f, 0.55f, -4f), new Vector3(8f, 0.55f, 4f),
            new Vector3(-4f, 0.55f, 10f), new Vector3(5f, 0.55f, -11f),
            new Vector3(0f, 0.55f, 16f), new Vector3(-13f, 0.55f, 6f),
            new Vector3(13f, 0.55f, -6f), new Vector3(0f, 0.55f, -17f),
        };
        for (int i = 0; i < barriers.Length; i++)
        {
            GameObject b = Box("Nexus320Barrier", barriers[i],
                new Vector3(2.6f, 1.1f, 0.5f), concrete, true);
            b.transform.rotation = Quaternion.Euler(0f, i * 37f, 0f);
            GameObject s = Box("Nexus320BarrierStrip",
                barriers[i] + Vector3.up * 0.58f,
                new Vector3(2.6f, 0.07f, 0.52f), strip, false);
            s.transform.rotation = b.transform.rotation;
        }
        Vector3[] stacks =
        {
            new Vector3(-11f, 0f, -9f), new Vector3(11f, 0f, 9f),
            new Vector3(-6f, 0f, 15f), new Vector3(7f, 0f, -15f),
            new Vector3(15f, 0f, 0f), new Vector3(-15f, 0f, 0f),
        };
        for (int i = 0; i < stacks.Length; i++)
        {
            Box("Nexus320Crate", stacks[i] + new Vector3(0f, 0.6f, 0f),
                new Vector3(1.2f, 1.2f, 1.2f), crate, true);
            Box("Nexus320Crate", stacks[i] + new Vector3(1.25f, 0.6f, 0.2f),
                new Vector3(1.2f, 1.2f, 1.2f), metal, true);
            Box("Nexus320CrateTop", stacks[i] + new Vector3(0.6f, 1.75f, 0.1f),
                new Vector3(1.1f, 1.1f, 1.1f), crate, true);
        }
        Vector3[] lampPos =
        {
            new Vector3(-16f, 4.2f, -16f), new Vector3(16f, 4.2f, 16f),
            new Vector3(-16f, 4.2f, 16f), new Vector3(16f, 4.2f, -16f),
        };
        for (int i = 0; i < lampPos.Length; i++)
        {
            Box("Nexus320LampPost", lampPos[i] - Vector3.up * 2.1f,
                new Vector3(0.14f, 4.2f, 0.14f), metal, true);
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Nexus320LampHead";
            head.transform.position = lampPos[i];
            head.transform.localScale = Vector3.one * 0.42f;
            StripCollider(head);
            head.GetComponent<MeshRenderer>().sharedMaterial =
                GlowMat(new Color(0.85f, 0.72f, 0.5f), 0.8f);
            GameObject lo = new GameObject("Nexus320LampLight");
            lo.transform.position = lampPos[i];
            lamps[i] = lo.AddComponent<Light>();
            lamps[i].type = LightType.Point;
            lamps[i].color = new Color(1f, 0.78f, 0.52f);
            lamps[i].intensity = 0.85f;
            lamps[i].range = 13f;
            lamps[i].shadows = LightShadows.None;
        }
    }

    private void Flags()
    {
        MakeFlag(new Vector3(-14f, 0f, 14f), new Color(0.28f, 0.45f, 0.68f));
        MakeFlag(new Vector3(14f, 0f, -14f), new Color(0.78f, 0.46f, 0.24f));
        MakeFlag(new Vector3(-18f, 0f, -14f), new Color(0.28f, 0.45f, 0.68f));
        MakeFlag(new Vector3(18f, 0f, 14f), new Color(0.78f, 0.46f, 0.24f));
    }

    private static void MakeFlag(Vector3 basePos, Color color)
    {
        Material pole = FlatMat(new Color(0.25f, 0.25f, 0.28f));
        Box("Nexus320FlagPole", basePos + Vector3.up * 2.4f,
            new Vector3(0.1f, 4.8f, 0.1f), pole, false);
        GameObject flag = Box("Nexus320Flag",
            basePos + new Vector3(0.58f, 4.35f, 0f),
            new Vector3(1.1f, 0.62f, 0.04f), FlatMat(color), false);
        flag.transform.rotation = Quaternion.Euler(0f, 28f, 0f);
        GameObject stripe = Box("Nexus320FlagStripe",
            flag.transform.position + flag.transform.right * 0.1f,
            new Vector3(1.12f, 0.14f, 0.045f),
            FlatMat(new Color(0.92f, 0.92f, 0.9f)), false);
        stripe.transform.rotation = flag.transform.rotation;
        flag.AddComponent<Nexus320FlagWave>();
    }

    private void Dust()
    {
        GameObject go = new GameObject("Nexus320Dust");
        go.transform.position = new Vector3(0f, 2.2f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = 7f;
        main.startSpeed = 0.35f;
        main.startSize = 0.05f;
        main.maxParticles = 220;
        main.startColor = new Color(1f, 0.9f, 0.75f, 0.35f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 26f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(38f, 4f, 38f);
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (psShader == null) psShader = Shader.Find("Particles/Standard Unlit");
        if (psShader != null)
        {
            Material pm = new Material(psShader);
            if (pm.HasProperty("_BaseColor"))
                pm.SetColor("_BaseColor", new Color(1f, 0.9f, 0.75f, 0.35f));
            r.sharedMaterial = pm;
        }
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // ---------- Bots: faixa de time pulsante no peito ----------
    private void BotStrips()
    {
        NexusBotAI[] bots = FindObjectsByType<NexusBotAI>(
            FindObjectsSortMode.None);
        for (int i = 0; i < bots.Length; i++)
        {
            NexusBotAI bot = bots[i];
            if (bot == null || bot.transform.Find("Nexus320Strip") != null)
                continue;
            Color c = bot.TeamId == 0
                ? new Color(0.35f, 0.58f, 0.8f)
                : new Color(0.78f, 0.46f, 0.24f);
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "Nexus320Strip";
            strip.transform.SetParent(bot.transform, false);
            strip.transform.localPosition = new Vector3(0f, 1.32f, 0.24f);
            strip.transform.localScale = new Vector3(0.42f, 0.09f, 0.04f);
            StripCollider(strip);
            strip.GetComponent<MeshRenderer>().sharedMaterial =
                GlowMat(c, 2f);
        }
    }

    private void CullDistant()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        for (int i = 0; i < lamps.Length; i++)
        {
            if (lamps[i] == null)
                continue;
            float d = Vector3.Distance(cam.transform.position,
                lamps[i].transform.position);
            lamps[i].enabled = d < 34f;
        }
    }

    // ---------- Audio procedural: vento + acorde lobby ----------
    private void AmbientAudio()
    {
        ambient = MakeLoop(WindClip(), 0.16f);
        lobbyMusic = MakeLoop(ChordClip(), 0.10f);
    }

    private AudioSource MakeLoop(AudioClip clip, float volume)
    {
        GameObject go = new GameObject("Nexus320Audio");
        go.transform.SetParent(transform, false);
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.volume = volume;
        src.spatialBlend = 0f;
        src.Play();
        return src;
    }

    private static AudioClip WindClip()
    {
        const int rate = 22050;
        const int seconds = 4;
        float[] data = new float[rate * seconds];
        float level = 0f;
        System.Random rng = new System.Random(320);
        for (int i = 0; i < data.Length; i++)
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            level += (noise - level) * 0.012f;
            float swell = 0.65f + 0.35f *
                Mathf.Sin(i * 2f * Mathf.PI / (rate * 2.7f));
            data[i] = level * 0.55f * swell;
        }
        AudioClip clip = AudioClip.Create("NexusWind", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip ChordClip()
    {
        const int rate = 22050;
        const int seconds = 6;
        float[] data = new float[rate * seconds];
        float[] notes = { 220f, 261.63f, 329.63f, 440f };
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate;
            float env = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI / 3f);
            float v = 0f;
            for (int n = 0; n < notes.Length; n++)
                v += Mathf.Sin(t * 2f * Mathf.PI * notes[n]) * 0.16f;
            data[i] = v * env;
        }
        AudioClip clip = AudioClip.Create("NexusLobbyChord", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ---------- Helpers ----------
    private static GameObject Box(string name, Vector3 pos, Vector3 scale,
        Material mat, bool collide)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (!collide)
            StripCollider(go);
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    private static void StripCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c != null)
            Destroy(c);
    }

    private static Material FlatMat(Color color)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        m.color = color;
        return m;
    }

    private static Material GlowMat(Color color, float intensity)
    {
        Material m = FlatMat(color);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        return m;
    }
}

public sealed class Nexus320FlagWave : MonoBehaviour
{
    private float baseY;
    private void Start() { baseY = transform.localScale.y; }
    private void Update()
    {
        float s = 1f + 0.10f * Mathf.Sin(Time.time * 3.2f +
            transform.position.x);
        transform.localScale = new Vector3(
            transform.localScale.x, baseY * s, transform.localScale.z);
    }
}
