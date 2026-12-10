using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BeatManager : MonoBehaviour {
    public static BeatManager Instance;
    
    public AudioSource audioSource;
    public double secondsPerBeat;

    [SerializeField] public float tempo = 120f; // Tempo of the song used

    public double StartDspTime { get; set; }

    private static double sharedStartDspTime;
    private static bool sharedStartDspTimeSet;

    void Awake() {
        if (Instance == null || !Instance.enabled)
        {
            Instance = this;
        }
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
            sharedStartDspTime = AudioSettings.dspTime + 0.1;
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
        double timeSinceStart = AudioSettings.dspTime - StartDspTime;
        int beatsPassed = Mathf.FloorToInt((float)(timeSinceStart / secondsPerBeat));
        return StartDspTime + (beatsPassed + 1) * secondsPerBeat;
    }

    public int GetCurrentBeatNumber() {
        if (secondsPerBeat <= 0)
        {
            return 0;
        }
        double elapsed = AudioSettings.dspTime - StartDspTime;
        if (elapsed <= 0) return 0; // Audio hasn't started yet
        return (int) Mathf.Clamp(Mathf.FloorToInt((float)(elapsed / secondsPerBeat)), 0f, Mathf.Infinity);
    }
}
