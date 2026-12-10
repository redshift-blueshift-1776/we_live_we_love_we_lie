using UnityEngine;

public class AudioBlender : MonoBehaviour
{
    [SerializeField] public AudioSource song1;
    [SerializeField] public AudioSource song2;

    [SerializeField] public bool backAndForth;

    [SerializeField] private float minVolume = 0.2f;
    [SerializeField] private float maxVolume = 1.0f;

    void Start()
    {
        double startTime = BeatManager.GetSharedStartDspTime();
        ScheduleIfNoBeatManager(song1, startTime);
        ScheduleIfNoBeatManager(song2, startTime);
    }

    private void ScheduleIfNoBeatManager(AudioSource source, double startTime)
    {
        if (source == null)
        {
            return;
        }
        BeatManager[] beatManagers = FindObjectsByType<BeatManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < beatManagers.Length; i++)
        {
            if (beatManagers[i].enabled && beatManagers[i].audioSource == source)
            {
                return;
            }
        }
        source.Stop();
        source.PlayScheduled(startTime);
    }

    void Update()
    {
        if (backAndForth) {
            float r = Mathf.PingPong(Time.time * minVolume, maxVolume);
            SetRatio(r);
        }
    }

    public void SetRatio(float r)
    {
        if (song1 != null)
        {
            song1.volume = Mathf.Clamp01(maxVolume * (2 * r - r * r));
        }
        if (song2 != null)
        {
            song2.volume = Mathf.Clamp01(maxVolume * (1f - r * r));
        }
    }
}
