using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;
using System.Collections;

public class Level2to3Cutscene : MonoBehaviour
{
    [SerializeField] public PlayableDirector director;

    public static double dspStartTime;

    void Start()
    {
        dspStartTime = 0;
        StartCoroutine(StartCutsceneDSP());
        StartCoroutine(DelayedFallbackLevel3());
    }

    private bool levelLoadStarted;

    IEnumerator DelayedFallbackLevel3()
    {
        float waitSeconds = 60f;
        if (director != null && director.duration > 0)
        {
            waitSeconds = (float)director.duration + 10f;
        }
        yield return new WaitForSecondsRealtime(waitSeconds);
        goToLevel3();
    }

    IEnumerator StartCutsceneDSP()
    {
        yield return null;

        if (director == null)
        {
            yield break;
        }

        dspStartTime = AudioSettings.dspTime + 0.2;

        director.time = 0;
        director.initialTime = 0;

        director.Play();

        if (director.playableGraph.IsValid())
        {
            director.playableGraph.GetRootPlayable(0).SetSpeed(0);
        }

        while (AudioSettings.dspTime < dspStartTime)
        {
            yield return null;
        }

        if (director.playableGraph.IsValid())
        {
            director.playableGraph.GetRootPlayable(0).SetSpeed(1);
        }
    }

    public void goToLevel3()
    {
        if (levelLoadStarted)
        {
            return;
        }
        levelLoadStarted = true;
        SceneManager.LoadScene("Intro to Level 3");
    }

    public void goToDanceSequence()
    {
        SceneManager.LoadScene("DanceSequence");
    }
}