using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class NexusBotAI : MonoBehaviour
{
    private static readonly float[] ObstacleSteeringAngles =
        { 0f, -30f, 30f, -60f, 60f, -100f, 100f, 145f, -145f, 180f };
    [Header("Targeting")]
    [SerializeField] private float detectionRange = 42f;
    [SerializeField] private float attackRange = 22f;
    [SerializeField] private float fireInterval = 0.9f;
    [SerializeField] private int damagePerShot = 8;
    [SerializeField] private LayerMask obstacleMask = ~0;
    [SerializeField, Min(0.5f)] private float targetMemoryDuration = 3.5f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.4f;
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float stoppingDistance = 13f;
    [SerializeField] private float obstacleCheckDistance = 2.2f;

    private CharacterController controller;
    private FPSDamageable target;
    private Vector3 lastKnownTargetPosition;
    private float lastKnownTargetAt = -100f;
    private bool hasLastKnownTarget;
    private float nextShot;
    private float flashUntil;
    public bool IsFlashed => Time.time < flashUntil;
    // 344: estado publico p/ animacao do corpo (NexusMeshyAssets le):
    // combate, tiro recente (recoil), dano recente (flinch), vida.
    public bool IsInCombat => target != null;
    public float LastShotAt { get; private set; } = -10f;
    public float LastDamagedAt { get; private set; } = -10f;
    public float HealthFraction => selfDamageable != null
        ? Mathf.Clamp01(selfDamageable.health / 100f) : 1f;
    // 344: agressividade por modo (lobby define): Defuse tatico,
    // DM/Squad normal, Treino zero (HoldFire ja cobre o tiro).
    public static float ModeAggression = 1f;
    // Round 7 training range toggles (set by NexusRound7Overlay).
    public static bool HoldFire;
    public static bool FreezeMovement;
    private float slowUntil;
    private float verticalVelocity;
    private float retargetAt;
    private float targetAcquiredAt;
    private Vector3 wanderDirection;
    
    public enum BotDifficulty { Recruit, Soldier, Elite }
    [Header("Difficulty")]
    [SerializeField] private BotDifficulty difficulty = BotDifficulty.Soldier;
    [SerializeField] private float strafeInterval = 1.1f;

    [Header("Hearing & Investigation")]
    [SerializeField] private float hearingSensitivity = 1f;
    [SerializeField] private float investigateSpeedMultiplier = 0.8f;
    [SerializeField] private float investigateDuration = 5f;
    private Vector3 lastHeardPosition;
    private float investigateUntil;
    private bool hasHeardNoise;
private float wanderUntil;
    private float strafeDir = 1f;
    private float nextStrafeAt;
    private float nextFootstepAt;
    private FPSDamageable selfDamageable;
    private int cachedOwnTeamId = int.MinValue;
    private Vector3 objectiveDestination;
    private bool hasObjectiveDestination;
    private float nextGrenadeAt;
    private Vector3 cachedSteering;
    // 344: rajada, flanco, LOS em cache e callout de equipe.
    private int burstLeft;
    private float burstPauseUntil;
    private float flankSide = 1f;
    private bool losCached;
    private float nextLosAt;
    private bool componentsReady;

    public int TeamId
    {
        get
        {
            if (cachedOwnTeamId == int.MinValue)
            {
                NexusTeamMember ownTeam = GetComponent<NexusTeamMember>();
                cachedOwnTeamId = ownTeam != null ? ownTeam.TeamId : 1;
            }
            return cachedOwnTeamId;
        }
    }

    /// <summary>Defuse objective orders: move to and hold this point when not in a gunfight.</summary>
    public void SetObjectiveDestination(Vector3 destination)
    {
        objectiveDestination = destination;
        hasObjectiveDestination = true;
    }

    public void ClearObjectiveDestination()
    {
        hasObjectiveDestination = false;
    }
    private Vector3 cachedSteeringInput;
    private float nextSteeringAt;

    private void OnValidate()
    {
        detectionRange = Mathf.Clamp(detectionRange, 5f, 100f);
        attackRange = Mathf.Clamp(attackRange, 3f, detectionRange);
        fireInterval = Mathf.Clamp(fireInterval, 0.25f, 3f);
        damagePerShot = Mathf.Clamp(damagePerShot, 1, 30);
        targetMemoryDuration = Mathf.Clamp(targetMemoryDuration, 0.5f, 10f);
        moveSpeed = Mathf.Clamp(moveSpeed, 0.5f, 7f);
        turnSpeed = Mathf.Clamp(turnSpeed, 1f, 20f);
        gravity = Mathf.Clamp(gravity, -40f, -5f);
        stoppingDistance = Mathf.Clamp(stoppingDistance, 2f, attackRange);
        obstacleCheckDistance = Mathf.Clamp(obstacleCheckDistance, 0.5f, 5f);
        strafeInterval = Mathf.Clamp(strafeInterval, 0.35f, 4f);
        hearingSensitivity = Mathf.Clamp(hearingSensitivity, 0.1f, 3f);
        investigateSpeedMultiplier = Mathf.Clamp(investigateSpeedMultiplier, 0.25f, 1.5f);
        investigateDuration = Mathf.Clamp(investigateDuration, 0.5f, 12f);
    }

    private void Awake()
    {
        // 338 jogabilidade: prefab serializado antigo deixava bot lento,
        // parado a 13m e atirando fraco. Valores de FPS tatico mobile.
        detectionRange = Mathf.Max(detectionRange, 55f);
        attackRange = Mathf.Max(attackRange, 26f);
        fireInterval = Mathf.Min(fireInterval, 0.55f);
        damagePerShot = Mathf.Max(damagePerShot, 7);
        moveSpeed = Mathf.Max(moveSpeed, 4.3f);
        stoppingDistance = Mathf.Min(stoppingDistance, 8.5f);
        flankSide = Random.value < 0.5f ? -1f : 1f;
        EnsureComponents();

        // Stagger the first perception tick so a large bot wave does not scan
        // the whole scene on the same frame.
        retargetAt = Time.time + Random.Range(0.05f, 0.85f);
        nextStrafeAt = Time.time + Random.Range(0f, Mathf.Max(0.35f, strafeInterval));
    }

    private void EnsureComponents()
    {
        if (componentsReady)
            return;
        if (controller == null)
        {
            controller = GetComponent<CharacterController>();
            if (controller == null) controller = gameObject.AddComponent<CharacterController>();
        }

        if (selfDamageable == null)
        {
            selfDamageable = GetComponent<FPSDamageable>();
            if (selfDamageable != null) selfDamageable.Damaged += OnDamaged;
        }
        componentsReady = controller != null;
    }

    private void OnDestroy()
    {
        if (selfDamageable != null) selfDamageable.Damaged -= OnDamaged;
    }

    private void OnDamaged(int amount)
    {
        // Round 7: hit reaction - bot slows briefly when tagged.
        slowUntil = Time.time + 0.6f;
        LastDamagedAt = Time.time;
        // 344: levou tiro sem ver o atirador: vira pra direcao do
        // ultimo conhecido/ruido em vez de seguir andando reto.
        if (target == null && hasLastKnownTarget)
            retargetAt = Mathf.Min(retargetAt, Time.time + 0.15f);
        if (target == null) return;
        // Return fire faster when hit.
        nextShot = Mathf.Min(nextShot, Time.time + ReactionDelay() * 0.5f);
    }

    private float Accuracy()
    {
        float baseAccuracy;
        switch (difficulty)
        {
            case BotDifficulty.Recruit: baseAccuracy = 0.45f; break;
            case BotDifficulty.Elite: baseAccuracy = 0.92f; break;
            default: baseAccuracy = 0.72f; break;
        }
        // Adaptive: bots sharpen slightly as the player racks up session kills.
        float adapt = Mathf.Clamp(0.9f + NexusAccountProgression.SessionKills * 0.01f, 0.9f, 1.12f);
        return Mathf.Clamp01(baseAccuracy * adapt);
    }

    private float ReactionDelay()
    {
        switch (difficulty)
        {
            case BotDifficulty.Recruit: return 0.55f;
            case BotDifficulty.Elite: return 0.12f;
            default: return 0.3f;
        }
    }

    public void ApplyFlash(float duration)
    {
        flashUntil = Mathf.Max(flashUntil, Time.time + Mathf.Max(0.1f, duration));
        target = null;
        hasHeardNoise = false;
        hasLastKnownTarget = false;
        retargetAt = flashUntil + Random.Range(0f, 0.35f);
    }

    private float SpeedMultiplier()
    {
        float hitSlow = Time.time < slowUntil ? 0.55f : 1f;
        switch (difficulty)
        {
            case BotDifficulty.Recruit: return 0.85f * hitSlow;
            case BotDifficulty.Elite: return 1.25f * hitSlow;
            default: return hitSlow;
        }
    }

private void Update()
    {
        EnsureComponents();
        if (Time.time < flashUntil || FreezeMovement)
        {
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
            return;
        }

        // A null target waits for its staggered first scan; an eliminated target
        // triggers an immediate replacement scan.
        bool targetInvalid = target != null &&
            (!target.gameObject.activeInHierarchy || target.health <= 0);
        if (targetInvalid)
        {
            target = null;
            hasLastKnownTarget = false;
        }
        if (Time.time >= retargetAt || targetInvalid)
        {
            AcquireTarget();
            retargetAt = Time.time + Random.Range(0.6f, 1.0f);
        }

        Vector3 desired = Vector3.zero;
        if (target != null)
        {
            bool targetVisible = HasLineOfSight();
            if (targetVisible)
            {
                lastKnownTargetPosition = target.transform.position;
                lastKnownTargetAt = Time.time;
                hasLastKnownTarget = true;
            }

            Vector3 targetPosition = targetVisible ? target.transform.position : lastKnownTargetPosition;
            Vector3 toTarget = targetPosition - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            if (distance > 0.01f)
            {
                Vector3 direction = toTarget.normalized;
                if (distance > stoppingDistance)
                {
                    // 344 flanco: aproxima em diagonal pelo lado do
                    // bot (cada um tem o seu), nao em fila reta pro
                    // jogador. Perto do alcance, fecha pro centro.
                    Vector3 flank = Vector3.Cross(Vector3.up, direction) *
                        flankSide * Mathf.Clamp01((distance - stoppingDistance) / 14f) * 0.55f;
                    desired = AvoidObstacles(direction + flank);
                }
                else if (HealthFraction < 0.35f && distance < 7f)
                {
                    // 344: vida baixa recua de lado procurando respiro
                    // (cover), em vez de trocar tiro ate morrer parado.
                    Vector3 retreat = -direction * 0.7f +
                        Vector3.Cross(Vector3.up, direction) * flankSide * 0.7f;
                    desired = AvoidObstacles(retreat) * 0.85f;
                }
                else if (distance <= attackRange)
                {
                    // Short lateral strafes keep bots from standing still in gunfights.
                    if (Time.time >= nextStrafeAt)
                    {
                        strafeDir = Random.value < 0.5f ? -1f : 1f;
                        nextStrafeAt = Time.time + Mathf.Max(0.35f, strafeInterval);
                    }
                    // Hold the angle: slow lateral drift, not a dance.
                    desired = AvoidObstacles(transform.right * strafeDir) * 0.24f;
                }

                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
                if (distance <= attackRange && targetVisible) TryShoot();
                if (targetVisible && distance >= 8f && distance <= 20f &&
                    Time.time >= nextGrenadeAt && Random.value < 0.35f)
                {
                    nextGrenadeAt = Time.time + Random.Range(14f, 24f);
                    NexusGrenadeSystem.ThrowFrom(transform.position + Vector3.up * 1.5f,
                        target.transform.position, TeamId);
                }
            }
        }
        else if (hasLastKnownTarget && Time.time - lastKnownTargetAt <= targetMemoryDuration)
        {
            Vector3 toLastKnown = lastKnownTargetPosition - transform.position;
            toLastKnown.y = 0f;
            if (toLastKnown.magnitude > 1.4f)
            {
                Vector3 direction = toLastKnown.normalized;
                desired = AvoidObstacles(direction) * investigateSpeedMultiplier;
                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
            }
            else
            {
                hasLastKnownTarget = false;
                wanderUntil = Time.time + 1.2f;
            }
        }
        else if (hasHeardNoise && Time.time < investigateUntil)
        {
            Vector3 toNoise = lastHeardPosition - transform.position;
            toNoise.y = 0f;
            if (toNoise.magnitude > 1.4f)
            {
                Vector3 direction = toNoise.normalized;
                desired = AvoidObstacles(direction) * investigateSpeedMultiplier;
                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
            }
            else
            {
                hasHeardNoise = false;
                investigateUntil = Time.time + 1.2f;
                wanderUntil = Time.time + 1.2f;
            }
        }
        else if (hasObjectiveDestination)
        {
            Vector3 toObjective = objectiveDestination - transform.position;
            toObjective.y = 0f;
            if (toObjective.magnitude > 1.1f)
            {
                Vector3 direction = toObjective.normalized;
                desired = AvoidObstacles(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(direction, Vector3.up), turnSpeed * Time.deltaTime);
            }
            else
            {
                // Holding the site/device: slow angle drift, weapon ready.
                if (Time.time >= nextStrafeAt)
                {
                    strafeDir = Random.value < 0.5f ? -1f : 1f;
                    nextStrafeAt = Time.time + Mathf.Max(0.6f, strafeInterval);
                }
                desired = AvoidObstacles(transform.right * strafeDir) * 0.18f;
            }
        }
        else
        {
            hasHeardNoise = false;
            if (Time.time >= wanderUntil)
            {
                Vector2 random = Random.insideUnitCircle.normalized;
                wanderDirection = new Vector3(random.x, 0f, random.y);
                wanderUntil = Time.time + Random.Range(1.5f, 3.5f);
            }
            desired = AvoidObstacles(wanderDirection) * 0.35f;
            if (desired.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(desired), turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = desired * moveSpeed * SpeedMultiplier() + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // Audible bot footsteps: sound is information in a tactical FPS.
        // Spatial playback makes direction/distance readable on iPhone.
        if (desired.sqrMagnitude > 0.04f && controller.isGrounded &&
            Time.time >= nextFootstepAt)
        {
            nextFootstepAt = Time.time + 0.44f;
            NexusGameAudio.PlayFootstep(transform.position, 0.5f);
        }
    }

private void AcquireTarget()
    {
        IReadOnlyList<FPSDamageable> candidates = FPSDamageable.ActiveInstances;
        if (cachedOwnTeamId == int.MinValue)
        {
            NexusTeamMember ownTeam = GetComponent<NexusTeamMember>();
            cachedOwnTeamId = ownTeam != null ? ownTeam.TeamId : 1;
        }
        int ownTeamId = cachedOwnTeamId;
        float best = detectionRange;
        FPSDamageable chosen = null;
        Vector3 eye = transform.position + Vector3.up * 1.62f; // 344: olho na cabeca, nao acima dela

        // Iterate the active-damageable registry instead of allocating a new
        // scene-wide array for every bot's periodic target scan.
        for (int i = 0; i < candidates.Count; i++)
        {
            FPSDamageable candidate = candidates[i];
            if (candidate == null || candidate == selfDamageable ||
                !candidate.gameObject.activeInHierarchy || candidate.health <= 0)
                continue;

            int candidateTeamId = NexusTeamMember.ResolveTeam(candidate.gameObject);
            if (candidateTeamId < 0 || candidateTeamId == ownTeamId)
                continue;

            NexusPlayerHealth playerTarget = candidate.GetComponent<NexusPlayerHealth>();
            if (playerTarget == null) playerTarget = candidate.GetComponentInParent<NexusPlayerHealth>();
            if (playerTarget != null && (playerTarget.IsDead || playerTarget.IsSpawnProtected))
                continue;

            Vector3 point = candidate.transform.position + Vector3.up * 0.8f;
            Vector3 delta = point - eye;
            float distance = delta.magnitude;
            if (distance >= best || distance < 0.01f) continue;
            float angle = Vector3.Angle(transform.forward, delta.normalized);
            if (angle > 58f) continue; // 344: FOV tatico
            if (!HasSightTo(candidate)) continue;
            best = distance;
            chosen = candidate;
        }

        bool freshContact = target == null && chosen != null;
        if (target != chosen)
            targetAcquiredAt = Time.time;
        target = chosen;
        if (chosen != null)
        {
            lastKnownTargetPosition = chosen.transform.position;
            lastKnownTargetAt = Time.time;
            hasLastKnownTarget = true;
            hasHeardNoise = false;
            // 344 callout: contato novo avisa aliados proximos, que
            // investigam o ponto (equipe, nao bots isolados).
            if (freshContact)
                ShareCallout(chosen.transform.position);
        }
    }

private Vector3 AvoidObstacles(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return Vector3.zero;

        direction.Normalize();
        // Steering fan is up to 10 spherecasts; at 60 FPS per bot that is
        // the AI's biggest physics cost on iPhone. Recompute at ~8 Hz or
        // when the desired direction changes materially.
        if (Time.time < nextSteeringAt &&
            Vector3.Dot(direction, cachedSteeringInput) > 0.92f)
            return cachedSteering;
        nextSteeringAt = Time.time + 0.12f;
        cachedSteeringInput = direction;
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        float checkDistance = Mathf.Max(0.6f, obstacleCheckDistance);
        // Test a short steering fan instead of reversing blindly when both
        // immediate sides are blocked. This helps bots escape corners and crates.
        for (int i = 0; i < ObstacleSteeringAngles.Length; i++)
        {
            Vector3 candidate = Quaternion.AngleAxis(ObstacleSteeringAngles[i], Vector3.up) * direction;
            if (!Physics.SphereCast(origin, 0.28f, candidate, out RaycastHit hit,
                checkDistance, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                cachedSteering = candidate;
                return candidate;
            }
        }

        cachedSteering = Vector3.zero;
        return Vector3.zero;
    }

private bool HasSightTo(FPSDamageable candidate)
    {
        Vector3 origin = transform.position + Vector3.up * 1.62f;
        Vector3 point = candidate.transform.position + Vector3.up * 1.0f;
        Vector3 delta = point - origin;
        if (delta.sqrMagnitude < 0.01f) return true;
        if (Physics.Raycast(origin, delta.normalized, out RaycastHit hit, delta.magnitude + 0.15f, obstacleMask, QueryTriggerInteraction.Collide))
            return hit.collider.GetComponentInParent<FPSDamageable>() == candidate;
        return false;
    }

    private bool HasLineOfSight()
    {
        if (target == null)
            return false;
        // 344: LOS a ~12 Hz por bot (antes raycast todo frame +
        // outro no TryShoot). 80 ms nao muda a leitura do combate
        // e corta fisica repetida no iPhone.
        if (Time.time >= nextLosAt)
        {
            nextLosAt = Time.time + 0.08f;
            losCached = HasSightTo(target);
        }
        return losCached;
    }

    private void TryShoot()
    {
        if (HoldFire) return;
        if (target == null || Time.time < nextShot ||
            Time.time < targetAcquiredAt + ReactionDelay())
            return;

        if (Time.time < burstPauseUntil)
            return;
        // 344 rajada de FPS tatico: 3-5 tiros, pausa curta
        // reposicionando. Antes era tiro metronomico sem parar.
        if (burstLeft <= 0)
            burstLeft = Random.Range(3, 6);
        burstLeft--;
        float interval = fireInterval / Mathf.Max(0.5f, ModeAggression);
        nextShot = Time.time + interval + Random.Range(-0.05f, 0.08f);
        if (burstLeft <= 0)
            burstPauseUntil = Time.time + Random.Range(0.45f, 0.85f) /
                Mathf.Max(0.5f, ModeAggression);
        LastShotAt = Time.time;
        NexusGameAudio.PlayBotShot(transform.position);
        // Fair accuracy: bots are dangerous up close, readable at range.
        float shotDistance = Vector3.Distance(transform.position, target.transform.position);
        float fairAccuracy = Accuracy() * Mathf.Clamp(
            1.15f - (shotDistance / Mathf.Max(1f, attackRange)) * 0.5f, 0.45f, 1f);
        // Alvo correndo de lado e mais dificil de acertar; bot
        // correndo tambem perde precisao (padrao FPS mobile).
        CharacterController targetController =
            target.GetComponent<CharacterController>();
        if (targetController != null)
        {
            Vector3 tv = targetController.velocity;
            float lateral = Mathf.Abs(Vector3.Dot(
                new Vector3(tv.x, 0f, tv.z), transform.right));
            fairAccuracy *= Mathf.Clamp(1f - lateral * 0.045f, 0.55f, 1f);
        }
        if (controller != null && controller.velocity.sqrMagnitude > 9f)
            fairAccuracy *= 0.8f;
        if (target != null && Random.value <= fairAccuracy)
            target.TakeDamage(damagePerShot);
    }


private void OnEnable()
    {
        NexusNoiseSystem.NoiseEmitted += HearNoise;
        // 339: respawn/reativacao reaplica um corpo so e em pe; nada de
        // duplicado verde ressuscitar entre mortes (print 338).
        NexusBotMatchSpawner.NormalizeSingleCharacter(gameObject);
    }

    private void OnDisable()
    {
        NexusNoiseSystem.NoiseEmitted -= HearNoise;
    }

    public void ReceiveCallout(Vector3 position)
    {
        if (target != null || Time.time < flashUntil)
            return;
        lastKnownTargetPosition = position;
        lastKnownTargetAt = Time.time;
        hasLastKnownTarget = true;
    }

    private void ShareCallout(Vector3 position)
    {
        IReadOnlyList<FPSDamageable> all = FPSDamageable.ActiveInstances;
        for (int i = 0; i < all.Count; i++)
        {
            FPSDamageable ally = all[i];
            if (ally == null || ally == selfDamageable ||
                !ally.gameObject.activeInHierarchy || ally.health <= 0)
                continue;
            if (NexusTeamMember.ResolveTeam(ally.gameObject) != TeamId)
                continue;
            if (Vector3.Distance(ally.transform.position,
                    transform.position) > 28f)
                continue;
            NexusBotAI bot = ally.GetComponent<NexusBotAI>();
            if (bot != null)
                bot.ReceiveCallout(position);
        }
    }

private void HearNoise(NexusNoiseSystem.NoiseEvent noise)
    {
        if (noise.Source == null || noise.Source == transform || noise.Source.GetComponentInParent<NexusBotAI>() != null)
            return;

        Vector3 delta = noise.Position - transform.position;
        delta.y = 0f;
        float distance = delta.magnitude;
        float effectiveRadius = noise.Radius * hearingSensitivity;
        Vector3 ear = transform.position + Vector3.up * 1.62f;
        Vector3 source = noise.Position + Vector3.up * 0.25f;
        if (Physics.Linecast(ear, source, obstacleMask, QueryTriggerInteraction.Ignore))
            effectiveRadius *= 0.55f;

        if (distance > effectiveRadius) return;
        if (distance > 0.1f)
        {
            lastHeardPosition = noise.Position;
            hasHeardNoise = true;
            investigateUntil = Time.time + investigateDuration;
            target = null;
            hasLastKnownTarget = false;
        }
    }
}