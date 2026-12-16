using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System;
using TMPro;
using UnityEngine.SceneManagement;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI;

public class GenerateWorld : MonoBehaviour
{
    [SerializeField] public GameObject Level1Reference;
    [SerializeField] public GameObject Pillar;
    [SerializeField] public GameObject player;
    [SerializeField] public GameObject Building;
    [SerializeField] public GameObject gameManager;
    [SerializeField] public SecondWeLiveWeLoveWeLie gm;

    [Header("Square Rings")]
    [SerializeField] public GameObject SquareRingsReference;
    [SerializeField] public GameObject SquareRing;
    [SerializeField] public float ringOffset;
    [SerializeField] public float ringOffsetRotation;
    [SerializeField] public int numRings;
    [SerializeField] public int numRingsInRotation;

    [Header("A Place Called Home")]
    [SerializeField] public GameObject APlaceCalledHomeReference;
    [SerializeField] public GameObject Fence;
    [SerializeField] public float fenceOffset;
    [SerializeField] public float fenceVariance;
    [SerializeField] public int numFences;
    [SerializeField] public GameObject FadeBuilding;
    [SerializeField] public GameObject FadeLightpole;
    [SerializeField] public float fadeBuildingOffset;
    [SerializeField] public int numFadeBuildings;

    public double secondsPerBeat;

    private double nextChangeTime;

    public bool doingStuff;

    private int initialBeat = -1;

    public int phase = 0;

    int useEffect;

    private Color spectreColor = new Color(127f / 255f, 224f / 255f, 255f / 255f);

    public bool customLevel;

    public bool generatedSquareRings = false;

    [SerializeField] private GameObject trainStation;
    [SerializeField] private GameObject dancers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        useEffect = PlayerPrefs.GetInt("useVisualEffects", 0);

        if (gameManager != null) {
            gm = gameManager.GetComponent<SecondWeLiveWeLoveWeLie>();
        }
        if (gm == null) gm = FindFirstObjectByType<SecondWeLiveWeLoveWeLie>();
        if (BeatManager.Instance != null)
        {
            nextChangeTime = BeatManager.Instance.GetNextBeatTime();
        }
        secondsPerBeat = 60.0 / 145.0 / 4.0;
        Debug.Log(secondsPerBeat);
        phase = 0;
        doingStuff = false;
        customLevel = gm != null ? gm.customLevel : false;
        generatedSquareRings = false;

        trainStation.SetActive(false);
        dancers.SetActive(false);
        // Custom levels should be a void - no story visuals, just forward movement.
        // Only generate story pillars/rings when not custom.
        if (!customLevel && useEffect != 0) {
            GenerateLevel1();
            trainStation.SetActive(true);
            dancers.SetActive(true);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (gm == null) {
            gm = FindFirstObjectByType<SecondWeLiveWeLoveWeLie>();
        }
        if (gm == null || !gm.gameActive) return;
        if (BeatManager.Instance == null || BeatManager.Instance.audioSource == null || !BeatManager.Instance.audioSource.isPlaying)
        {
            return;
        }

        // Sync BPM for custom levels so forward movement matches note timing (story uses 145 BPM)
        // SecondWeLiveWeLoveWeLie sets its secondsPerBeat to 60/bpm/4 for custom; mirror it here.
        if (customLevel && gm != null)
        {
            // Keep in sync if custom map changed BPM
            double customSpb = gm.secondsPerBeat;
            if (customSpb > 0 && Math.Abs(secondsPerBeat - customSpb) > 0.0001)
                secondsPerBeat = customSpb;
            // Also keep customLevel flag in sync in case it was toggled after Start
            customLevel = gm.customLevel;
        }

        if (initialBeat == -1) {
            initialBeat = BeatManager.Instance.GetCurrentBeatNumber();
        }

        int currentBeat = BeatManager.Instance.GetCurrentBeatNumber();
        // Custom levels: 1 measure (4 beats) ready is now handled in SecondWeLiveWeLoveWeLie
        // (song/notes delayed 4 beats after pressing Start). Movement should start as soon as song starts,
        // like story's forward phase. Story keeps original 32/48 phrasing.
        if (customLevel)
        {
            // Start forward immediately when song starts (0-1 beats after initialBeat)
            // initialBeat is set when BeatManager audio starts (after ready). Use >=0 to catch first frame.
            if (currentBeat - initialBeat >= 0 && currentBeat - initialBeat < 2) {
                if (!doingStuff) {
                    Debug.Log("custom void: starting forward at song start (0 beats after initialBeat)");
                    phase = 1; // skip building drop
                    StartCoroutine(MoveThings());
                    doingStuff = true;
                }
            }
        }
        else
        {
            // Story mode: use >= with a phase check instead of == so a frame
            // hitch (or the 10fps super-low-detail mode) cannot skip the exact
            // beat number and leave the player permanently stationary.
            if (phase == 0 && currentBeat - initialBeat >= 32)
            {
                if (!doingStuff)
                {
                    Debug.Log("calling coroutine MoveThings() on currentBeat - initialBeat == 32");
                    StartCoroutine(MoveThings());
                    doingStuff = true;
                }
            }
            if (phase == 1 && currentBeat - initialBeat >= 48)
            {
                if (!doingStuff)
                {
                    Debug.Log("calling coroutine MoveThings() on currentBeat - initialBeat == 48");
                    StartCoroutine(MoveThings());
                    doingStuff = true;
                }
            }
        }

            // Custom levels are a void - skip story visuals (rings / A Place Called Home)
            if (!customLevel)
            {
                // Refresh the preference so toggling low detail before the
                // rings spawn is honoured. 0 = low detail: no decorative
                // spawning at all, matching the pillar gate in Start().
                useEffect = PlayerPrefs.GetInt("useVisualEffects", 1);

                if (useEffect != 0 && !generatedSquareRings && player.transform.position.z > 5000)
                {
                    generatedSquareRings = true;
                    StartCoroutine(GenerateAPlaceCalledHome());
                    StartCoroutine(GenerateSquareRings());
                }

                if (useEffect != 0 && generatedSquareRings && SquareRingsReference != null && player.transform.position.z > 10000)
                {
                    foreach (Transform ring in SquareRingsReference.transform)
                    {
                        bool active =
                            ring.position.z >
                            player.transform.position.z - 500f;

                        if (ring.gameObject.activeSelf != active)
                        {
                            ring.gameObject.SetActive(active);
                        }
                    }
                }
            }
    }

