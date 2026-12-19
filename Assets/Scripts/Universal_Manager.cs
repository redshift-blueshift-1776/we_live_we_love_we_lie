using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System;
using TMPro;
using UnityEngine.SceneManagement;

public class Universal_Manager : MonoBehaviour
{
    [SerializeField] public bool debug;

    [Header("Statistics Needed")]
    [SerializeField] public int numLevels; // Story Mode
    [SerializeField] public int numHardLevels;
    [SerializeField] public int numNonInfiniteLevels;

    [SerializeField] public int numOpenExplorationCollectibles;
    [SerializeField] public int numOpenExplorationLevels;

    [Header("Unlocked Levels")]
    public bool[] unlockedEasy;
    public bool[] unlockedHard;
    public bool[] unlockedEndless;
    

    [Header("Overall Achievements")]
    public bool[] beatStoryModeLevels;
    public bool beatStoryMode;
    public bool beatStoryModeWithoutFailing;
    public bool[] beatHardLevels;
    public bool[] beatNonInfiniteLevels;

    [Header("Speedrun Achievements")]
    public bool level1Speedrun;
    public bool level2Speedrun;
    public bool level3Speedrun;
    public bool level4Speedrun;
    public bool level5Speedrun;
    public bool level5Speedrun2;
    public bool level6Speedrun;
    public bool level7Speedrun;

    [Header("Level 1 Achievements")]
    public bool level1Layer20;
    public bool level1Layer20noWSUpDown;
    public bool level1Layer20DLeft;
    public bool level1Layer50;
    public bool level1Layer100;

    [Header("Level 2 Achievements")]
    public bool level2iteration5;
    public bool level2iteration10;
    public bool level2iteration5noGrapple;
    public bool level2iteration10noGrapple;

    [Header("Level 3 Achievements")]
    public bool level3iteration5;

    [Header("Level 4 Achievements")]
    public bool level4GetBetrayed;

    [Header("Level 5 Achievements")]

    [Header("Level 8 Achievements")]
    public bool level8Get1500;
    public bool level8Get2000;

    [Header("For Final Elimination")]
    public bool justBeatLevel8;

    [Header("Open Exploration")]
    public bool[] openExplorationCollectibles;
    public int numCollectiblesCollected;
    public bool openExplorationCollect10Collectibles;
    public bool openExplorationCollect20Collectibles;
    public bool openExplorationCollect30Collectibles;
    public bool openExplorationCollect40Collectibles;
    public bool openExplorationCollect50Collectibles;
    public bool[] openExplorationBallChallenges;
    public bool[] openExplorationLevel5Collectibles;
    public bool[] openExplorationLevel10Collectibles;

    [Header("Camera Effects")]
    public int usePostProcessing;
    [SerializeField] public RenderTexture defaultRenderTexture;
    [SerializeField] public RenderTexture cameraEffect;
    [SerializeField] public GameObject defaultRawImage;
    [SerializeField] public GameObject cameraEffectRawImage;

    [SerializeField] private TMP_Text volumeText;
    private float volumeTextTimer;
    [SerializeField] private TMP_Text sensitivityText;
    private float sensitivityTextTimer;

    public bool skipTransitions = false;

    public bool mobileSuperCheat = false;

    public static Universal_Manager Instance { get; private set; }

    private Camera _cachedMainCamera;

