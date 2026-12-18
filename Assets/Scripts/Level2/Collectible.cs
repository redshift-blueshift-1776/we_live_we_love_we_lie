using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System;
using TMPro;
using UnityEngine.SceneManagement;

public class Collectible : MonoBehaviour
{
    public int id;
    [SerializeField] public GameObject gameManager;
    public ToFindWhatIveBecome gm;

    [SerializeField] public GameObject collectSound;

    [SerializeField] public GameObject particleObject;
    private bool collected;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if (particleObject != null) particleObject.SetActive(false);
        gameObject.SetActive(true);
        if (gameManager == null)
        {
            gameManager = GameObject.Find("ToFindWhatIveBecome");
            if (gameManager == null) gameManager = GameObject.Find("GameManager");
            if (gameManager == null)
            {
                var found = FindFirstObjectByType<ToFindWhatIveBecome>();
                if (found != null) gameManager = found.gameObject;
            }
        }
        if (gameManager != null)
            gm = gameManager.GetComponent<ToFindWhatIveBecome>();
        if (gm == null)
        {
            var found = FindFirstObjectByType<ToFindWhatIveBecome>();
            if (found != null) { gm = found; gameManager = found.gameObject; }
        }
        if (gm == null) Debug.LogWarning("Collectible: ToFindWhatIveBecome not found for id " + id);
        if (collectSound != null) collectSound.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        transform.Rotate(0, 90f * Time.deltaTime, 0);
    }

    public IEnumerator collect() {
        int usePostProcessing = PlayerPrefs.GetInt("useVisualEffects", 1);
        if (particleObject != null && usePostProcessing != 0) {
            particleObject.SetActive(true);
        }
        if (gm == null)
        {
            Debug.LogWarning("Collectible.collect: gm is null");
            collected = false;
            yield break;
        }
        int oldUsingAlternate = gm.usingAlternate;
        float duration = 2f;
        float elapsed = 0f;
        gm.CollectItem(id);
        Vector3 oldPosition = transform.position + new Vector3(0,0,0);
        Vector3 targetPosition = transform.position + new Vector3(0,100,0);
        while (elapsed < duration) {
            float t = elapsed / duration;

            transform.position = Vector3.Lerp(oldPosition, targetPosition, t);

            elapsed += Time.deltaTime;
            yield return null;
        }
        if (particleObject != null) particleObject.SetActive(false);
        // Destroy(gameObject);
        if (gm == null) yield break;
        if (!gm.endless) {
            gameObject.SetActive(false);
        } else if (gm.usingAlternate == oldUsingAlternate) {
            transform.position = transform.position + new Vector3(0,-1000,0);
            collected = false;
            if (collectSound != null) collectSound.SetActive(false);
        }
    }

    public void Interact() {
        if (collected)
        {
            return;
        }
        collected = true;
        Debug.Log("Interacting");
        if (collectSound != null)
        {
            collectSound.SetActive(false);
            collectSound.SetActive(true);
        }
        StartCoroutine(collect());
    }
}
