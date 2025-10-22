using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameIntroDirector : MonoBehaviour
{
    [Header("Scene Links")]
    public EndlessLevelGenerator levelGenerator;
    public Movement player;           // or your player controller script
    public Camera mainCamera;
    public Camera[] introCameras;           // 3 cameras for overview shots
    public CanvasGroup countdownCanvas;
    public TextMeshProUGUI countdownText;

    [Header("Timings")]
    public float loadWaitTime = 1.5f;       // wait for geometry to finish
    public float cameraCutDelay = 1.0f;     // each camera shot length
    public float countdownDuration = 3f;    // "3..2..1..GO" total
    public float fadeDuration = 0.5f;

    void Start()
    {
        StartCoroutine(IntroSequence());
    }

    IEnumerator IntroSequence()
    {
        // Disable control
        player.enabled = false;
        mainCamera.enabled = false;

        // disable all intro cameras first
        foreach (var cam in introCameras)
            if (cam) cam.enabled = false;

        // Wait for generator to finish initial spawn
        yield return new WaitForSeconds(loadWaitTime);

        // Camera shots
        for (int i = 0; i < introCameras.Length; i++)
        {
            introCameras[i].enabled = true;
            yield return new WaitForSeconds(cameraCutDelay);
            introCameras[i].enabled = false;
        }

        // Countdown phase
        countdownCanvas.alpha = 1;
        float t = countdownDuration;
        int prevNum = 4;

        while (t > 0)
        {
            int num = Mathf.CeilToInt(t);
            if (num != prevNum)
            {
                prevNum = num;
                countdownText.text = num > 0 ? num.ToString() : "GO!";
            }

            t -= Time.deltaTime;
            yield return null;
        }

        // Fade out countdown UI
        float fade = fadeDuration;
        while (fade > 0)
        {
            fade -= Time.deltaTime;
            countdownCanvas.alpha = Mathf.Clamp01(fade / fadeDuration);
            yield return null;
        }
        countdownCanvas.alpha = 0;

        // Switch to gameplay camera and start player
        mainCamera.enabled = true;
        player.enabled = true;
    }
}
