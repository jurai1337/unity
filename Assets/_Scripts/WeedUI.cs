using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeedUI : MonoBehaviour
{
    public TMP_Text moneyText;
    public TMP_Text weedText;
    public PlayerStats stats;

    void Start()
    {
        stats.onStatsChanged += UpdateUI;
        UpdateUI();
    }

    void UpdateUI()
    {
        moneyText.text = $"Money: ${stats.money}";
        weedText.text = $"Weed: {stats.weed}";
    }
}