    public IEnumerator MoveThings()
    {
        Debug.Log("Moving things " + phase);

        // Cache current beat-based duration in seconds
        double startDSP = AudioSettings.dspTime;
        double duration = 0;
        Vector3 startPos, targetPos;

        if (phase == 0)
        {
            // Move building downward for 15 beats
            duration = 15 * secondsPerBeat;
            startPos = Building.transform.position;
            targetPos = startPos + new Vector3(0, -150f, 0);
        }
        else if (phase == 1)
        {
            // Move player forward for 2047 beats
            duration = 2047 * secondsPerBeat;
            startPos = player.transform.position;
            targetPos = startPos + new Vector3(0, 0, 20470f);
        }
        else
        {
            // No more phases
            yield break;
        }

        // Interpolate smoothly over DSP time
        double endDSP = startDSP + duration;

        while (AudioSettings.dspTime < endDSP)
        {
            double t = (AudioSettings.dspTime - startDSP) / duration;
            float smoothT = Mathf.SmoothStep(0f, 1f, (float)t);

            if (phase == 0)
                Building.transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
            else if (phase == 1)
                player.transform.position = Vector3.Lerp(startPos, targetPos, (float) t);

            yield return null;
        }

        // Snap exactly to final position (no floating error)
        if (phase == 0)
            Building.transform.position = targetPos;
        else if (phase == 1)
            player.transform.position = targetPos;

        phase++;
        doingStuff = false;
    }


    public void GenerateLevel1() {
        float zSoFar = Level1Reference.transform.position.z;
        float gap = 20f;
        for (int x = 0; x < 5; x++) {
            for (int z = 0; z < 20; z++) {
                GameObject newPillar = Instantiate(Pillar);
                newPillar.transform.SetParent(Level1Reference.transform);
                newPillar.transform.localScale = new Vector3(1f, 1f, 1f);
                newPillar.transform.localPosition = new Vector3(gap * x - 40, 0, zSoFar + gap * z);
            }
        }
    }

    public IEnumerator GenerateSquareRings() {
        for (int i = 0; i < numRings; i++) {
            GameObject newSquareRing = Instantiate(SquareRing);
            newSquareRing.transform.SetParent(SquareRingsReference.transform);
            newSquareRing.transform.localPosition = new Vector3(0, 0, i * ringOffset);
            newSquareRing.transform.localRotation = Quaternion.Euler(0, 0, i * ringOffsetRotation);
            SquareRing sr = newSquareRing.GetComponent<SquareRing>();
            sr.H = ((float) i) / numRingsInRotation;
            yield return null;
        }
        yield return null;
    }

    public IEnumerator GenerateAPlaceCalledHome() {
        for (int i = 0; i < numFences; i++) {
            GameObject newFence = Instantiate(Fence);
            newFence.transform.SetParent(APlaceCalledHomeReference.transform);
            newFence.transform.localPosition = new Vector3(0f - (5f + UnityEngine.Random.Range(0f, fenceVariance)), 0, i * fenceOffset);
            newFence = Instantiate(Fence);
            newFence.transform.SetParent(APlaceCalledHomeReference.transform);
            newFence.transform.localPosition = new Vector3(0f + (5f + UnityEngine.Random.Range(0f, fenceVariance)), 0, i * fenceOffset);
            yield return null;
        }
        for (int i = 0; i < numFadeBuildings; i++) {
            GameObject newFadeBuilding = Instantiate(FadeBuilding);
            newFadeBuilding.transform.SetParent(APlaceCalledHomeReference.transform);
            newFadeBuilding.transform.localPosition = new Vector3(-100, 0, (i + 0.5f) * fadeBuildingOffset);
            newFadeBuilding.transform.localRotation = Quaternion.Euler(0, 90, 0);
            newFadeBuilding = Instantiate(newFadeBuilding);
            newFadeBuilding.transform.SetParent(APlaceCalledHomeReference.transform);
            newFadeBuilding.transform.localPosition = new Vector3(100, 0, (i + 0.5f) * fadeBuildingOffset);
            newFadeBuilding.transform.localRotation = Quaternion.Euler(0, 90, 0);
            GameObject newFadeLightpole = Instantiate(FadeLightpole);
            newFadeLightpole.transform.SetParent(APlaceCalledHomeReference.transform);
            newFadeLightpole.transform.localPosition = new Vector3(25, 0, i * fadeBuildingOffset);
            newFadeLightpole = Instantiate(FadeLightpole);
            newFadeLightpole.transform.SetParent(APlaceCalledHomeReference.transform);
            newFadeLightpole.transform.localPosition = new Vector3(-25, 0, i * fadeBuildingOffset);
            yield return null;
        }

        Debug.Log("Rings: " + numRings);
        Debug.Log("Fences: " + (numFences * 2));
        Debug.Log("Fade Buildings: " + (numFadeBuildings * 2));
        Debug.Log("Lightpoles: " + (numFadeBuildings * 2));
        yield return null;
    }
}
