using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// One independently-timed spawn cluster, modeled on BTD7's WaveInfo entries.
/// </summary>
[System.Serializable]
public class WaveGroup
{
    public int enemyType = 0;
    public int count = 1;
    [Tooltip("Seconds between each enemy in this cluster.")]
    public float spacing = 0.35f;
    [Tooltip("Seconds after the wave starts before this cluster begins spawning.")]
    public float startTime = 0f;

    public WaveGroup()
    {
    }

    public WaveGroup(int enemyType, int count, float spacing, float startTime)
    {
        this.enemyType = enemyType;
        this.count = count;
        this.spacing = spacing;
        this.startTime = startTime;
    }
}

/// <summary>
/// BTD7-style wave description: a list of groups that spawn independently
/// according to their own spacing and start time.
/// </summary>
[System.Serializable]
public class WaveInfo
{
    public List<WaveGroup> groups = new List<WaveGroup>();

    public WaveInfo()
    {
    }

    public WaveInfo(params WaveGroup[] groups)
    {
        if (groups != null)
        {
            this.groups.AddRange(groups);
        }
    }

    /// <summary>
    /// Comma-separated constructor matching the BTD7 reference data format:
    /// enemy ids, counts, spacings and start times.
    /// </summary>
    public WaveInfo(string enemyIds, string enemyCounts, string spacings, string startTimes)
    {
        int[] ids = ParseInts(enemyIds);
        int[] counts = ParseInts(enemyCounts);
        float[] gaps = ParseFloats(spacings);
        float[] times = ParseFloats(startTimes);

        int length = Mathf.Min(Mathf.Min(ids.Length, counts.Length), Mathf.Min(gaps.Length, times.Length));
        for (int i = 0; i < length; i++)
        {
            groups.Add(new WaveGroup(ids[i], counts[i], gaps[i], times[i]));
        }
    }

    public int GetTotalRbe(Dictionary<int, int> rbeTable)
    {
        if (rbeTable == null || groups == null)
        {
            return 0;
        }
        int total = 0;
        for (int i = 0; i < groups.Count; i++)
        {
            WaveGroup group = groups[i];
            if (group != null && group.count > 0 && rbeTable.TryGetValue(group.enemyType, out int rbe))
            {
                total += group.count * rbe;
            }
        }
        return total;
    }

    private static int[] ParseInts(string csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return System.Array.Empty<int>();
        }
        string[] parts = csv.Split(',');
        int[] values = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out values[i]);
        }
        return values;
    }

    private static float[] ParseFloats(string csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return System.Array.Empty<float>();
        }
        string[] parts = csv.Split(',');
        float[] values = new float[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]);
        }
        return values;
    }
}

