using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System;
using TMPro;
using UnityEngine.SceneManagement;

public class InteractionManager : MonoBehaviour
{
    public static InteractionManager Instance;

    public GameObject npcVisual;
    public Transform player;

    public List<NPC_Open_Exploration> nearbyNPCs = new();
    private List<NPC_Open_Exploration> allNPCs = new List<NPC_Open_Exploration>();
    private NPC_Open_Exploration currentNPC;

    public bool inConversation = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (!inConversation)
        {
            SelectClosestNPC();
        }

        if (Input.GetKeyDown(KeyCode.K))
        {
            nearbyNPCs.Clear();
            currentNPC = null;
        }

        if (npcVisual != null)
        {
            npcVisual.SetActive(currentNPC != null && !inConversation);
        }

        if (!inConversation && currentNPC != null && Input.GetMouseButtonDown(1))
        {
            StartConversation(currentNPC);
        }

        if (inConversation && Input.GetKeyDown(KeyCode.E))
        {
            EndConversation(currentNPC);
        }
    }


    public void RegisterNPC(NPC_Open_Exploration npc)
    {
        if (!nearbyNPCs.Contains(npc))
        {
            nearbyNPCs.Add(npc);
        }
    }

    private List<NPC_Open_Exploration> toRemove = new();

    public void UnregisterNPC(NPC_Open_Exploration npc)
    {
        if (currentNPC == npc)
        {
            if (inConversation)
            {
                EndConversation(npc);
            }

            currentNPC = null;
        }
        toRemove.Add(npc);
    }

    void LateUpdate()
    {
        foreach (var npc in toRemove)
        {
            nearbyNPCs.Remove(npc);
        }

        toRemove.Clear();
    }


    void SelectClosestNPC()
    {
        if (player == null)
        {
            currentNPC = null;
            return;
        }
        if (allNPCs.Count == 0)
        {
            NPC_Open_Exploration[] foundNPCs = FindObjectsByType<NPC_Open_Exploration>(FindObjectsSortMode.None);
            for (int i = 0; i < foundNPCs.Length; i++)
            {
                if (foundNPCs[i] != null && !allNPCs.Contains(foundNPCs[i]))
                {
                    allNPCs.Add(foundNPCs[i]);
                }
            }
        }
        float closestDist = float.MaxValue;
        NPC_Open_Exploration closest = null;

        // iterate over a copy
        foreach (var npc in nearbyNPCs.ToArray())
        {
            if (npc == null)
            {
                continue;
            }

            float dist = npc.DistanceToTalkTrigger(player.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = npc;
            }
        }

        // Proximity fallback: trigger registration alone is unreliable after
        // conversation teleports, so also consider any NPC within its
        // interact range even if its trigger never fired.
        foreach (var npc in allNPCs.ToArray())
        {
            if (npc == null)
            {
                allNPCs.Remove(npc);
                continue;
            }

            float dist = npc.DistanceToTalkTrigger(player.position);
            if (dist <= npc.interactRange && dist < closestDist)
            {
                closestDist = dist;
                closest = npc;
            }
        }

        currentNPC = closest;
    }

    void StartConversation(NPC_Open_Exploration npc)
    {
        if (inConversation || npc == null || npc.talkingTo)
        {
            return;
        }

        inConversation = npc.StartConversationWrapper();
    }


    public void EndConversation(NPC_Open_Exploration npc)
    {
        if (!inConversation || npc == null)
        {
            return;
        }

        inConversation = false;
        npc.endConversation();
    }

}