using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Customer : MonoBehaviour
{
    private Animator anim;
    public int weedDemand;
    public TMP_Text demandText; // Reference to world-space UI Text above customer
    private SkinnedMeshRenderer[] appearances;

    void Start()
    {
        anim = GetComponent<Animator>();
        weedDemand = Random.Range(1, 11); // Random between 1 and 10
        if (demandText != null)
            demandText.text = $"{weedDemand}";
        RandomizeAppearance();
    }
    IEnumerator AnimateTextFeedback(bool success, int amount)
    {
        Color startColor = success ? Color.green : Color.red;
        string message = success ? $"+{amount}" : $"x";
        Vector3 originalScale = demandText.transform.localScale;
        Vector3 enlargedScale = originalScale * 1.5f;

        float duration = 1.2f;
        float elapsed = 0f;
        Vector3 startPos = demandText.transform.position;
        Vector3 targetPos = startPos + Vector3.up * 0.5f;

        demandText.color = startColor;
        demandText.text = message;
        demandText.transform.localScale = enlargedScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            demandText.transform.position = Vector3.Lerp(startPos, targetPos, t);
            demandText.color = new Color(startColor.r, startColor.g, startColor.b, 1f - t);
            yield return null;
        }

        Destroy(gameObject); // Customer disappears after feedback
    }
    IEnumerator ShakeText()
    {
        Vector3 originalPos = demandText.transform.localPosition;
        float elapsed = 0f;
        float duration = 0.4f;
        float strength = 0.1f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            demandText.transform.localPosition = originalPos + (Vector3)Random.insideUnitCircle * strength;
            yield return null;
        }

        demandText.transform.localPosition = originalPos;
        demandText.text = $"{weedDemand}";
        demandText.color = Color.white;
    }

    void OnTriggerEnter(Collider other)
    {
        PlayerStats stats = other.GetComponent<PlayerStats>();

        if (stats != null)
        {
            Movement mov = other.GetComponent<Movement>();
            if(mov != null)
            {
                if (stats.weed >= weedDemand)
                {
                    stats.weed -= weedDemand;
                    stats.AddMoney(stats.weedPrice * weedDemand);
                    mov.moneyCollect.Play();
                    stats.NotifyStatsChanged();
                    anim.SetTrigger("Cheer");
                    //Debug.Log($"Sold {weedDemand} weed for ${stats.weedPrice * weedDemand}");

                    StartCoroutine(AnimateTextFeedback(true, stats.weedPrice * weedDemand));
                }
                else
                {
                    anim.SetTrigger("Sad");
                    //Debug.Log($"Not enough weed! Customer wants {weedDemand}, you have {stats.weed}");

                    StartCoroutine(ShakeText());
                    StartCoroutine(AnimateTextFeedback(false, 0));
                }

            }

        }
    }
    void RandomizeAppearance()
    {
        // Get all SkinnedMeshRenderers in children, including inactive
        appearances = GetComponentsInChildren<SkinnedMeshRenderer>(true);

        Debug.Log($"Found {appearances.Length} SkinnedMeshRenderers on customer '{name}'");

        // If none found, report and return
        if (appearances.Length == 0)
        {
         //   Debug.LogWarning("No SkinnedMeshRenderers found!");
            return;
        }

        // Disable all appearances
        foreach (var rend in appearances)
        {
            rend.enabled = false;
           // Debug.Log($"Disabled renderer: {rend.name}");
        }

        int index = Random.Range(0, appearances.Length);
        var chosen = appearances[index];
        chosen.enabled = true;
      //  Debug.Log($"Enabled random renderer: {chosen.name}");

    }
}