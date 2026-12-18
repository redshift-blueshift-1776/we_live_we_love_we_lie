using UnityEngine;

public class BeatSyncedLegacyDancer : MonoBehaviour
{
    public BeatManager beatManager;
    public Animation animationComponent;

    [Header("Dance Clips (Legacy)")]
    public AnimationClip[] dances;

    [Header("Dance Settings")]
    public int beatsPerLoop = 8;

    [SerializeField] private int currentDance = 0;

    // [Header("Fine Tune")]
    // [Tooltip("Shift animation earlier/later in beats")]
    // [SerializeField] private float beatPhaseOffset = 0f;


    // private double songStartDSP;
    // private float secondsPerBeat;

    void Start()
    {
        beatManager = BeatManager.Instance;
        animationComponent = GetComponent<Animation>();

        if (beatManager == null)
        {
            Destroy(gameObject);
            return;
        }

        SetDance(currentDance);
    }

    private int lastBeat = -1;

    void Update()
    {
        if (beatManager == null)
        {
            return;
        }

        int currentBeat = beatManager.GetCurrentBeatNumber();

        if (currentBeat != lastBeat)
        {
            OnBeat(currentBeat);
            lastBeat = currentBeat;
        }
    }

    void OnBeat(int beatNumber)
    {
        if (beatsPerLoop <= 0 || dances == null || dances.Length == 0 || currentDance < 0 || currentDance >= dances.Length)
        {
            return;
        }
        int beatInDance = beatNumber % beatsPerLoop;
        float normalizedTime = (float)beatInDance / beatsPerLoop;

        AnimationClip clip = dances[currentDance];
        if (clip == null || animationComponent == null || animationComponent[clip.name] == null)
        {
            return;
        }
        float clipTime = normalizedTime * clip.length;

        animationComponent[clip.name].time = clipTime;
        animationComponent.Sample();
    }

    
    public void SetDance(int index)
    {
        if (dances == null || dances.Length == 0 || animationComponent == null)
        {
            return;
        }
        currentDance = Mathf.Clamp(index, 0, dances.Length - 1);

        animationComponent.Stop();
        animationComponent.clip = dances[currentDance];
        animationComponent.Play();

        Debug.Log($"Changed Dance To: {dances[currentDance].name}");
    }
}