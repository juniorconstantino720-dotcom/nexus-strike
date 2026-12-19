using UnityEngine;

/// <summary>
/// Rodada 330 - lobby hangar (print 329: skyline flat, vazio no meio,
/// texto de girar operador sem operador): backdrop de hangar tatico
/// com profundidade (abertura para cidade ao entardecer, pilares,
/// vigas, containers, piso em perspectiva com reflexo e feixes de
/// luz), sem personagem no meio e sem neon. Base GameDev
/// (game-ui-ux, game-visuals, level-design) + lobby FPS mobile/PC.
/// Sem login/assinatura/vibracao.
/// </summary>
[DefaultExecutionOrder(33900)]
[DisallowMultipleComponent]
public sealed class NexusRound330 : MonoBehaviour
{
    // CONGELADA 337 (base jogavel): nao sobe sozinha; essencial absorvido
    // nos donos (Bootstrap/Visuals/Competitive/HUD/Canvas). Nada deletado.
    public const bool Frozen337 = true;
    private float nextCheckAt;
    private Material backdropMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Frozen337) return; // 337
        if (FindAnyObjectByType<NexusRound330>() == null)
        {
            GameObject go = new GameObject("NexusRound330");
            go.AddComponent<NexusRound330>();
        }
    }

    private void Start()
    {
        backdropMat = UnlitMat(MakeHangarTexture());
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckAt)
            return;
        nextCheckAt = Time.unscaledTime + 2.5f;
        NexusLobbyCharacter lobby = FindAnyObjectByType<NexusLobbyCharacter>();
        if (lobby == null || !lobby.IsShown)
            return;
        Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null)
                continue;
            string n = t.name;
            if (n == "NEXUS_Lobby_Pedestal" ||
                n == "NEXUS_Lobby_Floor_Shadow" || n == "Nexus320LobbyStage" ||
                n.StartsWith("LobbyRingSeg") || n.StartsWith("LobbyPost"))
            {
                if (t.gameObject.activeSelf)
                    t.gameObject.SetActive(false);
            }
            else if (n == "NEXUS_Lobby_Operator")
            {
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime*0.35f)*7f, 0f);
            }
            else if (n == "R307_LobbyBackdrop")
            {
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                if (r != null && r.sharedMaterial != backdropMat)
                    r.sharedMaterial = backdropMat;
            }
        }
        Camera cam = Camera.main;
        if (cam != null)
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.80f, 1f);
    }

    // Hangar: abertura central com cidade, estrutura em volta, piso.
    private static Texture2D MakeHangarTexture()
    {
        int w = 1024;
        int h = 512;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(330);
        // Skyline distante (so dentro da abertura).
        float[] sky = new float[w];
        int sx = 0;
        while (sx < w)
        {
            int bw = 36 + rng.Next(80);
            float bh = 0.34f + (float)rng.NextDouble() * 0.22f;
            for (int i = sx; i < Mathf.Min(w, sx + bw); i++)
                sky[i] = bh;
            sx += bw + 4;
        }
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)h; // 0 = chao, 1 = teto
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                Color c;
                bool opening = u > 0.2f && u < 0.8f && v > 0.24f && v < 0.86f;
                if (v < 0.24f)
                {
                    // Piso em perspectiva: faixas convergindo + reflexo.
                    float depth = v / 0.24f;
                    float lane = Mathf.Abs(((u - 0.5f) / Mathf.Max(0.08f, depth)) % 0.25f);
                    float stripe = lane < 0.012f ? 0.75f : 1f;
                    float ring = Mathf.Abs(depth - 0.55f) < 0.02f ? 1.25f : 1f;
                    float baseL = 0.28f + depth * 0.30f;
                    c = new Color(baseL * 0.9f, baseL, baseL * 1.15f) * stripe * ring;
                    // Reflexo quente da abertura no centro.
                    float glow = Mathf.Exp(-Mathf.Pow((u - 0.5f) * 3.2f, 2f)) * depth;
                    c += new Color(0.14f, 0.09f, 0.04f) * glow;
                }
                else if (opening)
                {
                    // Ceu entardecer + cidade + sol baixo discreto.
                    c = Color.Lerp(new Color(0.92f, 0.82f, 0.68f),
                        new Color(0.42f, 0.62f, 0.85f),
                        Mathf.Pow((v - 0.24f) / 0.62f, 0.8f));
                    float dx = u - 0.5f;
                    float dy = v - 0.42f;
                    float d = Mathf.Sqrt(dx * dx * 3f + dy * dy);
                    if (d < 0.14f)
                        c = Color.Lerp(new Color(0.9f, 0.76f, 0.58f), c,
                            0.25f + d / 0.14f * 0.75f);
                    if (v < sky[x])
                    {
                        c = new Color(0.38f, 0.46f, 0.56f);
                        int hash = ((x / 9) * 73856093) ^ ((y / 13) * 19349663);
                        if (x % 9 >= 3 && x % 9 <= 5 && y % 13 >= 4 &&
                            y % 13 <= 8 && (hash & 7) < 2)
                            c = new Color(0.92f, 0.84f, 0.62f);
                    }
                    // Feixes de luz suaves.
                    float beam = Mathf.Exp(-Mathf.Pow((u - 0.5f - (v - 0.5f) * 0.35f) * 6f, 2f));
                    c += new Color(0.05f, 0.04f, 0.02f) * beam;
                }
                else
                {
                    // Estrutura do hangar: paredes/teto escuros com paineis.
                    float panel = (x % 64 < 3 || y % 48 < 3) ? 0.72f : 1f;
                    float shade = 0.75f + v * 0.45f;
                    c = new Color(0.42f, 0.48f, 0.54f) * panel * shade;
                    // Pilares laterais.
                    if ((u > 0.16f && u < 0.2f) || (u > 0.8f && u < 0.84f))
                        c = new Color(0.58f, 0.62f, 0.66f) * panel;
                    // Vigas do teto.
                    if (v > 0.86f && (x % 128 < 10))
                        c *= 0.6f;
                    // Luzes do teto (pontos quentes discretos).
                    if (v > 0.9f && v < 0.93f && x % 128 > 54 && x % 128 < 74)
                        c = new Color(0.65f, 0.58f, 0.44f);
                }
                // Containers/caixas nas laterais do piso.
                if (v > 0.24f && v < 0.42f &&
                    ((u > 0.04f && u < 0.17f) || (u > 0.83f && u < 0.96f)))
                {
                    float rib = 0.8f + Mathf.Abs(Mathf.Sin(x / 1024f * Mathf.PI * 40f)) * 0.35f;
                    c = (u < 0.5f
                        ? new Color(0.38f, 0.52f, 0.36f)
                        : new Color(0.62f, 0.42f, 0.28f)) * rib;
                    if (v > 0.4f)
                        c *= 0.7f;
                }
                // Vinheta lateral.
                float vig = 1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 1.15f, 2f) * 0.55f;
                tex.SetPixel(x, y, c * vig);
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static Material UnlitMat(Texture2D tex)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Unlit/Texture");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
        Material m = new Material(s);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        return m;
    }
}
