using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class AchievementsListUI : MonoBehaviour
{
    public Transform content;
    public GameObject achievementRowPrefab;

    void Start()
    {
        var U = Universal_Manager.Instance;

        if (U == null)
        {
            return;
        }

        AddHeader("Story Mode");
        for (int i = 0; i < U.beatStoryModeLevels.Length; i++)
        {
            AddAchievement(
                "Beat Level " + (i+1),
                "Complete the level in Story Mode.",
                U.beatStoryModeLevels[i]
            );
        }
        AddAchievement("Beat Story Mode", "Beat Story Mode in One Run", U.beatStoryMode);

        // AddHeader("Speedrun Achievements");
        // AddAchievement("Level 1 Speedrun", "Beat Level 1 within the time limit.", U.level1Speedrun);
        // AddAchievement("Level 2 Speedrun", "Beat Level 2 within the time limit.", U.level2Speedrun);

        AddHeader("Level 1 Achievements");
        AddAchievement("Reach Layer 20", "", U.level1Layer20);
        AddAchievement("Reach Layer 50", "", U.level1Layer50);
        AddAchievement("Reach Layer 100", "", U.level1Layer100);

        AddHeader("Level 2 Achievements");
        AddAchievement("Reach Iteration 5", "", U.level2iteration5);
        AddAchievement("Reach Iteration 10", "", U.level2iteration10);
        AddAchievement("Reach Iteration 5, No Grapple", "Reach Iteration 5 without using the grapple gun.", U.level2iteration5noGrapple);
        AddAchievement("Reach Iteration 10, No Grapple", "Reach Iteration 5 without using the grapple gun.", U.level2iteration10noGrapple);

        AddHeader("Level 3 Achievements");
        AddAchievement("Reach Iteration 5", "", U.level3iteration5);

        AddHeader("Level 4 Achievements");
        AddAchievement("Get Betrayed", "", U.level4GetBetrayed);

        AddHeader("Level 8 Achievements");
        AddAchievement("Get 1500 Points", "", U.level8Get1500);
        AddAchievement("Get 2000 Points", "", U.level8Get2000);

        AddHeader("Open Exploration");
        AddAchievement("Find 10 Collectibles", "", U.openExplorationCollect10Collectibles);
        AddAchievement("Find 20 Collectibles", "", U.openExplorationCollect20Collectibles);
        AddAchievement("Find 30 Collectibles", "", U.openExplorationCollect30Collectibles);
        AddAchievement("Find 40 Collectibles", "", U.openExplorationCollect40Collectibles);
        AddAchievement("Find 50 Collectibles", "", U.openExplorationCollect50Collectibles);
        for (int i = 0; i < U.numOpenExplorationLevels; i++)
        {
            AddAchievement(
                "Ball Challenge " + (i+1),
                "Complete Ball Challenge " + (i+1) + " in Open Exploration.",
                U.openExplorationBallChallenges[i]
            );
        }

        // AddHeader("Open Exploration Collectibles Per Level");
        string[] openExplorationLevelNames = new string[]
        {
            "Open Exploration 1",
            "Open Exploration 2",
            "Open Exploration After Level 1",
            "Open Exploration 3",
            "Open Exploration 4",
            "Open Exploration Before Level 6",
            "Open Exploration Before Level 8"
        };
        for (int i = 0; i < openExplorationLevelNames.Length; i++)
        {
            bool got5 = U.openExplorationLevel5Collectibles != null && i < U.openExplorationLevel5Collectibles.Length && U.openExplorationLevel5Collectibles[i];
            bool got10 = U.openExplorationLevel10Collectibles != null && i < U.openExplorationLevel10Collectibles.Length && U.openExplorationLevel10Collectibles[i];
            AddAchievement("Find 5 Collectibles in " + openExplorationLevelNames[i], "", got5);
            AddAchievement("Find 10 Collectibles in " + openExplorationLevelNames[i], "", got10);
        }

    }

    void AddHeader(string title)
    {
        var header = Instantiate(achievementRowPrefab, content);
        header.transform.GetChild(0).GetComponent<Image>().enabled = false;
        header.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = "<u>" + title + "</u>";
        header.transform.GetChild(1).GetComponent<TextMeshProUGUI>().fontSize = 72f;
        header.transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = "";
    }

    void AddAchievement(string title, string description, bool achieved)
    {
        var row = Instantiate(achievementRowPrefab, content);
        var icon = row.transform.GetChild(0).GetComponent<Image>();
        var t = row.transform.GetChild(1).GetComponent<TextMeshProUGUI>();
        var d = row.transform.GetChild(2).GetComponent<TextMeshProUGUI>();

        icon.color = achieved ? Color.green : Color.red;
        icon.GetComponentInChildren<TMP_Text>().text = achieved ? "Y" : "N";

        t.text = title;
        t.color = achieved ? Color.white : Color.red;
        d.text = description;
    }

    public void ClearPlayerPrefs() {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    public void EnableMobileSuperCheat()
    {
        PlayerPrefs.SetInt("mobileSuperCheat", 1);
        PlayerPrefs.Save();
    }

    public void DisableMobileSuperCheat()
    {
        PlayerPrefs.SetInt("mobileSuperCheat", 0);
        PlayerPrefs.Save();
    }
}
