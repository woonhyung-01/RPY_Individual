using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] public LayerMask Obstacles;

    [Header("뼈 감옥")]
    public CageSkeleton cageMonsterPrefab;
    public MonsterData cageMonsterData;
    public float cageCount = 24f;
    public float cageRadius = 7f;
    public float cageDuration = 50f;
    [SerializeField, Min(0f)] private float cageShrinkSpeed;
    public float eilteEventInterval = 50f;
    public int cageInnerNormalCount = 8;
    public float minMonsterDistanceFromPlayer = 3f;

    private float eliteEventTimer = 0f;
    private float nextEliteSpawnAttempt;

    private float spawnPosition = 1.2f;
    private float spawnPadding = 0.5f;

    public Monster[] monsterPrefabs;
    public MonsterData[] monsterDatas;

    private float bossSpawnTime = 300f;
    [SerializeField, Min(0.01f)] private float bossHealthMultiplier = 1f;
    [SerializeField, Min(0.01f)] private float bossSpeedMultiplier = 1f;
    [SerializeField, Min(0f)] private float bossSpawnInvulnerabilityDuration;
    [SerializeField, Min(0f)] private float healthGrowthPerStep;
    private const float HealthGrowthInterval = 20f;
    private int healthGrowthSteps;

    private readonly List<Monster> monsters = new List<Monster>();

    // 프리팹별 오브젝트 풀 관리
    private readonly Dictionary<Monster, ObjectPool<Monster>> monsterPools = new Dictionary<Monster, ObjectPool<Monster>>();
    private readonly Dictionary<Monster, Monster> instanceToPrefab = new Dictionary<Monster, Monster>();
    private ObjectPool<CageSkeleton> cagePool;

    private Camera mainCam;
    private Transform playerTransform;

    private float spawnInterval = 5f;
    private float timer = 0f;
    private float playTime = 0f;

    private bool hasSpawnedBoss = false;
    private float nextBossSpawnAttempt;

    public UiManager uiManager;

    private int wave = 3;
    [SerializeField, Min(0)] private int maxMonstersPerWave;

    private readonly List<int> normalIndex = new List<int>();
    private readonly List<int> eliteIndex = new List<int>();

    private int bossIndex = -1;

    private bool hasStarted = false;

#if UNITY_EDITOR
    private InputAction spawnBossDebugAction;
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private InputAction spawnCageDebugAction;
#endif

    private void Awake()
    {
        mainCam = Camera.main;
        uiManager = FindFirstObjectByType<UiManager>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }

        CategorizeMonsters();
        InitializePools();
        InitializeDebugActions();
    }

    private void InitializeDebugActions()
    {
#if UNITY_EDITOR
        spawnBossDebugAction = new InputAction("SpawnBossDebug", InputActionType.Button, "<Keyboard>/q");
        spawnBossDebugAction.performed += OnSpawnBossDebugPerformed;
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        spawnCageDebugAction = new InputAction("SpawnCageDebug", InputActionType.Button, "<Keyboard>/t");
        spawnCageDebugAction.performed += OnSpawnCageDebugPerformed;
#endif
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        spawnBossDebugAction?.Enable();
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        spawnCageDebugAction?.Enable();
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        spawnBossDebugAction?.Disable();
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        spawnCageDebugAction?.Disable();
#endif
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        if (spawnBossDebugAction != null)
        {
            spawnBossDebugAction.performed -= OnSpawnBossDebugPerformed;
            spawnBossDebugAction.Dispose();
        }
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (spawnCageDebugAction != null)
        {
            spawnCageDebugAction.performed -= OnSpawnCageDebugPerformed;
            spawnCageDebugAction.Dispose();
        }
#endif
    }

#if UNITY_EDITOR
    private void OnSpawnBossDebugPerformed(InputAction.CallbackContext context)
    {
        if (hasSpawnedBoss || (uiManager != null && uiManager.IsRunOver) || Time.timeScale == 0f) return;

        hasSpawnedBoss = SpawnBoss();
    }
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void OnSpawnCageDebugPerformed(InputAction.CallbackContext context)
    {
        if (hasSpawnedBoss || (uiManager != null && uiManager.IsRunOver) || Time.timeScale == 0f) return;

        TrySpawnEliteCageEvent();
    }
