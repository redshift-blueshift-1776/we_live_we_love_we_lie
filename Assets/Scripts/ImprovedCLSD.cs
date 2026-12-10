using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ImprovedCLSD : MonoBehaviour
{
    [System.Serializable]
    public class ImprovedLyricLine {
        public float duration; // In beats
        public string text;
        public bool rightSide;
    }

    [SerializeField] public string[] lyricsText;
    private List<ImprovedLyricLine> lyrics;

    void ParseLyrics() {
        lyrics = new List<ImprovedLyricLine>();
        string[] lines = lyricsText;

        foreach (string line in lines) {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split(':', 3);
            if (parts.Length < 3) continue;

            if (float.TryParse(parts[0], out float duration)) {
                lyrics.Add(new ImprovedLyricLine { duration = duration, text = parts[2].Trim(), rightSide = (parts[1] == "r") });
            }
        }
    }

    [SerializeField] private TMP_Text lyricsDisplay;
    [SerializeField] private TMP_Text lyricsDisplayRight;
    [SerializeField] private GameObject lyricsBackground;
    [SerializeField] private GameObject lyricsBackgroundRight;
    [SerializeField] private float beatsPerMinute = 120f;

    [SerializeField] private GameObject canvas;

    private int currentLine = 0;
    private double nextLyricTime;
    private float secondsPerBeat;

    private Coroutine doLyricsCoroutine;
    // private Coroutine doProgressCoroutine;
    private bool isAutoPlaying = true;

    [SerializeField] private RectTransform lyricsProgressBarFill;
    private float originalLyricsBarWidth;

    [SerializeField] private RectTransform lyricsLineFillBar;
    [SerializeField] private bool autoStart;

    // Start is called before the first frame update
    void Start() {
        secondsPerBeat = 60f / beatsPerMinute;
        ParseLyrics();
        
        // Don't start the lyrics until the audio actually starts playing
        nextLyricTime = 0;
        currentLine = 0;
        lyricsDisplay.text = ""; // Start with an empty display
        lyricsDisplayRight.text = ""; // Start with an empty display
        lyricsBackgroundRight.SetActive(false);
        lyricsBackground.SetActive(false);
        canvas.SetActive(false);
        originalLyricsBarWidth = lyricsProgressBarFill.sizeDelta.x;
        if (autoStart) {
            showLyrics();
        }
    }

    // Update is called once per frame
    void Update() {

    }

    public void StopAutoPlay() {
        isAutoPlaying = false;

        if (doLyricsCoroutine != null) {
            StopCoroutine(doLyricsCoroutine);
            doLyricsCoroutine = null;
        }
        if (fillLyricsCoroutine != null)
        {
            StopCoroutine(fillLyricsCoroutine);
            fillLyricsCoroutine = null;
        }
        if (lineFillCoroutine != null)
            StopCoroutine(lineFillCoroutine);

        lyricsLineFillBar.sizeDelta = new Vector2(0f, lyricsLineFillBar.sizeDelta.y);

    }

    public void OnNextPressed() {
        if (currentLine < lyrics.Count - 1) {
            if (!isAutoPlaying) {
                currentLine++;
            }
            StopAutoPlay();
            UpdateLyricsDisplay();
        } else {
            // Reached the end manually – treat like skip
            StopAutoPlay();
            lyricsDisplay.text = "";
            canvas.SetActive(false);
            doLyricsCoroutine = null;
        }
        if (currentLine >= lyrics.Count - 1) {
            lyricsDisplay.text = "";
            canvas.SetActive(false);
            doLyricsCoroutine = null;
        }
    }

    public void OnBackPressed() {
        if (currentLine > 0) {
            currentLine--;
            if (isAutoPlaying) {
                currentLine--;
            }
            StopAutoPlay();
            UpdateLyricsDisplay();
        }
    }

    public void OnSkipPressed() {
        //StopCoroutine(doLyricsCoroutine);
        lyricsDisplay.text = "";
        canvas.SetActive(false);
    }

    public void showLyrics() {
        nextLyricTime = 0;
        currentLine = 0;
        lyricsDisplay.text = "";
        canvas.SetActive(true);
        isAutoPlaying = true;

        ResetLyricsProgressBar();

        if (doLyricsCoroutine != null)
            StopCoroutine(doLyricsCoroutine);

        doLyricsCoroutine = StartCoroutine(doLyrics());
        // doProgressCoroutine = StartCoroutine(progressBar());
    }

    public IEnumerator doLyrics() {
        if (nextLyricTime == 0) {
            nextLyricTime = AudioSettings.dspTime;
        }
        double lastDspTime = AudioSettings.dspTime;

        while (currentLine < lyrics.Count && isAutoPlaying) {
            if (AudioListener.pause)
            {
                nextLyricTime += AudioSettings.dspTime - lastDspTime;
                lastDspTime = AudioSettings.dspTime;
                yield return null;
                continue;
            }
            lastDspTime = AudioSettings.dspTime;
            if (AudioSettings.dspTime < nextLyricTime)
            {
                yield return null;
                continue;
            }

            UpdateLyricsDisplay();
            UpdateLyricsProgressBar(startLineFill: true);
            nextLyricTime += lyrics[currentLine].duration * secondsPerBeat;
            currentLine++;
        }

        if (isAutoPlaying) {
            lyricsDisplay.text = "";
            canvas.SetActive(false);
        }

        doLyricsCoroutine = null;
    }

    private void UpdateLyricsDisplay() {
        if (currentLine >= 0 && currentLine < lyrics.Count) {
            fillLyricsCoroutine = StartCoroutine(fillLyrics());
        }
        UpdateLyricsProgressBar();
    }

    public IEnumerator fillLyrics() {
        float elapsed = 0f;
        float duration = lyrics[currentLine].duration / 4 * secondsPerBeat;
        while (elapsed < duration) {
            if (currentLine < lyrics.Count) {
                yield return null;
            }
            if (currentLine >= lyrics.Count)
            {
                yield break;
            }
            string chars = lyrics[currentLine].text;
            int numChars = (int) (chars.Length * elapsed / duration);
            string charsToPut = chars.Substring(0, numChars);
            if (lyrics[currentLine].rightSide) {
                lyricsBackgroundRight.SetActive(true);
                lyricsBackground.SetActive(false);
                lyricsDisplayRight.text = charsToPut;
                lyricsDisplay.text = "";
            } else {
                lyricsBackgroundRight.SetActive(false);
                lyricsBackground.SetActive(true);
                lyricsDisplay.text = charsToPut;
                lyricsDisplayRight.text = "";
            }
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        if (currentLine < lyrics.Count)
        {
            if (lyrics[currentLine].rightSide) {
                lyricsDisplayRight.text = lyrics[currentLine].text;
                lyricsDisplay.text = "";
            } else {
                lyricsDisplay.text = lyrics[currentLine].text;
                lyricsDisplayRight.text = "";
            }
        }
        yield return null;
    }

    private void UpdateLyricsProgressBar(bool startLineFill = false) {
        float percentage = 0f;
        if (lyrics.Count > 1)
        {
            percentage = (float)currentLine / (lyrics.Count - 1);
        }
        float barWidth = percentage * originalLyricsBarWidth;

        lyricsProgressBarFill.sizeDelta = new Vector2(barWidth, lyricsProgressBarFill.sizeDelta.y);

        if (startLineFill && lyrics.Count > 1 && currentLine < lyrics.Count) {
            float segmentWidth = originalLyricsBarWidth / (lyrics.Count - 1);
            float offsetX = segmentWidth * currentLine;

            if (lineFillCoroutine != null)
                StopCoroutine(lineFillCoroutine);

            float lineDuration = lyrics[currentLine].duration * secondsPerBeat;

            // Reset the fill width to 0
            lyricsLineFillBar.sizeDelta = new Vector2(0f, lyricsLineFillBar.sizeDelta.y);

            lineFillCoroutine = StartCoroutine(FillLineBar(lineDuration, segmentWidth, offsetX));
        }
    }

    private void ResetLyricsProgressBar() {
        lyricsProgressBarFill.sizeDelta = new Vector2(0, lyricsProgressBarFill.sizeDelta.y);
    }

    private Coroutine lineFillCoroutine;
    private Coroutine fillLyricsCoroutine;

    private IEnumerator FillLineBar(float duration, float segmentWidth, float offsetX) {
        float elapsed = 0f;

        while (elapsed < duration) {
            float t = elapsed / duration;
            lyricsLineFillBar.sizeDelta = new Vector2(segmentWidth * t, lyricsLineFillBar.sizeDelta.y);
            lyricsLineFillBar.anchoredPosition = new Vector2(offsetX, lyricsLineFillBar.anchoredPosition.y);
            elapsed += Time.unscaledDeltaTime;  // Use unscaled for Realtime
            yield return null;
        }

        // Snap to full at the end
        lyricsLineFillBar.sizeDelta = new Vector2(segmentWidth, lyricsLineFillBar.sizeDelta.y);
    }

}