    private Camera GetMainCamera()
    {
        if (_cachedMainCamera == null || !_cachedMainCamera.gameObject.activeInHierarchy)
            _cachedMainCamera = Camera.main;
        else
        {
            var currentMain = Camera.main;
            if (currentMain != null && currentMain != _cachedMainCamera)
                _cachedMainCamera = currentMain;
        }
        return _cachedMainCamera;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Destroy duplicate instances
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject); // Persist this instance
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        unlockedEasy = new bool[8] {
            true, true, true, true, true, true, true, true
        };
        unlockedHard = new bool[8];
        unlockedEndless = new bool[8];
        beatStoryModeLevels = new bool[numLevels];
        beatHardLevels = new bool[numHardLevels];
        beatNonInfiniteLevels = new bool[numNonInfiniteLevels];
        openExplorationCollectibles = new bool[numOpenExplorationCollectibles];
        numCollectiblesCollected = 0;
        openExplorationBallChallenges = new bool[numOpenExplorationLevels];
        openExplorationLevel5Collectibles = new bool[numOpenExplorationLevels];
        openExplorationLevel10Collectibles = new bool[numOpenExplorationLevels];
        _cachedMainCamera = Camera.main;
        if (defaultRawImage != null) {
            defaultRawImage.SetActive(false);
        } else {
            Debug.LogWarning("Universal_Manager: defaultRawImage not assigned in inspector.");
        }
        if (cameraEffectRawImage != null) {
            cameraEffectRawImage.SetActive(false);
        } else {
            Debug.LogWarning("Universal_Manager: cameraEffectRawImage not assigned in inspector.");
        }
        if (volumeText != null)
        {
            volumeText.alpha = 0f;
        }
        if (sensitivityText != null)
        {
            sensitivityText.gameObject.SetActive(false);
        }
    }

    private void ShowSensitivityText(float sensitivity)
    {
        if (sensitivityText != null)
        {
            sensitivityText.gameObject.SetActive(true);
            int percent = Mathf.RoundToInt(Mathf.Clamp(sensitivity, 0.25f, 5f) / 5f * 100f);
            sensitivityText.text = "Sensitivity: " + percent + "%";
            sensitivityText.alpha = 1f;
        }
        sensitivityTextTimer = 2f;
    }

    private void ShowVolumeText(float volume)
    {
        if (volumeText != null)
        {
            int percent = Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f);
            volumeText.text = "Volume: " + percent + "%";
            volumeText.alpha = 1f;
        }
        volumeTextTimer = 2f;
    }

    private bool CheatCombo(KeyCode first, KeyCode second)
    {
        return (Input.GetKeyDown(first) && Input.GetKey(second))
            || (Input.GetKey(first) && Input.GetKeyDown(second));
    }

    // Update is called once per frame
    void Update()
    {
        level1Layer20 = PlayerPrefs.GetInt("level1Layer20", 0) == 1;
        level1Layer50 = PlayerPrefs.GetInt("level1Layer50", 0) == 1;
        level1Layer100 = PlayerPrefs.GetInt("level1Layer100", 0) == 1;

        level2iteration5 = PlayerPrefs.GetInt("level2iteration5", 0) == 1;
        level2iteration10 = PlayerPrefs.GetInt("level2iteration10", 0) == 1;
        level2iteration5noGrapple = PlayerPrefs.GetInt("level2iteration5noGrapple", 0) == 1;
        level2iteration10noGrapple = PlayerPrefs.GetInt("level2iteration10noGrapple", 0) == 1;

        level3iteration5 = PlayerPrefs.GetInt("level3iteration5", 0) == 1;

        level4GetBetrayed = PlayerPrefs.GetInt("level4GetBetrayed", 0) == 1;

        level8Get1500 = PlayerPrefs.GetInt("level8Get1500", 0) == 1;
        level8Get2000 = PlayerPrefs.GetInt("level8Get2000", 0) == 1;

        beatStoryMode = PlayerPrefs.GetInt("beatStoryMode", 0) == 1;

        usePostProcessing = PlayerPrefs.GetInt("useVisualEffects", 1);
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("audioMasterVolume", 1f));
        if (volumeTextTimer > 0f)
        {
            volumeTextTimer -= Time.unscaledDeltaTime;
            if (volumeText != null)
            {
                volumeText.alpha = Mathf.Clamp01(volumeTextTimer / 0.5f);
            }
        }
        if (sensitivityTextTimer > 0f)
        {
            sensitivityTextTimer -= Time.unscaledDeltaTime;
            if (sensitivityText != null)
            {
                sensitivityText.alpha = Mathf.Clamp01(sensitivityTextTimer / 0.5f);
                if (sensitivityTextTimer <= 0f)
                {
                    sensitivityText.gameObject.SetActive(false);
                }
            }
        }
        var mainCam = GetMainCamera();
        if (mainCam != null)
        {
            // Fallback to extension method if component lookup fails (URP 17)
            if (!mainCam.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData)) {
                cameraData = mainCam.GetUniversalAdditionalCameraData();
            }
            if (cameraData != null)
            {
                cameraData.renderPostProcessing = usePostProcessing != 0;
            }

            if (usePostProcessing == 2) {
                mainCam.targetTexture = cameraEffect;
                if (defaultRawImage != null) {
                    defaultRawImage.SetActive(false);
                }
                if (cameraEffectRawImage != null) {
                    cameraEffectRawImage.SetActive(true);
                }
                Application.targetFrameRate = 10;
            } else {
                mainCam.targetTexture = null;
                if (defaultRawImage != null) {
                    defaultRawImage.SetActive(true);
                }
                if (cameraEffectRawImage != null) {
                    cameraEffectRawImage.SetActive(false);
                }
                Application.targetFrameRate = -1;
            }
        }

        skipTransitions = PlayerPrefs.GetInt("skipTransitions") == 1;
        mobileSuperCheat = PlayerPrefs.GetInt("mobileSuperCheat") == 1;

        // --------------------
        // VISUAL "CHEAT CODES"
        // --------------------

        // High Detail Mode
        if (CheatCombo(KeyCode.E, KeyCode.P)) {
            Debug.Log("Enabling Post Processing");
            PlayerPrefs.SetInt("useVisualEffects", 1);
            PlayerPrefs.Save();
        }

        // Super Low Detail Mode
        if (CheatCombo(KeyCode.P, KeyCode.I)) {
            Debug.Log("Using Image Pixel");
            PlayerPrefs.SetInt("useVisualEffects", 2);
            PlayerPrefs.Save();
        }

        // Low Detail Mode
        if (CheatCombo(KeyCode.N, KeyCode.P)) {
            Debug.Log("Disabling Post Processing");
            PlayerPrefs.SetInt("useVisualEffects", 0);
            PlayerPrefs.Save();
        }

        // Master volume down/up
        if (Input.GetKeyDown(KeyCode.LeftBracket))
        {
            float volumeDown = Mathf.Clamp01(PlayerPrefs.GetFloat("audioMasterVolume", 1f) - 0.1f);
            PlayerPrefs.SetFloat("audioMasterVolume", volumeDown);
            PlayerPrefs.Save();
            ShowVolumeText(volumeDown);
            Debug.Log("Master volume: " + volumeDown);
        }
        if (Input.GetKeyDown(KeyCode.RightBracket))
        {
            float volumeUp = Mathf.Clamp01(PlayerPrefs.GetFloat("audioMasterVolume", 1f) + 0.1f);
            PlayerPrefs.SetFloat("audioMasterVolume", volumeUp);
            PlayerPrefs.Save();
            ShowVolumeText(volumeUp);
            Debug.Log("Master volume: " + volumeUp);
        }

        // Mouse sensitivity down/up (same 0.25-5 range as the Level 5 sliders)
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            float sensitivityDown = Mathf.Clamp(PlayerPrefs.GetFloat("MouseSensitivity", 2.5f) - 0.25f, 0.25f, 5f);
            PlayerPrefs.SetFloat("MouseSensitivity", sensitivityDown);
            PlayerPrefs.Save();
            ShowSensitivityText(sensitivityDown);
            Debug.Log("Mouse sensitivity: " + sensitivityDown);
        }
        if (Input.GetKeyDown(KeyCode.Equals))
        {
            float sensitivityUp = Mathf.Clamp(PlayerPrefs.GetFloat("MouseSensitivity", 2.5f) + 0.25f, 0.25f, 5f);
            PlayerPrefs.SetFloat("MouseSensitivity", sensitivityUp);
            PlayerPrefs.Save();
            ShowSensitivityText(sensitivityUp);
            Debug.Log("Mouse sensitivity: " + sensitivityUp);
        }

        // Toggle legacy/new collect system (default: legacy)
        if (CheatCombo(KeyCode.T, KeyCode.G))
        {
            int legacyValue = PlayerPrefs.GetInt("legacyCollectSystem", 1) == 1 ? 0 : 1;
            PlayerPrefs.SetInt("legacyCollectSystem", legacyValue);
            PlayerPrefs.Save();
            Debug.Log("Legacy collect system: " + (legacyValue == 1 ? "ON" : "OFF"));
        }

        // Show Cursor
        if (CheatCombo(KeyCode.C, KeyCode.V))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Hide Cursor
        if (CheatCombo(KeyCode.H, KeyCode.C))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Skip or not skip transitions
        if (CheatCombo(KeyCode.N, KeyCode.T))
        {
            Debug.Log("Skipping Transition Animations");
            PlayerPrefs.SetInt("skipTransitions", 1);
            PlayerPrefs.Save();
        }

        if (CheatCombo(KeyCode.Y, KeyCode.T))
        {
            Debug.Log("Not skipping Transition Animations");
            PlayerPrefs.SetInt("skipTransitions", 0);
            PlayerPrefs.Save();
        }

        // ------------------
        // TRUE "CHEAT CODES"
        // ------------------

        // Quit to Menu
        if (CheatCombo(KeyCode.Q, KeyCode.M)) {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(0);
        }

        // Go to Level Select (MAIN CHEAT CODE)
        if (CheatCombo(KeyCode.L, KeyCode.S)) {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(8);
        }

        // Begin Story
        if (CheatCombo(KeyCode.B, KeyCode.S)) {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(23);
        }

        // Force Reset
        if (CheatCombo(KeyCode.F, KeyCode.R))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // Skip to Level Cheat Codes
        if (CheatCombo(KeyCode.F, KeyCode.Alpha1))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 1");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha2))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 2");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha3))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 3");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha4))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 4");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha5))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 5");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha6))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 6");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha7))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 7");
        }
        if (CheatCombo(KeyCode.F, KeyCode.Alpha8))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Intro to Level 8");
        }

        // Skip to Open Exploration Cheat Codes
        if (CheatCombo(KeyCode.O, KeyCode.Alpha1))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Open Exploration 2");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha2))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Open Exploration After Level 1");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha3))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("FootballGame");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha4))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Alien Party Intro");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha5))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Open Exploration 4");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha6))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Open Exploration Before Level 6");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha7))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Level6To7");
        }
        if (CheatCombo(KeyCode.O, KeyCode.Alpha8))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Open Exploration Before Level 8");
        }

        // ------------
        // ACHIEVEMENTS
        // ------------
        if (debug) {
            unlockedHard = new bool[8] {
                true, true, true, true, true, true, true, true
            };
            unlockedEndless = new bool[8] {
                true, true, true, true, true, true, true, true
            };
        } else {
            for (int i = 1; i <= numLevels; i++) {
                beatStoryModeLevels[i - 1] = PlayerPrefs.GetInt("beatStoryModeLevels" + i, 0) == 1;
                unlockedHard[i - 1] = PlayerPrefs.GetInt("unlockedHard" + i, 0) == 1;
                unlockedEndless[i - 1] = PlayerPrefs.GetInt("unlockedEndless" + i, 0) == 1;
            }

            for (int i = 0; i < numOpenExplorationCollectibles; i++) {
                openExplorationCollectibles[i] = PlayerPrefs.GetInt("openExplorationCollectibles" + i, 0) == 1;
            }

            int newNumCollectiblesCollected = 0;
            for (int i = 0; i < numOpenExplorationCollectibles; i++) {
                newNumCollectiblesCollected += openExplorationCollectibles[i] ? 1 : 0;
            }
            numCollectiblesCollected = newNumCollectiblesCollected;
            if (numCollectiblesCollected >= 10) {
                openExplorationCollect10Collectibles = true;
            } else {
                openExplorationCollect10Collectibles = false;
            }
            if (numCollectiblesCollected >= 20) {
                openExplorationCollect20Collectibles = true;
            } else {
                openExplorationCollect20Collectibles = false;
            }
            if (numCollectiblesCollected >= 30) {
                openExplorationCollect30Collectibles = true;
            } else {
                openExplorationCollect30Collectibles = false;
            }
            if (numCollectiblesCollected >= 40) {
                openExplorationCollect40Collectibles = true;
            } else {
                openExplorationCollect40Collectibles = false;
            }
            if (numCollectiblesCollected >= 50) {
                openExplorationCollect50Collectibles = true;
            } else {
                openExplorationCollect50Collectibles = false;
            }

            int[] perLevelCollectCounts = new int[numOpenExplorationLevels];
            for (int i = 0; i < openExplorationCollectibles.Length; i++)
            {
                if (openExplorationCollectibles[i])
                {
                    int levelIndex = i / 10;
                    if (levelIndex >= 0 && levelIndex < perLevelCollectCounts.Length)
                    {
                        perLevelCollectCounts[levelIndex]++;
                    }
                }
            }
            for (int i = 0; i < perLevelCollectCounts.Length; i++)
            {
                if (openExplorationLevel5Collectibles != null && i < openExplorationLevel5Collectibles.Length)
                {
                    openExplorationLevel5Collectibles[i] = perLevelCollectCounts[i] >= 5;
                }
                if (openExplorationLevel10Collectibles != null && i < openExplorationLevel10Collectibles.Length)
                {
                    openExplorationLevel10Collectibles[i] = perLevelCollectCounts[i] >= 10;
                }
            }

            for (int i = 0; i < numOpenExplorationLevels; i++) {
                openExplorationBallChallenges[i] = PlayerPrefs.GetInt("openExplorationBallChallenges" + i, 0) == 1;
            }
        }
    }
}
