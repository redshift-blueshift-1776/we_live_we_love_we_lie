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
    [SerializeField, Min(0f)] private float moveSpeed = 67f;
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
    public bool IsAlive => !isDying;

    [Header("Splitting")]
    [SerializeField] private GameObject slimeEnemyPrefab;
    [SerializeField] private float childSpawnSpread = 0.4f;

    [Header("Visuals")]
    [SerializeField] private GameObject slimeIndicator;
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material zebraMaterial;
    [SerializeField] private Material rainbowMaterial;

    [Header("Sound Effects")]
    [SerializeField] private GameObject audioSourcePrefab;
    [SerializeField] private AudioClip audioClip;

    public int slimelevel;

    public SlimeType Type => (SlimeType)Mathf.Clamp(
        slimelevel, (int)SlimeType.Red, (int)SlimeType.Rainbow);

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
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

    public float CurrentSpeed => moveSpeed * speedMultiplier;
    public float SplineProgress => splineT;

    public event Action<BTD8_Slime> OnDeath;
    public event Action<BTD8_Slime> OnReachedEnd;

    private SplineContainer splineContainer;
    private float splineLength = 1f;
    private float splineT;
    private float bouncePhase;
    private float speedMultiplier = 1f;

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

    public void SetSlimeLevel(int i)
    {
        slimelevel = Mathf.Clamp(i, (int)SlimeType.Red, (int)SlimeType.Rainbow);
        if (started)
        {
            ApplyTypeVisuals();
        }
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
        CurrentHealth = maxHealth;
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

        if (splineContainer == null)
        {
            splineContainer = FindFirstObjectByType<SplineContainer>();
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
            bounceVisualRoot.localPosition = visualRestLocalPosition + bounceVisualRoot.InverseTransformVector(worldOffset);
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

        if (slimelevel == (int)SlimeType.Black || slimelevel == (int)SlimeType.White || slimelevel == (int)SlimeType.Purple)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Pink, offset);
            SpawnChild((int)SlimeType.Pink, -offset);
        }
        else if (slimelevel == (int)SlimeType.Lead)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Black, offset);
            SpawnChild((int)SlimeType.Black, -offset);
        }
        else if (slimelevel == (int)SlimeType.Zebra)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Black, offset);
            SpawnChild((int)SlimeType.White, -offset);
        }
        else if (slimelevel == (int)SlimeType.Rainbow)
        {
            Vector3 offset = transform.right * Mathf.Max(0f, childSpawnSpread);
            SpawnChild((int)SlimeType.Zebra, offset);
            SpawnChild((int)SlimeType.Zebra, -offset);
        }
        else if (slimelevel > (int)SlimeType.Red)
        {
            SpawnChild(slimelevel - 1, Vector3.zero);
        }
    }

    private void SpawnChild(int level, Vector3 offset)
    {
        GameObject child = Instantiate(slimeEnemyPrefab, transform.position + offset, transform.rotation);
        child.name = $"BTD8 Slime ({level})";

        BTD8_Slime childScript = child.GetComponent<BTD8_Slime>();
        if (childScript != null)
        {
            childScript.SetSlimeLevel(level);
            childScript.SetSplineProgress(splineT, splineContainer);
        }

        // Child slimes must be tracked or the wave ends while they are alive.
        if (EndlessSpawner.Instance != null)
        {
            EndlessSpawner.Instance.RegisterEnemy(child);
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
        if (slimeIndicator == null)
        {
            return;
        }

        Renderer r = slimeIndicator.GetComponent<Renderer>();
        if (r == null || defaultMaterial == null)
        {
            return;
        }

        r.material = defaultMaterial;
        switch (Type)
        {
            case SlimeType.Red:
                r.material.color = new Color32(255, 0, 0, 0);
                break;
            case SlimeType.Blue:
                r.material.color = new Color32(0, 0, 255, 0);
                break;
            case SlimeType.Green:
                r.material.color = new Color32(0, 255, 0, 0);
                break;
            case SlimeType.Yellow:
                r.material.color = new Color32(255, 255, 0, 0);
                break;
            case SlimeType.Pink:
                r.material.color = new Color32(255, 0, 255, 0);
                break;
            case SlimeType.Black:
                r.material.color = new Color32(0, 0, 0, 0);
                break;
            case SlimeType.White:
                r.material.color = new Color32(255, 255, 255, 0);
                break;
            case SlimeType.Purple:
                r.material.color = new Color32(128, 0, 255, 0);
                break;
            case SlimeType.Lead:
                r.material.color = new Color32(128, 128, 128, 0);
                break;
            case SlimeType.Zebra:
                if (zebraMaterial != null)
                {
                    r.material = zebraMaterial;
                }
                break;
            case SlimeType.Rainbow:
                if (rainbowMaterial != null)
                {
                    r.material = rainbowMaterial;
                }
                break;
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
    // Ceramic,   // 11
}
