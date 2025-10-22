using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Seller : MonoBehaviour
{
    public TMP_Text offerText; // world-space UI text
    private Animator anim;
    private SkinnedMeshRenderer[] appearances;

    public int pricePerGram;
    public int availableWeed;
    public int totalPrice;

    public int minPrice = 3;
    public int maxPrice = 8;
    public int minWeed = 10;
    public int maxWeed = 50;

    void Start()
    {
        anim = GetComponent<Animator>();
        RandomizeAppearance();
        GenerateOffer();
    }

    void GenerateOffer()
    {
        pricePerGram = Random.Range(minPrice, maxPrice + 1);
        availableWeed = Random.Range(minWeed, maxWeed + 1);
        totalPrice = pricePerGram * availableWeed;
        UpdateUIText();
    }

    void UpdateUIText()
    {
        if (offerText != null)
            offerText.text = $"{availableWeed}g - ${totalPrice}";
    }

    void OnTriggerEnter(Collider other)
    {
        PlayerStats stats = other.GetComponent<PlayerStats>();
        if (stats != null && availableWeed > 0)
        {
            Movement mov = other.GetComponent<Movement>();

            if (stats.money >= totalPrice)
            {
                stats.money -= totalPrice;
                stats.weed += availableWeed;
                availableWeed = 0;
                stats.NotifyStatsChanged();
                if (mov != null) mov.moneyCollect.Play();

                anim.SetTrigger("Give");
                offerText.text = "SOLD";
                Debug.Log($"[SELLER] Sold {availableWeed}g for ${totalPrice}");

                StartCoroutine(RemoveSellerAfterDelay());
            }
            else
            {
                anim.SetTrigger("NoMoney");
                Debug.Log("[SELLER] Player can't afford the deal!");
                offerText.text = "NO DEAL";
                StartCoroutine(ShakeOfferText());
            }
        }
    }

    IEnumerator ShakeOfferText()
    {
        Vector3 originalPos = offerText.transform.localPosition;
        float duration = 0.4f;
        float elapsed = 0f;
        float strength = 0.1f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            offerText.transform.localPosition = originalPos + (Vector3)Random.insideUnitCircle * strength;
            yield return null;
        }

        offerText.transform.localPosition = originalPos;
        UpdateUIText(); // restore offer text
    }

    IEnumerator RemoveSellerAfterDelay()
    {
        yield return new WaitForSeconds(2f);
        Destroy(gameObject);
    }

    void RandomizeAppearance()
    {
        appearances = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (appearances.Length == 0) return;

        foreach (var rend in appearances)
            rend.enabled = false;

        appearances[Random.Range(0, appearances.Length)].enabled = true;
    }
}
