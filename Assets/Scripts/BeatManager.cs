using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BeatManager : MonoBehaviour {
    public static BeatManager Instance;
    
    public AudioSource audioSource;
    public double secondsPerBeat;

    [SerializeField] public float tempo = 120f; // Tempo of the song used

    public double StartDspTime { get; set; }

    private static double sharedStartDspTime;
    private static bool sharedStartDspTimeSet;
    private static bool sharedResetHooked;

    void Awake() {
        if (Instance == null || !Instance.enabled)
        {
            Instance = this;
        }
        if (!sharedResetHooked)
        {
            sharedResetHooked = true;
            SceneManager.sceneLoaded += OnSceneLoadedResetShared;
        }
    }

    private static void OnSceneLoadedResetShared(Scene scene, LoadSceneMode mode)
    {
        sharedStartDspTimeSet = false;
    }

    void Start() {
        if (tempo <= 0f)
        {
            tempo = 120f;
        }
        secondsPerBeat = 60f / tempo;
        StartDspTime = GetSharedStartDspTime();
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.PlayScheduled(StartDspTime);
        }
    }

    public static double GetSharedStartDspTime()
    {
        if (!sharedStartDspTimeSet)
        {
            sharedStartDspTime = AudioSettings.dspTime + 0.25;
            sharedStartDspTimeSet = true;
        }
        return sharedStartDspTime;
    }

    public double GetSecondsPerBeat() {
        return secondsPerBeat;
    }

    public double GetNextBeatTime() {
        if (secondsPerBeat <= 0)
        {
            return StartDspTime;
        }
        double songTime = GetSongTime();
        double nextBeatSongTime = (Mathf.FloorToInt((float)(songTime / secondsPerBeat)) + 1) * secondsPerBeat;
        return AudioSettings.dspTime + (nextBeatSongTime - songTime);
    }

    public double GetSongTime()
    {
        if (audioSource != null && (audioSource.isPlaying || audioSource.time > 0f))
        {
            return audioSource.time;
        }
        return AudioSettings.dspTime - StartDspTime;
    }

    public int GetCurrentBeatNumber() {
        if (secondsPerBeat <= 0)
        {
            return 0;
        }
        double elapsed = GetSongTime();
        if (elapsed <= 0)
        {
            return 0; // Audio hasn't started yet
        }
        return (int) Mathf.Clamp(Mathf.FloorToInt((float)(elapsed / secondsPerBeat)), 0f, Mathf.Infinity);
    }
}
