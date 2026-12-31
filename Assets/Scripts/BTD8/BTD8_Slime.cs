using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class BTD8_Slime : MonoBehaviour
{
    [Header("Spline Movement")]
    [Tooltip("Optional. If left empty, the script will look for a SplineAnimate component on this object, then a SplineContainer in the scene.")]
    [SerializeField] private GameObject splineContainerThing;
    [Tooltip("World units per second along the spline.")]
    [SerializeField, Min(0f)] private float moveSpeed = 30f;
    [SerializeField, Range(0f, 1f)] private float startOffset = 0f;
    [SerializeField] private bool loopSpline = false;
    [SerializeField] private bool destroyAtEnd = true;
    [SerializeField] private bool faceMovementDirection = true;

    [Header("Bounce")]
    [Tooltip("Optional. Defaults to the first child of this object, so the root can stay on the spline while the visual bounces.")]
    [SerializeField] private Transform visualRoot;
    [Tooltip("Bounces per second.")]
    [SerializeField, Min(0f)] private float bounceSpeed = 0.5f;
    [Tooltip("Peak height above the visual's resting position.")]
    [SerializeField, Min(0f)] private float bounceHeight = 5f;

    [Header("Health")]
    [SerializeField, Min(1)] private int maxHealth = 1;
    public int CurrentHealth { get; private set; }
    public int rbe;
    public bool IsAlive => !isDying;

    [Header("Splitting")]
    [SerializeField] private GameObject slimeEnemyPrefab;
    [SerializeField] private float childSpawnSpread = 0.4f;
    public int outstandingDamage = 0;

    [Header("Visuals")]
    [SerializeField] private GameObject slimeIndicator;
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material zebraMaterial;
    [SerializeField] private Material rainbowMaterial;
    [SerializeField] private GameObject frozenIndicator;

    [Header("Sound Effects")]
    [SerializeField] private GameObject audioSourcePrefab;
    [SerializeField] private AudioClip audioClip;

    public int slimelevel;

    public SlimeType Type => (SlimeType)Mathf.Clamp(
        slimelevel, (int)SlimeType.Red, (int)SlimeType.MOAB);

    public float MoveSpeed
    {
        get => moveSpeed;
        set
        {
            // baseMoveSpeed = Mathf.Max(0f, value);
            moveSpeed = baseMoveSpeed * GetTypeSpeedMultiplier();
        }
    }

    public float BounceSpeed
    {
        get => bounceSpeed;
        set => bounceSpeed = Mathf.Max(0f, value);
    }

    public float BounceHeight
    {
        get => bounceHeight;
        set => bounceHeight = Mathf.Max(0f, value);
    }

    public float SpeedMultiplier
    {
        get => speedMultiplier;
        set => speedMultiplier = Mathf.Max(0f, value);
    }

    public float CurrentSpeed => moveSpeed * speedMultiplier * (slowTimer > 0f ? slowMultiplier : 1f);
    public float SplineProgress => splineT;
    public bool IsSlowed => slowTimer > 0f;
    public bool IsBurning => burnTimer > 0f;
    public int LivesCost => GetLivesCost(Type);

    public event Action<BTD8_Slime> OnDeath;
    public event Action<BTD8_Slime> OnReachedEnd;

    private SplineContainer splineContainer;
    private float splineLength = 1f;
    private float splineT;
    private float bouncePhase;
    private float speedMultiplier = 1f;
    public float baseMoveSpeed = 30f;

    private float slowTimer;
    private float slowMultiplier = 1f;
    private float burnTimer;
    private float burnDps;
    private float burnTickAccumulator;

    private Renderer[] rainbowRenderers;
    private bool rainbowVisualsActive;
    private float rainbowHue;

    private Vector3 splinePosition;
    private Vector3 rootRestPosition;
    private Vector3 visualRestLocalPosition;
    private Transform bounceVisualRoot;
    private bool reachedEnd;
    private bool isDying;
    private bool started;

    private bool hasPendingSplineProgress;
    private float pendingSplineProgress;
    private SplineContainer pendingSplineContainer;

    public Dictionary<SlimeType, float> slimeSpeedMultipliers = new()
    {
        {SlimeType.Red, 1f},
        {SlimeType.Blue, 1.2f},
        {SlimeType.Green, 1.5f},
        {SlimeType.Yellow, 2f},
        {SlimeType.Pink, 2.5f},
        {SlimeType.Black, 1.3f},
        {SlimeType.White, 1.3f},
        {SlimeType.Purple, 2f},
        {SlimeType.Lead, 1f},
        {SlimeType.Zebra, 1.2f},
        {SlimeType.Rainbow, 2f},
        {SlimeType.Ceramic, 1.3f},
        {SlimeType.MOAB, 1f},
    };

    public Dictionary<SlimeType, int> slimeMoneys = new()
    {
        {SlimeType.Red, 1},
        {SlimeType.Blue, 2},
        {SlimeType.Green, 3},
        {SlimeType.Yellow, 4},
        {SlimeType.Pink, 5},
        {SlimeType.Black, 3},
        {SlimeType.White, 3},
        {SlimeType.Purple, 4},
        {SlimeType.Lead, 1},
        {SlimeType.Zebra, 2},
        {SlimeType.Rainbow, 3},
        {SlimeType.Ceramic, 10},
        {SlimeType.MOAB, 1}
    };

    public void SetSlimeLevel(int i)
    {
        slimelevel = Mathf.Clamp(i, (int)SlimeType.Red, (int)SlimeType.MOAB);
        if (started)
        {
            ApplyTypeVisuals();
            moveSpeed = baseMoveSpeed * GetTypeSpeedMultiplier();
        }
        maxHealth = slimelevel == (int)SlimeType.Ceramic ? 10 : 1;
        if (slimelevel == (int)SlimeType.MOAB)
        {
            maxHealth = 646 - 4 * 104;
        }
        CurrentHealth = maxHealth;
    }

    private float GetTypeSpeedMultiplier()
    {
        if (slimeSpeedMultipliers != null && slimeSpeedMultipliers.TryGetValue(Type, out float multiplier))
        {
            return Mathf.Max(0f, multiplier);
        }
        return 1f;
    }

    /// <summary>
    /// Used when splitting so children continue from the parent's point on the spline.
    /// </summary>
    public void SetSplineProgress(float normalizedProgress, SplineContainer container = null)
    {
        pendingSplineProgress = Mathf.Clamp01(normalizedProgress);
        hasPendingSplineProgress = true;
        if (container != null)
        {
            pendingSplineContainer = container;
        }
    }

    private void Awake()
    {
        // baseMoveSpeed = moveSpeed;
        CurrentHealth = maxHealth;
    }

    /// <summary>
    /// Applies damage carried over from a parent slime. This is called after the
    /// child is registered with the spawner (and its OnDeath/OnReachedEnd
    /// handlers are attached) so an overflowing hit can never kill a child
    /// before it is tracked, which would otherwise leave the wave stuck.
    /// </summary>
    public void ApplyOutstandingDamage()
    {
        if (isDying || outstandingDamage <= 0)
        {
            return;
        }
        int damage = outstandingDamage;
        outstandingDamage = 0;
        TakeDamage(damage);
    }

    private void Start()
    {
        started = true;

        ResolveSpline();
        if (splineContainer != null && (splineContainer.Splines == null || splineContainer.Splines.Count == 0))
        {
            splineContainer = null;
        }
        if (splineContainer != null)
        {
            splineLength = Mathf.Max(0.001f, splineContainer.CalculateLength(0));
        }
        else
        {
            Debug.LogWarning($"{name} has no SplineContainer to follow.", this);
        }

        splineT = hasPendingSplineProgress
            ? pendingSplineProgress
            : Mathf.Repeat(startOffset, 1f) % 1f;

        ResolveVisualRoot();
        ApplyTypeVisuals();
        rootRestPosition = transform.position;
        ApplySplinePosition();
        moveSpeed = baseMoveSpeed * GetTypeSpeedMultiplier();

        Dictionary<int,int> rbes = new Dictionary<int, int>()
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
        rbe = rbes[(int)Type];
    }

    private void Update()
    {
        if (!started)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        if (CurrentSpeed > 3 * baseMoveSpeed)
        {
            moveSpeed = 3 * baseMoveSpeed;
            Debug.Log("Speed error");

        }

        if (splineContainer != null && !reachedEnd)
        {
            float distance = CurrentSpeed * dt;
            splineT += distance / splineLength;

            if (splineT >= 1f)
            {
                if (loopSpline)
                {
                    splineT = Mathf.Repeat(splineT, 1f);
                }
                else
                {
                    splineT = 1f;
                    reachedEnd = true;
                }
            }

            ApplySplinePosition();

            if (reachedEnd)
            {
                HandleReachedEnd();
            }
        }

        UpdateBounce(dt);
        UpdateStatusEffects(dt);
        UpdateRainbowVisuals(dt);
    }

    public void ApplySlow(float speedMultiplierValue, float duration)
    {
        if (isDying || duration <= 0f)
        {
            return;
        }

        float clamped = Mathf.Clamp(speedMultiplierValue, 0.05f, 1f);
        slowMultiplier = slowTimer > 0f ? Mathf.Min(slowMultiplier, clamped) : clamped;
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    public void ApplyBurn(float dps, float duration)
    {
        if (isDying || dps <= 0f || duration <= 0f)
        {
            return;
        }

        burnDps = burnTimer > 0f ? Mathf.Max(burnDps, dps) : dps;
        burnTimer = Mathf.Max(burnTimer, duration);
    }

    public void ClearStatusEffects()
    {
        slowTimer = 0f;
        slowMultiplier = 1f;
        burnTimer = 0f;
        burnDps = 0f;
        burnTickAccumulator = 0f;
    }

    private void UpdateStatusEffects(float dt)
    {
        if (slowTimer > 0f)
        {
            if (frozenIndicator != null)
            {
                frozenIndicator.SetActive(true);
            }
            slowTimer -= dt;
            if (slowTimer <= 0f)
            {
                slowTimer = 0f;
                slowMultiplier = 1f;
            }
        }
        else if (frozenIndicator != null)
        {
            frozenIndicator.SetActive(false);
        }

        if (burnTimer > 0f && !isDying)
        {
            burnTimer -= dt;
            burnTickAccumulator += burnDps * dt;
            int ticks = Mathf.FloorToInt(burnTickAccumulator);
            if (ticks > 0)
            {
                burnTickAccumulator -= ticks;
                TakeDamage(ticks);
            }
            if (burnTimer <= 0f)
            {
                burnTimer = 0f;
                burnDps = 0f;
                burnTickAccumulator = 0f;
            }
        }
    }

    private void UpdateRainbowVisuals(float dt)
    {
        if (!rainbowVisualsActive || rainbowRenderers == null)
        {
            return;
        }

        rainbowHue = Mathf.Repeat(rainbowHue + dt * 0.35f, 1f);
        Color rainbowColor = Color.HSVToRGB(rainbowHue, 0.85f, 1f);
        for (int i = 0; i < rainbowRenderers.Length; i++)
        {
            Renderer r = rainbowRenderers[i];
            if (r != null)
            {
                r.material.color = rainbowColor;
            }
        }
    }

    private void ResolveSpline()
    {
        if (pendingSplineContainer != null)
        {
            splineContainer = pendingSplineContainer;
            return;
        }

        if (splineContainerThing != null)
        {
            splineContainer = splineContainerThing.GetComponent<SplineContainer>();
            if (splineContainer == null)
            {
                splineContainer = splineContainerThing.GetComponentInParent<SplineContainer>();
            }
            if (splineContainer == null)
            {
                splineContainer = splineContainerThing.GetComponentInChildren<SplineContainer>();
            }
        }

        if (splineContainer == null)
        {
            SplineAnimate splineAnimate = GetComponent<SplineAnimate>();
            if (splineAnimate == null)
            {
                splineAnimate = GetComponentInChildren<SplineAnimate>();
            }
            if (splineAnimate != null)
            {
                splineContainer = splineAnimate.Container;
            }
        }

        if (splineContainer == null || !BTD8SplineUtility.IsUsable(splineContainer))
        {
            splineContainer = BTD8SplineUtility.FindUsableSpline();
        }
    }

    private void ResolveVisualRoot()
    {
        if (visualRoot == null && transform.childCount > 0)
        {
            visualRoot = transform.GetChild(0);
        }

        if (visualRoot != null && visualRoot != transform)
        {
            bounceVisualRoot = visualRoot;
            visualRestLocalPosition = visualRoot.localPosition;
        }
        else
        {
            bounceVisualRoot = null;
            visualRestLocalPosition = Vector3.zero;
        }
    }

    private void ApplySplinePosition()
    {
        if (splineContainer == null)
        {
            return;
        }

        splinePosition = splineContainer.EvaluatePosition(splineT);
        rootRestPosition = splinePosition;
        transform.position = splinePosition;

        if (faceMovementDirection)
        {
            Vector3 tangent = splineContainer.EvaluateTangent(splineT);
            tangent.y = 0f;
            if (tangent.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            }
        }
    }

    private void UpdateBounce(float dt)
    {
        if (bounceHeight <= 0f || bounceSpeed <= 0f)
        {
            if (bounceVisualRoot != null)
            {
                bounceVisualRoot.localPosition = visualRestLocalPosition;
            }
            return;
        }

        bouncePhase += Mathf.Abs(bounceSpeed) * Mathf.PI * dt;
        float offset = Mathf.Abs(Mathf.Sin(bouncePhase)) * Mathf.Abs(bounceHeight);
        Vector3 worldOffset = Vector3.up * offset;

        if (bounceVisualRoot != null)
        {
            // localPosition is expressed in the parent (slime root) space, so
            // convert the world-space hop using the root transform rather than
            // the scaled visual child. This keeps the bounce anchored to the
            // spline track instead of drifting/floating above it.
            Vector3 localOffset = transform.InverseTransformVector(worldOffset);
            bounceVisualRoot.localPosition = visualRestLocalPosition + localOffset;
        }
        else if (splineContainer != null)
        {
            transform.position = splinePosition + worldOffset;
        }
        else
        {
            transform.position = rootRestPosition + worldOffset;
        }
    }

    public void TakeDamage(int amount)
    {
        if (isDying || amount <= 0)
        {
            return;
        }

        CurrentHealth -= amount;
        if (CurrentHealth <= 0)
        {
            outstandingDamage = 0 - CurrentHealth;
            Die();
        }
    }

    public void Die()
    {
        if (isDying)
        {
            return;
        }
        isDying = true;

        SpawnChildren();
        PlayDeathSound();

        Action<BTD8_Slime> handler = OnDeath;
        handler?.Invoke(this);
        if (handler == null)
        {
            Destroy(gameObject);
        }
    }

    private void HandleReachedEnd()
    {
        Action<BTD8_Slime> handler = OnReachedEnd;
        handler?.Invoke(this);
        if (handler == null && destroyAtEnd)
        {
            Destroy(gameObject);
        }
    }

    private void SpawnChildren()
    {
        if (slimeEnemyPrefab == null)
        {
            return;
        }

        // Overflow damage carries into exactly one child, never all of them.
        int overflow = Mathf.Max(0, outstandingDamage);
        outstandingDamage = 0;

        if (slimelevel == (int)SlimeType.Black || slimelevel == (int)SlimeType.White || slimelevel == (int)SlimeType.Purple)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Pink, offset, overflow);
            SpawnChild((int)SlimeType.Pink, -offset, 0);
        }
        else if (slimelevel == (int)SlimeType.Lead)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Black, offset, overflow);
            SpawnChild((int)SlimeType.Black, -offset, 0);
        }
        else if (slimelevel == (int)SlimeType.Zebra)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Black, offset, overflow);
            SpawnChild((int)SlimeType.White, -offset, 0);
        }
        else if (slimelevel == (int)SlimeType.Rainbow)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Zebra, offset, overflow);
            SpawnChild((int)SlimeType.Zebra, -offset, 0);
        }
        else if (slimelevel == (int)SlimeType.Ceramic)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Rainbow, offset, overflow);
            SpawnChild((int)SlimeType.Rainbow, -offset, 0);
        }
        else if (slimelevel == (int)SlimeType.MOAB)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Ceramic, offset, overflow);
            SpawnChild((int)SlimeType.Ceramic, -offset, 0);
            SpawnChild((int)SlimeType.Ceramic, offset * 2, overflow);
            SpawnChild((int)SlimeType.Ceramic, -offset * 2, 0);
        }
        else if (slimelevel > (int)SlimeType.Red)
        {
            SpawnChild(slimelevel - 1, Vector3.zero, overflow);
        }
    }

    private void SpawnChild(int level, Vector3 offset, int overflowDamage)
    {
        GameObject child = Instantiate(slimeEnemyPrefab, transform.position + offset, transform.rotation);
        child.name = $"BTD8 Slime ({level})";

        BTD8_Slime childScript = child.GetComponent<BTD8_Slime>();
        if (childScript != null)
        {
            childScript.SetSlimeLevel(level);
            childScript.SetSplineProgress(splineT, splineContainer);
            childScript.outstandingDamage = Mathf.Max(0, overflowDamage);
        }

        // Child slimes must be tracked before overflow damage is applied so
        // their death handlers are attached if the hit kills them immediately.
        if (EndlessSpawner.Instance != null)
        {
            EndlessSpawner.Instance.RegisterEnemy(child);
        }
        else if (childScript != null)
        {
            childScript.ApplyOutstandingDamage();
        }
    }

    private void PlayDeathSound()
    {
        if (audioSourcePrefab == null)
        {
            return;
        }

        AudioSource source = audioSourcePrefab.GetComponent<AudioSource>();
        if (source == null)
        {
            return;
        }

        GameObject newAudioSource = Instantiate(audioSourcePrefab, transform.position, Quaternion.identity);
        AudioSource newSource = newAudioSource.GetComponent<AudioSource>();
        if (newSource != null)
        {
            newSource.clip = audioClip != null ? audioClip : source.clip;
            newSource.Play();
        }
        Destroy(newAudioSource, newSource != null && newSource.clip != null ? newSource.clip.length : 1f);
    }

    private void ApplyTypeVisuals()
    {
        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        rainbowVisualsActive = false;
        rainbowRenderers = null;
        if (allRenderers == null || allRenderers.Length == 0)
        {
            return;
        }

        // The frozen indicator keeps its own glass material; only the slime
        // body/limb renderers should take the type color/material.
        List<Renderer> renderers = new List<Renderer>(allRenderers.Length);
        for (int i = 0; i < allRenderers.Length; i++)
        {
            Renderer r = allRenderers[i];
            if (r == null)
            {
                continue;
            }
            if (frozenIndicator != null
                && (r.gameObject == frozenIndicator || r.transform.IsChildOf(frozenIndicator.transform)))
            {
                continue;
            }
            renderers.Add(r);
        }
        if (renderers.Count == 0)
        {
            return;
        }

        bool useZebraMaterial = Type == SlimeType.Zebra && zebraMaterial != null;
        bool useRainbowMaterial = Type == SlimeType.Rainbow && rainbowMaterial != null;
        Color typeColor = GetTypeColor(Type);

        for (int i = 0; i < renderers.Count; i++)
        {
            Renderer r = renderers[i];

            if (useZebraMaterial)
            {
                r.sharedMaterial = zebraMaterial;
            }
            else if (useRainbowMaterial)
            {
                r.sharedMaterial = rainbowMaterial;
            }
            else if (defaultMaterial != null)
            {
                // Set the material/color on every renderer (body, legs, eyes, etc.)
                // so the whole slime reflects its type.
                r.material = defaultMaterial;
                r.material.color = Type == SlimeType.Rainbow
                    ? Color.HSVToRGB(Mathf.Repeat(rainbowHue, 1f), 0.85f, 1f)
                    : typeColor;
            }
        }

        if (Type == SlimeType.MOAB)
        {
            visualRoot.localScale = new Vector3(10, 10, 10);
        }
        else if (Type == SlimeType.BFB)
        {
            visualRoot.localScale = new Vector3(15, 15, 15);
        }
        else
        {
            visualRoot.localScale = new Vector3(5, 5, 5);
        }

        if (Type == SlimeType.Rainbow && !useRainbowMaterial && defaultMaterial != null)
        {
            rainbowVisualsActive = true;
            rainbowRenderers = renderers.ToArray();
        }
    }

    /// <summary>
    /// Standard BTD lives lost when a slime of this type leaks (its full RBE,
    /// including children it would have spawned).
    /// </summary>
    public static int GetLivesCost(SlimeType type)
    {
        switch (type)
        {
            case SlimeType.Red: return 1;
            case SlimeType.Blue: return 2;
            case SlimeType.Green: return 3;
            case SlimeType.Yellow: return 4;
            case SlimeType.Pink: return 5;
            case SlimeType.Black: return 11;
            case SlimeType.White: return 11;
            case SlimeType.Purple: return 11;
            case SlimeType.Lead: return 23;
            case SlimeType.Zebra: return 23;
            case SlimeType.Rainbow: return 47;
            case SlimeType.Ceramic: return 104;
            case SlimeType.MOAB: return 646;
            default: return 1;
        }
    }

    private static Color GetTypeColor(SlimeType type)
    {
        switch (type)
        {
            case SlimeType.Red:
                return new Color32(230, 45, 45, 255);
            case SlimeType.Blue:
                return new Color32(45, 100, 230, 255);
            case SlimeType.Green:
                return new Color32(55, 200, 80, 255);
            case SlimeType.Yellow:
                return new Color32(245, 220, 55, 255);
            case SlimeType.Pink:
                return new Color32(255, 105, 180, 255);
            case SlimeType.Black:
                return new Color32(30, 30, 36, 255);
            case SlimeType.White:
                return new Color32(245, 245, 245, 255);
            case SlimeType.Purple:
                return new Color32(145, 70, 235, 255);
            case SlimeType.Lead:
                return new Color32(145, 150, 160, 255);
            case SlimeType.Zebra:
                return new Color32(235, 235, 235, 255);
            case SlimeType.Rainbow:
                return new Color32(255, 80, 160, 255);
            case SlimeType.Ceramic:
                return new Color32(128, 64, 0, 255);
            case SlimeType.MOAB:
                return new Color32(128, 128, 255, 255);
            default:
                return Color.white;
        }
    }
}

public enum SlimeType
{
    Red,   // 0
    Blue,  // 1
    Green, // 2
    Yellow,// 3
    Pink,  // 4
    Black, // 5
    White, // 6
    Purple,// 7
    Lead,  // 8
    Zebra, // 9
    Rainbow,// 10
    Ceramic,   // 11
    MOAB, // 12
    BFB, // 13
}
