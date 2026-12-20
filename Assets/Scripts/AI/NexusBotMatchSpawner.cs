using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class NexusBotMatchSpawner : MonoBehaviour
{
    [Header("Match Setup")]
    public GameObject botPrefab;
    public Transform[] spawnPoints;
    [Min(1)] public int botCount = 5;
    public bool spawnOnStart = false;
    public bool matchActive;

    [Header("Enemy respawn")]
    [SerializeField] private bool respawnEnemyBots = true;
    [SerializeField, Min(1f)] private float respawnDelay = 4.5f;

    private sealed class EnemySlot
    {
        public Transform spawnPoint;
        public GameObject instance;
        public float respawnAt;
        public int serial;
    }

    private readonly List<GameObject> spawnedBots = new List<GameObject>();
    private readonly List<EnemySlot> enemySlots = new List<EnemySlot>();

    public GameObject BotPrefab => botPrefab;
    public IReadOnlyList<GameObject> SpawnedBots => spawnedBots;
    public bool EnemyRespawnEnabled => respawnEnemyBots;
    public float RespawnDelay => respawnDelay;
    public int PendingRespawnCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < enemySlots.Count; i++)
            {
                EnemySlot slot = enemySlots[i];
                if ((slot.instance == null || !slot.instance.activeInHierarchy) && slot.respawnAt > 0f)
                    count++;
            }
            return count;
        }
    }

    public void SetEnemyRespawnEnabled(bool enabled)
    {
        respawnEnemyBots = enabled;
        if (!enabled)
        {
            for (int i = 0; i < enemySlots.Count; i++)
                enemySlots[i].respawnAt = 0f;
        }
    }

    public int ActiveEnemyCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < enemySlots.Count; i++)
            {
                GameObject bot = enemySlots[i].instance;
                if (bot != null && bot.activeInHierarchy)
                    count++;
            }
            return count;
        }
    }

    private void Awake()
    {
        ResolveSpawnPoints();
    }

    private void Start()
    {
        if (spawnOnStart)
            StartMatch();
    }

    private void Update()
    {
        CleanupDestroyedReferences();
        if (!matchActive || !respawnEnemyBots)
            return;

        for (int i = 0; i < enemySlots.Count; i++)
        {
            EnemySlot slot = enemySlots[i];
            if (slot.instance != null && slot.instance.activeInHierarchy)
                continue;

            if (slot.respawnAt <= 0f)
            {
                slot.respawnAt = Time.time + respawnDelay;
                continue;
            }

            if (Time.time >= slot.respawnAt)
                SpawnEnemyInSlot(slot);
        }
    }

    public void StartMatch()
    {
        if (matchActive)
            return;

        if (botPrefab == null)
        {
            Debug.LogError("NexusBotMatchSpawner: botPrefab is not assigned.", this);
            return;
        }

        ResolveSpawnPoints();
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("NexusBotMatchSpawner: no Bot_Spawn_ markers were found.", this);
            return;
        }

        if (spawnedBots.Count > 0)
            EndMatch();

        enemySlots.Clear();
        int wanted = Mathf.Max(1, botCount);
        for (int i = 0; i < wanted; i++)
        {
            Transform point = spawnPoints[i % spawnPoints.Length];
            if (point == null)
                continue;

            EnemySlot slot = new EnemySlot
            {
                spawnPoint = point,
                serial = i + 1,
                respawnAt = 0f
            };
            enemySlots.Add(slot);
            SpawnEnemyInSlot(slot);
        }

        matchActive = ActiveEnemyCount > 0;
        if (!matchActive)
            Debug.LogError("NexusBotMatchSpawner: no enemy bots could be spawned.", this);
        else
            Debug.Log("[NEXUS STRIKE] Enemy team ready: " + ActiveEnemyCount + " bots.", this);
    }

    private void SpawnEnemyInSlot(EnemySlot slot)
    {
        if (slot == null || slot.spawnPoint == null || botPrefab == null)
            return;

        int pointCount = Mathf.Max(1, spawnPoints != null ? spawnPoints.Length : 1);
        int spawnIndex = (slot.serial - 1) % pointCount;
        int spawnCycle = (slot.serial - 1) / pointCount;
        Vector3 position = ResolveSpawnPosition(slot.spawnPoint, spawnIndex, spawnCycle);
        GameObject bot = Instantiate(botPrefab, position, slot.spawnPoint.rotation);
        bot.name = "NEXUS_Enemy_" + slot.serial.ToString("00");
        EnsureBotComponents(bot, 1);
        slot.instance = bot;
        slot.respawnAt = 0f;
        spawnedBots.Add(bot);
    }

    public void SpawnAdditionalBots(int teamId, int count, Transform[] points, string namePrefix)
    {
        if (botPrefab == null || points == null || points.Length == 0 || count <= 0)
        {
            Debug.LogWarning("NexusBotMatchSpawner: squad could not spawn; prefab, points or count are invalid.", this);
            return;
        }

        int spawned = 0;
        for (int i = 0; i < count; i++)
        {
            Transform point = points[i % points.Length];
            if (point == null)
                continue;

            Vector3 position = ResolveSpawnPosition(point, i % points.Length, i / points.Length);
            GameObject bot = Instantiate(botPrefab, position, point.rotation);
            bot.name = namePrefix + "_" + (i + 1).ToString("00");
            EnsureBotComponents(bot, teamId);
            spawnedBots.Add(bot);
            spawned++;
        }

        Debug.Log("[NEXUS STRIKE] Spawned " + spawned + " member(s) for team " + teamId + ".", this);
    }

    private static Vector3 ResolveSpawnPosition(Transform spawnPoint, int spawnIndex, int spawnCycle)
    {
        if (spawnPoint == null)
            return Vector3.zero;

        Vector3 basePosition = ResolveGroundPosition(spawnPoint.position);
        if (spawnCycle <= 0)
            return basePosition;

        // More bots than markers must not be instantiated on top of each other.
        // Keep the first wave on its authored markers and distribute overflow
        // around the corresponding marker, checking the character capsule.
        float radius = 1.25f * spawnCycle;
        float startAngle = (spawnIndex * 47f + spawnCycle * 23f) * Mathf.Deg2Rad;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = startAngle + attempt * 30f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            Vector3 candidate = ResolveGroundPosition(basePosition + offset);

            Vector3 lower = candidate + Vector3.up * 0.34f;
            Vector3 upper = candidate + Vector3.up * 1.52f;
            if (!Physics.CheckCapsule(lower, upper, 0.25f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return candidate;
        }

        // Preserve the authored location as a last resort if every offset is blocked.
        return basePosition;
    }

    private static Vector3 ResolveGroundPosition(Vector3 requestedPosition)
    {
        Vector3 origin = requestedPosition + Vector3.up * 2.5f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            requestedPosition.y = hit.point.y;
        }

        return requestedPosition;
    }

    private static void EnsureBotComponents(GameObject bot, int teamId)
    {
        if (bot == null)
            return;

        CharacterController controller = bot.GetComponent<CharacterController>();
        if (controller == null)
            controller = bot.AddComponent<CharacterController>();

        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        controller.height = 1.86f;
        controller.radius = 0.29f;
        controller.center = new Vector3(0f, 0.93f, 0f);
        controller.stepOffset = 0.28f;
        controller.skinWidth = 0.035f;
        controller.slopeLimit = 50f;
        controller.minMoveDistance = 0f;
        controller.enabled = wasEnabled;

        FPSDamageable damageable = bot.GetComponent<FPSDamageable>();
        if (damageable == null)
            damageable = bot.AddComponent<FPSDamageable>();
        damageable.health = 100;

        NexusTeamMember team = bot.GetComponent<NexusTeamMember>();
        if (team == null)
            team = bot.AddComponent<NexusTeamMember>();
        team.SetTeam(teamId);

        if (bot.GetComponent<NexusAnimatorDriver>() == null)
            bot.AddComponent<NexusAnimatorDriver>();
        NormalizeSingleCharacter(bot);
        if (bot.GetComponent<NexusWorldBoundsGuard>() == null)
            bot.AddComponent<NexusWorldBoundsGuard>();
        if (bot.GetComponent<NexusBotAI>() == null)
            bot.AddComponent<NexusBotAI>();
        if (bot.GetComponent<NexusAnimatorDriver>() == null)
            bot.AddComponent<NexusAnimatorDriver>();
    }

    // 337 (absorvido de 284/285/291): um personagem so, em escala humana.
    // As camadas procedurais estao congeladas e nao recriam boneco; aqui so
    // garantimos que nenhum residuo procedural do prefab apareca junto do
    // modelo original e que o modelo original esteja visivel. Nunca
    // desativa a raiz do bot.
    public static void NormalizeSingleCharacter(GameObject bot)
    {
        Transform[] all = bot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            string n = all[i].name;
            if (n.StartsWith("NEXUS_R8_") || n.StartsWith("NEXUS_R282_") ||
                n.StartsWith("NEXUS_R283_") || n == "NEXUS_R12_Detail" ||
                n.StartsWith("NEXUS_R12_Part") || n.StartsWith("NEXUS_R12_Plate"))
                all[i].gameObject.SetActive(false);
        }
        // 341: bot ja vestido com o soldado Meshy (o boneco 3D criado
        // junto das armas, pedido do Gilson apos a 340 mostrar boneco
        // verde). Respawn/reativacao NUNCA religa os corpos do prefab:
        // so o Meshy fica visivel, animators do prefab desligados.
        Transform meshy = null;
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == "NEXUS_Meshy_BotSoldier" ||
                all[i].name == "NEXUS_Meshy_Soldado")
                meshy = all[i];
        if (meshy != null)
        {
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == "LowPolySoldier_Visual")
                    all[i].gameObject.SetActive(false);
            Renderer[] meshyRenderers =
                bot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < meshyRenderers.Length; i++)
            {
                if (meshyRenderers[i] == null)
                    continue;
                bool isMeshy = meshyRenderers[i].transform == meshy ||
                    meshyRenderers[i].transform.IsChildOf(meshy);
                meshyRenderers[i].enabled = isMeshy;
                if (isMeshy)
                    // 344 FPS: sombra de bot desligada tambem no
                    // respawn (Normalize religava e custava frame).
                    meshyRenderers[i].shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Animator[] prefabAnimators =
                bot.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < prefabAnimators.Length; i++)
                if (prefabAnimators[i] != null)
                    prefabAnimators[i].enabled = false;
            Vector3 meshyEuler = bot.transform.eulerAngles;
            bot.transform.rotation = Quaternion.Euler(0f, meshyEuler.y, 0f);
            return;
        }
        // 338: prefab tem DOIS corpos (camo detalhado + LowPoly verde em
        // T-pose). Reativar todos os renderers ressuscitava o verde sobre o
        // camo (prints 337). Um corpo so: camo visivel, verde desligado
        // (so renderers; raiz/bones/animator continuam vivos).
        Transform lowPoly = null;
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == "LowPolySoldier_Visual") lowPoly = all[i];
        // 339: duplicado verde desligado POR INTEIRO (GameObject + animator
        // dele), nao so renderers. So renderer desligado ainda deixava o
        // animator do verde vivo e qualquer religada trazia o boneco de
        // volta (print 338: verde de cabeca para baixo, sem o camo).
        if (lowPoly != null)
        {
            // 358 print 357: duplicado verde deitado visivel.
            // GameObject + Animator + renderers desligados, nao
            // so o GameObject (religada de renderer nao traz).
            Animator[] lowAnimators =
                lowPoly.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < lowAnimators.Length; i++)
                if (lowAnimators[i] != null)
                    lowAnimators[i].enabled = false;
            Renderer[] lowRenderers =
                lowPoly.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < lowRenderers.Length; i++)
                if (lowRenderers[i] != null)
                    lowRenderers[i].enabled = false;
            lowPoly.gameObject.SetActive(false);
        }
        // Bot sempre em pe: spawn/respawn nunca herda pitch/roll.
        Vector3 euler = bot.transform.eulerAngles;
        bot.transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
        Renderer[] renderers = bot.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(bot.transform.position, Vector3.zero);
        bool hasBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null)
                continue;
            bool duplicate = lowPoly != null &&
                (r.transform == lowPoly || r.transform.IsChildOf(lowPoly));
            // 350: NUNCA invisivel. O verde duplicado fica
            // desligado, mas o corpo camo do prefab aparece ate o
            // soldado Meshy vestir (loop 0,5s) - na 349 o rigado
            // nao renderizou e, com tudo escondido, o bot sumiu
            // da partida atirando invisivel.
            r.enabled = !duplicate;
            if (duplicate || !r.gameObject.activeInHierarchy)
                continue;
            // Sombra so do corpo principal: custo curto no celular.
            r.shadowCastingMode = r is SkinnedMeshRenderer
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (r is SkinnedMeshRenderer)
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
        }
        // Animator do corpo camo (raiz) ligado e dirigido; o do verde nao.
        // 339: qualquer animator filho (duplicado) fica desligado e sem
        // root motion, para nenhum clip girar o corpo.
        Animator rootAnimator = bot.GetComponent<Animator>();
        Animator[] animators = bot.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null || animators[i] == rootAnimator)
                continue;
            animators[i].enabled = false;
        }
        if (rootAnimator != null && rootAnimator.runtimeAnimatorController != null)
        {
            rootAnimator.enabled = true; // 350: camo anima ate o Meshy vestir
            rootAnimator.applyRootMotion = false;
        }
        NexusAnimatorDriver driver = bot.GetComponent<NexusAnimatorDriver>();
        if (driver != null && rootAnimator != null)
            driver.SetTarget(rootAnimator);
        // Escala humana: corrige so fora da faixa, sem encolher quem ja esta certo.
        if (hasBounds && bounds.size.y > 0.1f &&
            (bounds.size.y > 2.15f || bounds.size.y < 1.35f))
        {
            float factor = Mathf.Clamp(1.80f / bounds.size.y, 0.5f, 2f);
            bot.transform.localScale = bot.transform.localScale * factor;
        }
    }

    private void ResolveSpawnPoints()
    {
        List<Transform> found = new List<Transform>();
        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] != null)
                    found.Add(spawnPoints[i]);
            }
        }

        if (found.Count == 0)
        {
            Transform[] all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (Transform item in all)
            {
                if (item != null && item.name.StartsWith("Bot_Spawn_"))
                    found.Add(item);
            }
        }

        found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        spawnPoints = found.ToArray();
    }

    private void CleanupDestroyedReferences()
    {
        for (int i = spawnedBots.Count - 1; i >= 0; i--)
        {
            if (spawnedBots[i] == null)
                spawnedBots.RemoveAt(i);
        }
    }

    public void EndMatch()
    {
        for (int i = spawnedBots.Count - 1; i >= 0; i--)
        {
            if (spawnedBots[i] != null)
                Destroy(spawnedBots[i]);
        }

        spawnedBots.Clear();
        enemySlots.Clear();
        matchActive = false;
    }
}