public class EndlessSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();
    // [SerializeField] private Transform central;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text aliveEnemiesText;

    [Header("Wave Timing")]
    [SerializeField] private float waveStartDelay = 3f;
    [Tooltip("Default spacing used when converting reference waves into timed groups.")]
    [SerializeField] private float spawnSpacing = 0.35f;

    [Header("Round Control")]
    [Tooltip("When false, rounds do not start automatically; call StartNextWave() to run the next round (apocalypse-style manual rounds).")]
    [SerializeField] private bool automaticRounds = true;

    public static EndlessSpawner Instance { get; private set; }

    public List<GameObject> enemies = new List<GameObject>();

    public int waveNumber = 0;

    public Dictionary<int, int> enemyHealths;

    public BTD8_Game_Manager gm;

    /// <summary>
    /// Predefined waves (0-16 reference waves, 17-20 generated bridging waves,
    /// 21 round-63 style wave). Freeplay waves are appended on demand.
    /// </summary>
    public List<WaveInfo> waves = new List<WaveInfo>();

    private readonly HashSet<GameObject> trackedEnemies = new HashSet<GameObject>();
    private bool wavesInitialized;
    private bool manualWaveRequested;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("More than one EndlessSpawner is active; using the newest one.", this);
        }

        Instance = this;
        enemies = new List<GameObject>();
        trackedEnemies.Clear();
        if (gm == null)
        {
            gm = BTD8_Game_Manager.Instance != null
                ? BTD8_Game_Manager.Instance
                : FindFirstObjectByType<BTD8_Game_Manager>();
        }
        EnsureEnemyHealths();
        EnsureWavesInitialized();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool AutomaticRounds
    {
        get => automaticRounds;
        set => automaticRounds = value;
    }

    /// <summary>Allows the next manual round to start when automaticRounds is false.</summary>
    public void StartNextWave()
    {
        manualWaveRequested = true;
    }

    public void SpawnEnemy(int id = 0)
    {
        if (enemyPrefabs == null || enemyPrefabs.Count == 0)
        {
            Debug.LogError("No enemy prefabs are assigned to the EndlessSpawner.", this);
            return;
        }

        if (id < 0)
        {
            Debug.LogError($"Enemy type {id} is invalid.", this);
            return;
        }

        // The BTD8 slime prefab handles all slime levels, so a single prefab works.
        // If a per-level prefab list is supplied, use it when possible.
        int prefabIndex = id < enemyPrefabs.Count && enemyPrefabs[id] != null ? id : 0;
        GameObject prefab = enemyPrefabs[prefabIndex];
        if (prefab == null)
        {
            Debug.LogError($"Enemy prefab at index {prefabIndex} is null.", this);
            return;
        }

        Vector3 spawnPosition = transform.position;
        Quaternion spawnRotation = Quaternion.identity;
        GameObject enemy = Instantiate(prefab, spawnPosition, spawnRotation);

        BTD8_Slime slime = enemy.GetComponent<BTD8_Slime>();
        if (slime != null)
        {
            slime.SetSlimeLevel(id);
        }

        RegisterEnemy(enemy);
    }

    public void RegisterEnemy(GameObject enemy)
    {
        if (enemy == null)
        {
            return;
        }

        if (!trackedEnemies.Add(enemy))
        {
            return;
        }

        BTD8_Slime slime = enemy.GetComponent<BTD8_Slime>();
        if (slime == null)
        {
            Debug.LogError("Spawned enemy has no BTD8_Slime component", enemy);
            trackedEnemies.Remove(enemy);
            Destroy(enemy);
            return;
        }

        // Never track an already-dead slime; without handlers it could never
        // be removed and the spawner would wait forever for the wave to end.
        if (!slime.IsAlive)
        {
            trackedEnemies.Remove(enemy);
            Destroy(enemy);
            return;
        }

        enemies.Add(enemy);

        if (gm == null)
        {
            gm = BTD8_Game_Manager.Instance != null
                ? BTD8_Game_Manager.Instance
                : FindFirstObjectByType<BTD8_Game_Manager>();
        }

        slime.OnDeath += _ =>
        {
            RemoveEnemy(enemy);
            if (gm != null)
            {
                if (slime.Type == (int)SlimeType.Red)
                {
                    gm.IncreaseMoney(1);
                }
            }
        };
        slime.OnReachedEnd += leakedSlime =>
        {
            int livesLost = leakedSlime != null ? leakedSlime.LivesCost : 1;
            RemoveEnemy(enemy);
            if (gm != null)
            {
                gm.SubtractHealth(livesLost);
            }
        };

        // Apply split overflow only after handlers are attached so an
        // immediately-lethal child is still removed from the wave count.
        slime.ApplyOutstandingDamage();
    }

    private void RemoveEnemy(GameObject enemy)
    {
        if (ReferenceEquals(enemy, null))
        {
            return;
        }

        trackedEnemies.Remove(enemy);
        enemies.Remove(enemy);
        if (enemy != null)
        {
            Destroy(enemy);
        }
    }

    /// <summary>
    /// Prunes destroyed objects and reports whether any tracked enemy remains.
    /// Guards the wave-complete check against externally destroyed slimes so a
    /// wave can never wait forever on a dead entry.
    /// </summary>
    private bool HasTrackedEnemies()
    {
        bool removedStale = false;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (enemies[i] == null)
            {
                enemies.RemoveAt(i);
                removedStale = true;
            }
        }
        if (removedStale)
        {
            trackedEnemies.RemoveWhere(enemy => enemy == null);
        }
        return enemies.Count > 0;
    }

    private IEnumerator SpawnWave(WaveInfo wave)
    {
        if (wave == null || wave.groups == null || wave.groups.Count == 0)
        {
            yield break;
        }

        List<Coroutine> runningGroups = new List<Coroutine>();
        for (int i = 0; i < wave.groups.Count; i++)
        {
            WaveGroup group = wave.groups[i];
            if (group == null || group.enemyType < 0 || group.count <= 0)
            {
                continue;
            }
            runningGroups.Add(StartCoroutine(SpawnGroup(group)));
        }

        for (int i = 0; i < runningGroups.Count; i++)
        {
            yield return runningGroups[i];
        }
    }

    private IEnumerator SpawnGroup(WaveGroup group)
    {
        float startTime = Mathf.Max(0f, group.startTime);
        if (startTime > 0f)
        {
            yield return new WaitForSeconds(startTime);
        }

        float spacing = Mathf.Max(0f, group.spacing);
        for (int i = 0; i < group.count; i++)
        {
            SpawnEnemy(group.enemyType);
            if (i < group.count - 1 && spacing > 0f)
            {
                yield return new WaitForSeconds(spacing);
            }
        }
    }

    public IEnumerator HandleWaves()
    {
        EnsureEnemyHealths();
        EnsureWavesInitialized();

        if (enemyHealths == null || enemyHealths.Count == 0)
        {
            Debug.LogError("No enemy RBE values were configured.", this);
            yield break;
        }

        waveNumber = 0;
        while (gm == null || !gm.IsGameOver)
        {
            if (!automaticRounds)
            {
                // Keep a pending request across the inter-wave delay and any
                // other yield so StartNextWave() is never silently dropped.
                if (!manualWaveRequested)
                {
                    yield return new WaitUntil(() =>
                        manualWaveRequested || (gm != null && gm.IsGameOver));
                }
                manualWaveRequested = false;
                if (gm != null && gm.IsGameOver)
                {
                    yield break;
                }
            }

            WaveInfo wave = GetWave(waveNumber);
            yield return SpawnWave(wave);

            // Wait until every tracked enemy is dead (or has left the map), or the game is over.
            yield return new WaitUntil(() => !HasTrackedEnemies() || (gm != null && gm.IsGameOver));
            if (gm != null && gm.IsGameOver)
            {
                yield break;
            }

            if (gm != null)
            {
                gm.IncreaseRound();
                gm.IncreaseMoney(25 + waveNumber);
            }

            waveNumber++;

            if (waveStartDelay > 0f)
            {
                yield return new WaitForSeconds(waveStartDelay);
            }
        }
    }

    /// <summary>
    /// Returns the wave for a round index. Waves after the authored list are
    /// generated (and cached) as freeplay timed clusters.
    /// </summary>
    public WaveInfo GetWave(int roundIndex)
    {
        EnsureEnemyHealths();
        EnsureWavesInitialized();
        while (waves.Count <= roundIndex)
        {
            waves.Add(BuildWave(waves.Count));
        }
        return waves[roundIndex];
    }

    private void EnsureEnemyHealths()
    {
        if (enemyHealths != null && enemyHealths.Count > 0)
        {
            return;
        }
        // RBE / lives table for Red..Ceramic slime levels.
        enemyHealths = new Dictionary<int, int>()
        {
            {0, 1},
            {1, 2},
            {2, 3},
            {3, 4},
            {4, 5},
            {5, 11},
            {6, 11},
            {7, 11},
            {8, 23},
            {9, 23},
            {10, 47},
            {11, 104},
            {12, 646}
        };
    }

    private void EnsureWavesInitialized()
    {
        if (wavesInitialized)
        {
            return;
        }
        EnsureEnemyHealths();

        waves = new List<WaveInfo>
        {
            ReferenceWave(0, 10), // 1
            ReferenceWave(0, 20), // 2
            ReferenceWave(0, 30), // 3
            ReferenceWave(0, 15, 1, 1), // 4
            ReferenceWave(0, 10, 1, 3), // 5
            ReferenceWave(1, 10), // 6
            ReferenceWave(0, 10, 1, 5),  // 7
            ReferenceWave(1, 5, 2, 1),  // 8
            ReferenceWave(0, 5, 2, 5), // 9
            ReferenceWave(0, 3, 1, 3, 2, 3), // 10
            ReferenceWave(1, 30), // 11
            ReferenceWave(3, 3), // 12

            // Round 13
            new WaveInfo(
                new WaveGroup(0, 75, 0.6f, 0f),
                new WaveGroup(3, 40, 0.01f, 3.9f),
                new WaveGroup(3, 40, 0.01f, 20f),
                new WaveGroup(3, 42, 0.01f, 36f)
            ),

            // Round 14
            new WaveInfo(
                new WaveGroup(1, 15, 0.6f, 0f),
                new WaveGroup(4, 3, 1f, 3f)
            ),

            // Round 15
            new WaveInfo(
                new WaveGroup(2, 25, 0.6f, 0f),
                new WaveGroup(4, 2, 1f, 9f)
            ),

            // Round 16
            new WaveInfo(
                new WaveGroup(0, 5, 1f, 0f),
                new WaveGroup(1, 4, 1f, 1f),
                new WaveGroup(2, 3, 1f, 2f),
                new WaveGroup(3, 2, 1f, 3f),
                new WaveGroup(4, 1, 1f, 4f)
            ),

            // Round 17
            new WaveInfo(
                new WaveGroup(5, 2, 1f, 0f)
            ),

            // Round 18
            new WaveInfo(
                new WaveGroup(0, 8, 1f, 0f),
                new WaveGroup(1, 5, 1f, 1f),
                new WaveGroup(2, 3, 1f, 2f),
                new WaveGroup(3, 2, 1f, 3f),
                new WaveGroup(4, 1, 1f, 4f),
                new WaveGroup(5, 1, 1f, 5f)
            ),

            // Round 19
            new WaveInfo(
                new WaveGroup(0, 7, 1f, 0f),
                new WaveGroup(1, 6, 1f, 1f),
                new WaveGroup(2, 5, 1f, 2f),
                new WaveGroup(3, 4, 1f, 3f),
                new WaveGroup(4, 3, 1f, 4f),
                new WaveGroup(5, 2, 1f, 5f),
                new WaveGroup(6, 1, 1f, 6f)
            ),

            // Round 20
            new WaveInfo(
                new WaveGroup(6, 34, 1f, 0f),
                new WaveGroup(5, 33, 1f, 0.5f)
            ),

            // Round 21
            new WaveInfo(
                new WaveGroup(1, 300, 0.01f, 0f)
            ),

            // Round 22
            new WaveInfo(
                new WaveGroup(7, 3, 1f, 0f)
            ),

            // Round 23
            new WaveInfo(
                new WaveGroup(0, 64, 1f, 0f),
                new WaveGroup(1, 49, 1f, 1f),
                new WaveGroup(2, 36, 1f, 2f),
                new WaveGroup(3, 25, 1f, 3f),
                new WaveGroup(4, 16, 1f, 4f),
                new WaveGroup(5, 9, 1f, 5f),
                new WaveGroup(6, 4, 1f, 6f),
                new WaveGroup(7, 1, 1f, 7f)
            ),

            // Round 24
            new WaveInfo(
                new WaveGroup(0, 1, 1f, 0f),
                new WaveGroup(1, 2, 1f, 1f),
                new WaveGroup(2, 3, 1f, 2f),
                new WaveGroup(3, 4, 1f, 3f),
                new WaveGroup(4, 5, 1f, 4f),
                new WaveGroup(5, 6, 1f, 5f),
                new WaveGroup(6, 7, 1f, 6f),
                new WaveGroup(7, 8, 1f, 7f)
            ),

            // Round 25
            new WaveInfo(
                new WaveGroup(8, 5, 2f, 0f)
            ),

            // Round 26
            new WaveInfo(
                new WaveGroup(1, 128, 0.01f, 0f),
                new WaveGroup(2, 64, 0.1f, 1f),
                new WaveGroup(3, 32, 1f, 2f),
                new WaveGroup(4, 16, 1f, 3f),
                new WaveGroup(5, 8, 1f, 4f),
                new WaveGroup(6, 4, 1f, 5f),
                new WaveGroup(7, 2, 1f, 6f),
                new WaveGroup(8, 1, 1f, 7f)
            ),

            // Round 27
            new WaveInfo(
                new WaveGroup(3, 10, 0.5f, 0f),
                new WaveGroup(9, 3, 2f, 1f)
            ),

            // Round 28
            new WaveInfo(
                new WaveGroup(1, 100, 0.25f, 0f),
                new WaveGroup(9, 3, 2f, 1f),
                new WaveGroup(8, 3, 2f, 2f)
            ),

            // Round 29
            new WaveInfo(
                new WaveGroup(1, 100, 0.05f, 0f),
                new WaveGroup(8, 3, 1f, 1f),
                new WaveGroup(9, 10, 1f, 2f),
                new WaveGroup(0, 100, 0.05f, 3f),
                new WaveGroup(4, 12, 0.5f, 5f),
                new WaveGroup(3, 5, 1.5f, 6f),
                new WaveGroup(1, 100, 0.05f, 10f),
                new WaveGroup(8, 3, 1f, 11f),
                new WaveGroup(0, 100, 0.05f, 13f)
            ),

            // Round 30
            new WaveInfo(
                new WaveGroup(8, 75, 0.6f, 0f),
                new WaveGroup(4, 40, 0.01f, 3.9f),
                new WaveGroup(4, 40, 0.01f, 20f),
                new WaveGroup(4, 42, 0.01f, 36f)
            ),

            // Round 31
            new WaveInfo(
                new WaveGroup(10, 3, 2f, 0f)
            ),

            // Round 32
            new WaveInfo(
                new WaveGroup(9, 81, 0.01f, 0f),
                new WaveGroup(8, 64, 0.1f, 1f),
                new WaveGroup(7, 49, 1f, 2f),
                new WaveGroup(6, 36, 1f, 3f),
                new WaveGroup(5, 25, 1f, 4f),
                new WaveGroup(4, 16, 1f, 5f),
                new WaveGroup(3, 9, 1f, 6f),
                new WaveGroup(2, 4, 1f, 7f),
                new WaveGroup(1, 1, 1f, 8f)
            ),

            // Round 33
            new WaveInfo(
                new WaveGroup(1, 30, 0.5f, 0f),
                new WaveGroup(4, 30, 0.5f, 15f),
                new WaveGroup(10, 5, 5f, 0f)
            ),

            // Round 34
            new WaveInfo(
                new WaveGroup(0, 22, 0.5f, 0f),
                new WaveGroup(1, 20, 0.5f, 1f),
                new WaveGroup(2, 18, 0.5f, 2f),
                new WaveGroup(3, 16, 0.5f, 3f),
                new WaveGroup(4, 14, 0.5f, 4f),
                new WaveGroup(5, 12, 0.5f, 5f),
                new WaveGroup(6, 10, 0.5f, 6f),
                new WaveGroup(7, 8, 0.5f, 7f),
                new WaveGroup(8, 6, 0.5f, 8f),
                new WaveGroup(9, 4, 0.5f, 9f),
                new WaveGroup(10, 2, 0.5f, 10f)
            ),

            // Round 35
            new WaveInfo(
                new WaveGroup(10, 30, 0.01f, 0f)
            ),

            // Round 36
            new WaveInfo(
                new WaveGroup(3, 10, 0.5f, 0f),
                new WaveGroup(11, 1, 2f, 1f)
            ),

            // Round 37
            new WaveInfo(
                new WaveGroup(11, 2, 0.5f, 0f),
                new WaveGroup(1, 100, 0.1f, 1f)
            ),

            // Round 38
            new WaveInfo(
                new WaveGroup(0, 22, 0.5f, 0f),
                new WaveGroup(1, 20, 0.5f, 1f),
                new WaveGroup(2, 18, 0.5f, 2f),
                new WaveGroup(3, 16, 0.5f, 3f),
                new WaveGroup(4, 14, 0.5f, 4f),
                new WaveGroup(5, 12, 0.5f, 5f),
                new WaveGroup(6, 10, 0.5f, 6f),
                new WaveGroup(7, 8, 0.5f, 7f),
                new WaveGroup(8, 6, 0.5f, 8f),
                new WaveGroup(9, 4, 0.5f, 9f),
                new WaveGroup(10, 2, 0.5f, 10f),
                new WaveGroup(11, 2, 0.5f, 10f)
            ),

            // Round 39
            new WaveInfo(
                new WaveGroup(2, 128, 0.01f, 0f),
                new WaveGroup(3, 64, 0.1f, 1f),
                new WaveGroup(4, 32, 1f, 2f),
                new WaveGroup(5, 16, 1f, 3f),
                new WaveGroup(6, 8, 1f, 4f),
                new WaveGroup(7, 4, 1f, 5f),
                new WaveGroup(8, 2, 1f, 6f),
                new WaveGroup(9, 1, 1f, 7f)
            ),

            // Round 40
            new WaveInfo(
                new WaveGroup(12, 1, 1f, 0f)
            ),

            // Round 41
            new WaveInfo(
                new WaveGroup(0, 100, 0.5f, 0f),
                new WaveGroup(11, 1, 1f, 20f)
            ),

            // Round 42
            new WaveInfo(
                new WaveGroup(8, 75, 0.6f, 0f),
                new WaveGroup(11, 40, 0.01f, 3.9f),
                new WaveGroup(11, 40, 0.01f, 20f),
                new WaveGroup(11, 42, 0.01f, 36f)
            )
        };

        for (int i = 43; i < 63; i++)
        {
            waves.Add(BuildWave(i));
        }

        waves.Add(
            // "Round 63 but not" but even harder
            // (75 leads + 40/40/42 tight MOAB clusters).
            new WaveInfo(
            new WaveGroup(8, 75, 0.6f, 0f),
            new WaveGroup(12, 40, 0.01f, 3.9f),
            new WaveGroup(12, 40, 0.01f, 20f),
            new WaveGroup(12, 42, 0.01f, 36f)
        ));

        wavesInitialized = true;
    }

    private WaveInfo ReferenceWave(params int[] typeCountPairs)
    {
        WaveInfo wave = new WaveInfo();
        float spacing = Mathf.Max(0f, spawnSpacing);
        float startTime = 0f;

        if (typeCountPairs != null)
        {
            for (int i = 0; i + 1 < typeCountPairs.Length; i += 2)
            {
                int type = typeCountPairs[i];
                int count = typeCountPairs[i + 1];
                if (count <= 0)
                {
                    continue;
                }
                wave.groups.Add(new WaveGroup(type, count, spacing, startTime));
                startTime += count * spacing;
            }
        }
        return wave;
    }

    private WaveInfo BuildWave(int round)
    {
        WaveInfo wave = new WaveInfo();
        if (enemyHealths == null || enemyHealths.Count == 0)
        {
            return wave;
        }

        int rbe;
        double rawRbe = 646.0 * Mathf.Pow(1.05f, round);
        if (rawRbe >= int.MaxValue)
        {
            rbe = int.MaxValue;
        }
        else
        {
            rbe = Mathf.Max(1, (int)rawRbe);
        }

        List<int> types = new List<int>(enemyHealths.Keys);
        types.Sort((a, b) =>
        {
            int byRbe = enemyHealths[a].CompareTo(enemyHealths[b]);
            return byRbe != 0 ? byRbe : a.CompareTo(b);
        });

        List<KeyValuePair<int, int>> picked = new List<KeyValuePair<int, int>>();
        for (int i = types.Count - 1; i >= 0 && rbe > 0; i--)
        {
            int type = types[i];
            int value = enemyHealths[type];
            if (value <= 0)
            {
                continue;
            }

            if (i == 0)
            {
                int remainderCount = Mathf.CeilToInt((float)rbe / value);
                picked.Add(new KeyValuePair<int, int>(type, remainderCount));
                rbe = 0;
                break;
            }

            if (value > rbe)
            {
                continue;
            }

            int maxCount = rbe / value;
            int count = UnityEngine.Random.Range(0, maxCount + 1);
            if (count == 0)
            {
                continue;
            }

            picked.Add(new KeyValuePair<int, int>(type, count));
            rbe -= count * value;
        }

        // Turn the RBE budget selection into timed clusters. Large groups are
        // split into chunks so each cluster stays reasonably short.
        const int maxClusterSize = 50;
        const float clusterGapSeconds = 4f;
        int clusterIndex = 0;
        for (int i = 0; i < picked.Count; i++)
        {
            int type = picked[i].Key;
            int remaining = picked[i].Value;
            bool heavy = type >= (int)SlimeType.Lead;
            while (remaining > 0)
            {
                int amount = Mathf.Min(maxClusterSize, remaining);
                remaining -= amount;
                float spacing = heavy
                    ? UnityEngine.Random.Range(0.25f, 0.75f)
                    : UnityEngine.Random.Range(0.1f, 0.5f);
                float startTime = clusterIndex * clusterGapSeconds;
                wave.groups.Add(new WaveGroup(type, amount, spacing, startTime));
                clusterIndex++;
            }
        }

        return wave;
    }

    private void Start()
    {
        EnsureEnemyHealths();
        EnsureWavesInitialized();
        StartCoroutine(HandleWaves());
    }

    private void Update()
    {
        if (roundText != null)
        {
            roundText.text = "Wave: " + waveNumber;
        }
        if (aliveEnemiesText != null)
        {
            HasTrackedEnemies();
            aliveEnemiesText.text = "Enemies Left: " + enemies.Count;
        }
    }
}
