using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using System.Collections;

public class Level6To7Cutscene : MonoBehaviour
{
    [SerializeField] private PlayableDirector director;
    void Start()
    {
        if (director != null && director.state != PlayState.Playing)
        {
            director.Play();
        }
        StartCoroutine(GoToLevel7AfterTimeline());
    }

    void Update()
    {
    }

    private IEnumerator GoToLevel7AfterTimeline()
    {
        float waitSeconds = 30f;
        if (director != null && director.duration > 0)
        {
            waitSeconds = (float)director.duration + 5f;
        }
        yield return new WaitForSecondsRealtime(waitSeconds);
        goToLevel7();
    }

    public void goToLevel7()
    {
        SceneManager.LoadScene("Intro to Level 7");
    }
    
}
