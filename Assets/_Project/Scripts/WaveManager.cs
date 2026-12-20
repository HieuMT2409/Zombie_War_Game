using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class WaveManager : MonoBehaviour
{
    [Header("Level Duration")]
    [SerializeField] private float levelDuration = 180f; 

    [Header("Spawn Setup")]
    [SerializeField] private ZombieAI zombiePrefab;
    [SerializeField] private Transform[] spawnPoints;  
    [SerializeField] private float spawnJitterRadius = 2.5f;
    [SerializeField] private int maxActiveZombies = 35;

    [Header("Giant Boss Setup (Bật ở Level 2)")]
    [SerializeField] private bool enableBossWaves = false;
    [SerializeField] private ZombieAI bossPrefab;
    [SerializeField] private int bossesInPhase2 = 1;
    [SerializeField] private int bossesInPhase3 = 2;

    [Header("Difficulty Scaling (3 Phases: 0-60s, 60-120s, 120-180s)")]
    [SerializeField] private float phase1SpawnInterval = 2.4f;
    [SerializeField] private float phase2SpawnInterval = 1.4f;
    [SerializeField] private float phase3SpawnInterval = 0.75f;
    [SerializeField] private float phase2SpeedMult = 1.15f;
    [SerializeField] private float phase3SpeedMult = 1.3f;
    [SerializeField] private float phase3HealthMult = 1.25f;

    [Header("Player & UI References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text killCountText;
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private TMP_Text victorySummaryText;

    private ObjectPool<ZombieAI> _zombiePool;
    private readonly HashSet<ZombieAI> _activeZombies = new HashSet<ZombieAI>();

    private float _elapsedTime;
    private float _spawnTimer;
    private int _killCount;
    private int _currentPhase = 1;
    private bool _isGameRunning = true;
    private ObjectPool<ZombieAI> _bossPool;

    private void Awake()
    {
        _zombiePool = new ObjectPool<ZombieAI>(
            createFunc: () => Instantiate(zombiePrefab),
            actionOnGet: z => z.gameObject.SetActive(true),
            actionOnRelease: z => z.gameObject.SetActive(false),
            actionOnDestroy: z => Destroy(z.gameObject),
            collectionCheck: false,
            defaultCapacity: 20,
            maxSize: 60
        );
        if (bossPrefab != null)
        {
            _bossPool = new ObjectPool<ZombieAI>(
                createFunc: () => Instantiate(bossPrefab),
                actionOnGet: z => z.gameObject.SetActive(true),
                actionOnRelease: z => z.gameObject.SetActive(false),
                actionOnDestroy: z => Destroy(z.gameObject),
                collectionCheck: false,
                defaultCapacity: 3,
                maxSize: 10
            );
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied += HandlePlayerDied;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= HandlePlayerDied;
        }
    }

    private void Start()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);

        UpdateTimerUI(levelDuration);
        UpdateKillUI();
        UpdatePhaseUI(1);

        SpawnInitialWave();
    }

    private void Update()
    {
        if (!_isGameRunning) return;

        _elapsedTime += Time.deltaTime;
        float remaining = Mathf.Max(0f, levelDuration - _elapsedTime);
        UpdateTimerUI(remaining);

        if (remaining <= 0f)
        {
            HandleVictory();
            return;
        }

        float progress = _elapsedTime / levelDuration;
        int phase = progress < 0.33f ? 1 : (progress < 0.66f ? 2 : 3);
        if (phase != _currentPhase)
        {
            _currentPhase = phase;
            UpdatePhaseUI(_currentPhase);

            if (enableBossWaves && _bossPool != null)
            {
                int bossCount = _currentPhase == 2 ? bossesInPhase2 : (_currentPhase == 3 ? bossesInPhase3 : 0);
                for (int i = 0; i < bossCount; i++)
                {
                    SpawnBoss();
                }
            }
        }

        float currentInterval = _currentPhase switch
        {
            1 => phase1SpawnInterval,
            2 => phase2SpawnInterval,
            _ => phase3SpawnInterval
        };

        _spawnTimer += Time.deltaTime;
        if (_spawnTimer >= currentInterval)
        {
            _spawnTimer = 0f;
            TrySpawnZombie();
        }
    }
    private void SpawnBoss()
    {
        if (spawnPoints == null || spawnPoints.Length == 0 || playerHealth == null) return;

        Transform chosenPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        if (!NavMesh.SamplePosition(chosenPoint.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            return;
        }

        ZombieAI boss = _bossPool.Get();
        _activeZombies.Add(boss);

        boss.SpawnFromPool(
            spawnPos: hit.position,
            target: playerHealth.transform,
            healthMultiplier: 1f,
            speedMultiplier: 1f,
            onKilled: HandleZombieKilled,
            onDeathFinished: ReturnBossToPool
        );
    }

    private void ReturnBossToPool(ZombieAI boss)
    {
        _activeZombies.Remove(boss);
        _bossPool.Release(boss);
    }
    private void SpawnInitialWave()
    {
        if (spawnPoints == null) return;

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            SpawnAtPoint(spawnPoints[i], 1f, 1f);
        }
    }

    private void TrySpawnZombie()
    {
        if (zombiePrefab == null || spawnPoints == null || spawnPoints.Length == 0) return;
        if (_activeZombies.Count >= maxActiveZombies) return;

        Transform chosenPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

        float healthMult = _currentPhase == 3 ? phase3HealthMult : 1f;
        float speedMult = _currentPhase == 1 ? 1f : (_currentPhase == 2 ? phase2SpeedMult : phase3SpeedMult);

        SpawnAtPoint(chosenPoint, healthMult, speedMult);

        if (_currentPhase == 3 && _activeZombies.Count < maxActiveZombies && Random.value < 0.4f)
        {
            Transform extraPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            SpawnAtPoint(extraPoint, healthMult, speedMult);
        }
    }

    private void SpawnAtPoint(Transform point, float healthMult, float speedMult)
    {
        if (point == null || playerHealth == null) return;

        Vector2 randomCircle = Random.insideUnitCircle * spawnJitterRadius;
        Vector3 candidatePos = point.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

        if (!NavMesh.SamplePosition(candidatePos, out NavMeshHit hit, 4f, NavMesh.AllAreas))
        {
            return;
        }

        ZombieAI zombie = _zombiePool.Get();
        _activeZombies.Add(zombie);

        zombie.SpawnFromPool(
            spawnPos: hit.position,
            target: playerHealth.transform,
            healthMultiplier: healthMult,
            speedMultiplier: speedMult,
            onKilled: HandleZombieKilled,
            onDeathFinished: ReturnZombieToPool
        );
    }

    private void HandleZombieKilled(ZombieAI zombie)
    {
        _killCount++;
        UpdateKillUI();
    }

    private void ReturnZombieToPool(ZombieAI zombie)
    {
        _activeZombies.Remove(zombie);
        _zombiePool.Release(zombie);
    }

    private void HandlePlayerDied()
    {
        _isGameRunning = false;
    }

    private void HandleVictory()
    {
        _isGameRunning = false;

        if (playerHealth != null)
        {
            if (playerHealth.TryGetComponent<PlayerMovement>(out var move)) move.enabled = false;
            if (playerHealth.TryGetComponent<WeaponController>(out var weapon)) weapon.enabled = false;
            if (playerHealth.TryGetComponent<GrenadeThrower>(out var grenade)) grenade.enabled = false;
        }

        List<ZombieAI> remainingZombies = new List<ZombieAI>(_activeZombies);
        foreach (ZombieAI zombie in remainingZombies)
        {
            if (zombie != null && zombie.gameObject.activeInHierarchy)
            {
                zombie.ForceDie();
            }
        }

        if (victorySummaryText != null)
        {
            victorySummaryText.text = $"TIÊU DIỆT: {_killCount} ZOMBIE";
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
        AudioManager.Instance?.PlayVictory();
    }

    private void UpdateTimerUI(float timeRemaining)
    {
        if (timerText == null) return;

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);
        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    private void UpdateKillUI()
    {
        if (killCountText != null)
        {
            killCountText.text = $"KILL: {_killCount}";
        }
    }

    private void UpdatePhaseUI(int phase)
    {
        if (phaseText != null)
        {
            phaseText.text = $"WAVE {phase}/3";
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadNextLevel(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}