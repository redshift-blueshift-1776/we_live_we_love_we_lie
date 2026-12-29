using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EndlessSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();
    // [SerializeField] private Transform central;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text aliveEnemiesText;

    [Header("Wave Timing")]
    [SerializeField] private float waveStartDelay = 3f;
    [SerializeField] private float spawnSpacing = 0.35f;

    public static EndlessSpawner Instance { get; private set; }

    public List<GameObject> enemies = new List<GameObject>();

    public int waveNumber = 0;

    public Dictionary<int, int> enemyHealths;

    public BTD8_Game_Manager gm;

    public List<Dictionary<int, int>> waves = new List<Dictionary<int, int>>()
    {
        new Dictionary<int, int>{{0, 5}},
        new Dictionary<int, int>{{0, 10}},
        new Dictionary<int, int>{{0, 15}},
        new Dictionary<int, int>{{0, 5},{1, 1}},
        new Dictionary<int, int>{{0, 5},{1, 3}},
        new Dictionary<int, int>{{1, 10}},
        new Dictionary<int, int>{{0, 10}, {1, 5}},
        new Dictionary<int, int>{{1, 5},{2, 1}},
        new Dictionary<int, int>{{0, 5},{2, 5}},
        new Dictionary<int, int>{{0, 3},{1, 3},{2, 3}},
        new Dictionary<int, int>{{1, 30}},
        new Dictionary<int, int>{{0, 20},{1, 10},{2, 5}},
        new Dictionary<int, int>{{0, 10},{1, 10},{2, 10}},
        new Dictionary<int, int>{{3, 3}},
        new Dictionary<int, int>{{2, 10},{3, 2}},
        new Dictionary<int, int>{{2, 20}},
        new Dictionary<int, int>{{0, 16},{1, 8},{2, 4},{3, 2}},
        // new Dictionary<int, int>{{0, 2}}
    };

    private readonly HashSet<GameObject> trackedEnemies = new HashSet<GameObject>();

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
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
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
                gm.IncreaseMoney(1);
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
    }

    private void RemoveEnemy(GameObject enemy)
    {
        if (enemy == null)
        {
            return;
        }

        if (!trackedEnemies.Remove(enemy))
        {
            return;
        }

        enemies.Remove(enemy);
        Destroy(enemy);
    }

    private IEnumerator SpawnWave(Dictionary<int, int> wave)
    {
        Debug.Log("Spawning wave");
        foreach (var entry in wave)
        {
            int type = entry.Key;
            int count = entry.Value;

            if (type < 0 || count <= 0)
            {
                continue;
            }

            for (int i = 0; i < count; i++)
            {
                SpawnEnemy(type);
                if (spawnSpacing > 0f)
                {
                    yield return new WaitForSeconds(spawnSpacing);
                }
            }
        }
    }

    public IEnumerator HandleWaves()
    {
        if (enemyHealths == null || enemyHealths.Count == 0)
        {
            Debug.LogError("No enemy RBE values were configured.", this);
            yield break;
        }

        waveNumber = 0;
        while (waveNumber < waves.Count && (gm == null || !gm.IsGameOver))
        {
            Dictionary<int, int> wave = waves[waveNumber];
            yield return SpawnWave(wave);

            // Wait until every tracked enemy is dead (or has left the map), or the game is over.
            yield return new WaitUntil(() => enemies.Count == 0 || (gm != null && gm.IsGameOver));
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
            waves.Add(BuildWave(waveNumber));

            if (waveStartDelay > 0f)
            {
                yield return new WaitForSeconds(waveStartDelay);
            }
        }
    }

    private Dictionary<int, int> BuildWave(int round)
    {
        Dictionary<int, int> newWave = new Dictionary<int, int>();
        if (enemyHealths == null || enemyHealths.Count == 0)
        {
            return newWave;
        }

        int rbe;
        double rawRbe = 2.0 * Mathf.Pow(1.5f, round);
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
                newWave[type] = remainderCount;
                rbe = 0;
                break;
            }

            if (value > rbe)
            {
                continue;
            }

            int maxCount = rbe / value;
            int count = Random.Range(0, maxCount + 1);
            if (count == 0)
            {
                continue;
            }

            newWave[type] = count;
            rbe -= count * value;
        }

        return newWave;
    }

    private void Start()
    {
        // RBE / lives table for Red..Rainbow slime levels.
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
        };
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
            aliveEnemiesText.text = "Enemies Left: " + enemies.Count;
        }
    }
}