#endif

    private void InitializePools()
    {
        monsterPools.Clear();
        instanceToPrefab.Clear();

        for (int i = 0; i < monsterPrefabs.Length; i++)
        {
            Monster prefab = monsterPrefabs[i];
            if (prefab == null || prefab is Boss || monsterPools.ContainsKey(prefab)) continue;

            Monster capturedPrefab = prefab;
            var pool = new ObjectPool<Monster>(
                createFunc: () =>
                {
                    Monster instance = Instantiate(capturedPrefab);
                    instanceToPrefab[instance] = capturedPrefab;
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                actionOnGet: instance =>
                {
                    instance.gameObject.SetActive(true);
                },
                actionOnRelease: instance =>
                {
                    if (instance != null)
                    {
                        instance.gameObject.SetActive(false);
                    }
                },
                actionOnDestroy: instance =>
                {
                    if (instance != null)
                    {
                        instanceToPrefab.Remove(instance);
                        Destroy(instance.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: 20,
                maxSize: 200
            );

            monsterPools.Add(capturedPrefab, pool);
        }

        if (cageMonsterPrefab != null)
        {
            cagePool = new ObjectPool<CageSkeleton>(
                createFunc: () =>
                {
                    CageSkeleton instance = Instantiate(cageMonsterPrefab);
                    instance.gameObject.SetActive(false);
                    return instance;
                },
                actionOnGet: instance =>
                {
                    instance.gameObject.SetActive(true);
                },
                actionOnRelease: instance =>
                {
                    if (instance != null)
                    {
                        instance.gameObject.SetActive(false);
                    }
                },
                actionOnDestroy: instance =>
                {
                    if (instance != null)
                    {
                        Destroy(instance.gameObject);
                    }
                },
                collectionCheck: false,
                defaultCapacity: 32,
                maxSize: 128
            );
        }
    }

    private Monster GetPooledMonster(Monster prefab, Vector2 position)
    {
        if (prefab == null || !monsterPools.TryGetValue(prefab, out ObjectPool<Monster> pool))
        {
            Monster fallback = Instantiate(prefab, position, Quaternion.identity);
            fallback.SetSpawner(this);
            return fallback;
        }

        Monster instance = pool.Get();
        instance.SetSpawner(this);
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        return instance;
    }

    public void ReturnMonsterToPool(Monster monster)
    {
        if (monster == null) return;

        monsters.Remove(monster);

        if (monster is CageSkeleton cage && cagePool != null)
        {
            cagePool.Release(cage);
            return;
        }

        if (instanceToPrefab.TryGetValue(monster, out Monster prefab) &&
            monsterPools.TryGetValue(prefab, out ObjectPool<Monster> pool))
        {
            pool.Release(monster);
            return;
        }

        Destroy(monster.gameObject);
    }

    // 몬스터 타입 분류
    private void CategorizeMonsters()
    {
        normalIndex.Clear();
        eliteIndex.Clear();
        bossIndex = -1;

        int count = Mathf.Min(monsterPrefabs.Length, monsterDatas.Length);

        for (int i = 0; i < count; i++)
        {
            if (monsterPrefabs[i] == null || monsterDatas[i] == null) continue;

            if (monsterPrefabs[i] is Boss)
            {
                bossIndex = i;
            }
            else if (monsterPrefabs[i] is EliteMonster)
            {
                eliteIndex.Add(i);
            }
            else
            {
                normalIndex.Add(i);
            }
        }
    }

    private void Update()
    {
        if (hasSpawnedBoss || (uiManager != null && uiManager.IsRunOver)) return;
        if (Time.timeScale == 0f) return;

        if (!hasStarted)
        {
            hasStarted = true;
            SpawnWave();
        }

        monsters.RemoveAll(monster => monster == null || !monster.gameObject.activeInHierarchy);

        int previousCountdown = Mathf.CeilToInt(bossSpawnTime - playTime);
        playTime += Time.deltaTime;
        int countdown = Mathf.CeilToInt(bossSpawnTime - playTime);
        if (bossIndex >= 0 && countdown < previousCountdown && countdown >= 1 && countdown <= 3)
            GameAudio.Play("countdown", 0.75f);

        int elapsedSteps = Mathf.FloorToInt(playTime / HealthGrowthInterval);
        if (healthGrowthPerStep > 0f && elapsedSteps > healthGrowthSteps)
        {
            float addedHealthFraction = healthGrowthPerStep * (elapsedSteps - healthGrowthSteps);
            foreach (Monster monster in monsters)
                monster.AddBaseHealthFraction(addedHealthFraction);

            healthGrowthSteps = elapsedSteps;
        }

        // 보스 생성
        if (bossIndex >= 0 && playTime >= bossSpawnTime && playTime >= nextBossSpawnAttempt)
        {
            hasSpawnedBoss = SpawnBoss();
            if (hasSpawnedBoss) return;
            nextBossSpawnAttempt = playTime + 1f;
        }

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            SpawnWave();
            timer = 0f;
        }

        // 뼈 감옥 이벤트
        eliteEventTimer += Time.deltaTime;
        if (eliteEventTimer >= eilteEventInterval && playTime >= nextEliteSpawnAttempt)
        {
            if (TrySpawnEliteCageEvent())
                eliteEventTimer = 0f;
            else
                nextEliteSpawnAttempt = playTime + 1f;
        }
    }

    private void SpawnWave()
    {
        int count = Mathf.RoundToInt(wave * 1.5f);
        if (maxMonstersPerWave > 0) count = Mathf.Min(count, maxMonstersPerWave);
        bool spawned = false;

        for (int i = 0; i < count; i++)
        {
            if (CreateMonster())
            {
                spawned = true;
            }
        }

        if (spawned)
        {
            if (wave % 6 == 0 && playTime < bossSpawnTime - 3f) GameAudio.Play("wave_start", 0.5f);
            wave++;
        }
    }

    private bool CreateMonster()
    {
        if (normalIndex.Count == 0) return false;

        Vector2? spawnPos = GetRandomOutOfScreenPosition();
        if (!spawnPos.HasValue) return false;

        int selectedIndex = normalIndex[UnityEngine.Random.Range(0, normalIndex.Count)];

        Monster monster = GetPooledMonster(monsterPrefabs[selectedIndex], spawnPos.Value);
        SetupWaveMonster(monster, monsterDatas[selectedIndex]);
        monsters.Add(monster);

        return true;
    }

    // 뼈 감옥 이벤트
    private bool TrySpawnEliteCageEvent()
    {
        if (playerTransform == null || eliteIndex.Count == 0) return false;

        Vector2 centerPos = playerTransform.position;
        Vector2? elitePos = GetValidInnerCagePosition(centerPos, cageRadius * 0.75f, minMonsterDistanceFromPlayer);
        if (!elitePos.HasValue) return false;

        int selectedElite = eliteIndex[UnityEngine.Random.Range(0, eliteIndex.Count)];
        Monster elite = GetPooledMonster(monsterPrefabs[selectedElite], elitePos.Value);
        SetupWaveMonster(elite, monsterDatas[selectedElite]);
        monsters.Add(elite);

        // 원형 뼈 감옥 생성
        if (cagePool != null && cageMonsterData != null && backgroundRenderer != null)
        {
            int count = Mathf.RoundToInt(cageCount);
            Bounds mapBounds = backgroundRenderer.bounds;
            mapBounds.Expand(new Vector3(-2f * spawnPadding, -2f * spawnPadding));
            var occupiedPositions = new List<Vector2>();

            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Vector2 spawnPos = centerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * cageRadius;

                spawnPos.x = Mathf.Clamp(spawnPos.x, mapBounds.min.x, mapBounds.max.x);
                spawnPos.y = Mathf.Clamp(spawnPos.y, mapBounds.min.y, mapBounds.max.y);
                if (Vector2.Distance(centerPos, spawnPos) < minMonsterDistanceFromPlayer ||
                    !IsValidSpawnPosition(spawnPos) ||
                    occupiedPositions.Exists(position => (position - spawnPos).sqrMagnitude < 1f))
                    continue;

                CageSkeleton cageMob = cagePool.Get();
                cageMob.SetSpawner(this);
                cageMob.transform.SetPositionAndRotation(spawnPos, Quaternion.identity);
                cageMob.Initialize(centerPos, cageDuration, cageShrinkSpeed);
                SetupWaveMonster(cageMob, cageMonsterData);
                monsters.Add(cageMob);
                occupiedPositions.Add(spawnPos);
            }
        }

        // 감옥 내부 일반 몬스터 생성
        if (normalIndex.Count > 0)
        {
            for (int i = 0; i < cageInnerNormalCount; i++)
            {
                int selectedNormal = normalIndex[UnityEngine.Random.Range(0, normalIndex.Count)];
                Vector2? normalPos = GetValidInnerCagePosition(centerPos, cageRadius * 0.8f, minMonsterDistanceFromPlayer);
                if (!normalPos.HasValue) continue;

                Monster normal = GetPooledMonster(monsterPrefabs[selectedNormal], normalPos.Value);
                SetupWaveMonster(normal, monsterDatas[selectedNormal]);
                monsters.Add(normal);
            }
        }

        return true;
    }

    // 감옥 내부의 유효한 생성 위치 탐색
    private Vector2? GetValidInnerCagePosition(Vector2 center, float maxRadius, float minDistanceFromPlayer)
    {
        if (playerTransform == null) return null;

        for (int i = 0; i < 25; i++)
        {
            Vector2 candidate = center + UnityEngine.Random.insideUnitCircle * maxRadius;
            if (!IsValidSpawnPosition(candidate)) continue;

            if (Vector2.Distance(candidate, playerTransform.position) >= minDistanceFromPlayer)
            {
                return candidate;
            }
        }

        return null;
    }

    private void SetupWaveMonster(Monster monster, MonsterData data)
    {
        monster.Setup(data, uiManager);
        monster.AddBaseHealthFraction(healthGrowthPerStep * healthGrowthSteps);
    }

    // 보스 생성
    private bool SpawnBoss()
    {
        if (bossIndex == -1) return false;

        Vector2? spawnPos = GetRandomOutOfScreenPosition() ?? GetFallbackBossPosition();
        if (!spawnPos.HasValue) return false;

        Boss boss = Instantiate((Boss)monsterPrefabs[bossIndex], spawnPos.Value, Quaternion.identity);
        boss.Setup(monsterDatas[bossIndex], uiManager);
        boss.health *= bossHealthMultiplier;
        boss.moveSpeed *= bossSpeedMultiplier;
        boss.SetSpawnInvulnerability(bossSpawnInvulnerabilityDuration);

        for (int i = monsters.Count - 1; i >= 0; i--)
        {
            Monster monster = monsters[i];
            if (monster == null) continue;
            ReturnMonsterToPool(monster);
        }
        monsters.Clear();
        monsters.Add(boss);
        GameAudio.PlayMusic(GameAudio.Track.Boss);
        GameAudio.Play("boss_spawn");

        return true;
    }

    private Vector2? GetFallbackBossPosition()
    {
        if (backgroundRenderer == null || playerTransform == null) return null;

        Bounds bounds = backgroundRenderer.bounds;
        bounds.Expand(new Vector3(-2f * spawnPadding, -2f * spawnPadding));
        if (bounds.size.x <= 0f || bounds.size.y <= 0f) return null;

        Vector2 playerPosition = playerTransform.position;
        Vector2? best = null;
        float bestDistanceSquared = minMonsterDistanceFromPlayer * minMonsterDistanceFromPlayer;
        const int gridSteps = 16;
        for (int x = 0; x <= gridSteps; x++)
        {
            for (int y = 0; y <= gridSteps; y++)
            {
                var position = new Vector2(
                    Mathf.Lerp(bounds.min.x, bounds.max.x, (float)x / gridSteps),
                    Mathf.Lerp(bounds.min.y, bounds.max.y, (float)y / gridSteps));
                float distanceSquared = (position - playerPosition).sqrMagnitude;
                if (distanceSquared <= bestDistanceSquared || !IsValidSpawnPosition(position)) continue;
                best = position;
                bestDistanceSquared = distanceSquared;
            }
        }

        return best;
    }

    // 카메라 화면 밖 생성 위치 탐색
    private Vector2? GetRandomOutOfScreenPosition()
    {
        if (backgroundRenderer == null || mainCam == null) return null;

        Bounds bgBounds = backgroundRenderer.bounds;
        bgBounds.Expand(new Vector3(-spawnPadding * 2f, -spawnPadding * 2f, 0f));

        if (bgBounds.size.x <= 0f || bgBounds.size.y <= 0f) return null;

        float camHeight = mainCam.orthographicSize;
        float camWidth = camHeight * mainCam.aspect;
        Vector2 camPos = mainCam.transform.position;

        float viewMinX = camPos.x - camWidth - spawnPosition;
        float viewMaxX = camPos.x + camWidth + spawnPosition;
        float viewMinY = camPos.y - camHeight - spawnPosition;
        float viewMaxY = camPos.y + camHeight + spawnPosition;

        viewMinX = Mathf.Clamp(viewMinX, bgBounds.min.x, bgBounds.max.x);
        viewMaxX = Mathf.Clamp(viewMaxX, bgBounds.min.x, bgBounds.max.x);
        viewMinY = Mathf.Clamp(viewMinY, bgBounds.min.y, bgBounds.max.y);
        viewMaxY = Mathf.Clamp(viewMaxY, bgBounds.min.y, bgBounds.max.y);

        List<Rect> rects = new List<Rect>();

        if (bgBounds.max.y > viewMaxY)
        {
            rects.Add(Rect.MinMaxRect(bgBounds.min.x, viewMaxY, bgBounds.max.x, bgBounds.max.y));
        }
        if (bgBounds.min.y < viewMinY)
        {
            rects.Add(Rect.MinMaxRect(bgBounds.min.x, bgBounds.min.y, bgBounds.max.x, viewMinY));
        }
        if (bgBounds.max.x > viewMaxX && viewMaxY > viewMinY)
        {
            rects.Add(Rect.MinMaxRect(viewMaxX, viewMinY, bgBounds.max.x, viewMaxY));
        }
        if (bgBounds.min.x < viewMinX && viewMaxY > viewMinY)
        {
            rects.Add(Rect.MinMaxRect(bgBounds.min.x, viewMinY, viewMinX, viewMaxY));
        }

        if (rects.Count == 0) return null;

        for (int i = 0; i < 30; i++)
        {
            Rect chosen = rects[UnityEngine.Random.Range(0, rects.Count)];
            Vector2 position = new Vector2(UnityEngine.Random.Range(chosen.xMin, chosen.xMax), UnityEngine.Random.Range(chosen.yMin, chosen.yMax));

            if (IsValidSpawnPosition(position))
            {
                return position;
            }
        }

        return null;
    }

    // 맵 범위 및 장애물 검사
    private bool IsValidSpawnPosition(Vector2 position)
    {
        if (backgroundRenderer == null) return false;

        Bounds bounds = backgroundRenderer.bounds;

        if (position.x < bounds.min.x + spawnPadding || position.x > bounds.max.x - spawnPadding || position.y < bounds.min.y + spawnPadding || position.y > bounds.max.y - spawnPadding)
        {
            return false;
        }

        return Physics2D.OverlapCircle(position, spawnPadding, Obstacles) == null;
    }
}