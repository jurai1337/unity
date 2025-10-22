using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HudController : MonoBehaviour
{
    public static HudController Instance;

    [Header("References")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI healthText;
   //  public Image weaponIcon;
   // public TextMeshProUGUI ammoText;
   // public TextMeshProUGUI weaponName;
    public GameObject autoFireButton;
    public Transform weaponSlotParent;
    public GameObject weaponSlotPrefab;
   


    [Header("Animation")]
    public Animator hudAnimator;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    
    public void UpdateScore(int score)
    {
        scoreText.text = score.ToString();
        AnimatePulse(scoreText.gameObject);
    }

    public void UpdateHealth(int health)
    {
        healthText.text = health.ToString();
        //AnimatePulse(healthText.gameObject);
    }
    /*
    public void UpdateAmmo(int current, int total)
    {
        ammoText.text = $"{current} / {total}";
    }

    public void UpdateWeaponIcon(Sprite icon)
    {
        weaponIcon.sprite = icon;
    }
    public void UpdateWeaponName(string name)
    {
        weaponName.text = $"{name}";
    }
    public void ToggleAutoFireButton(bool isOn)
    {
        autoFireButton.SetActive(isOn);
    }
    */
    private void AnimatePulse(GameObject obj)
    {
        var anim = obj.GetComponent<Animator>();
        if (anim) anim.SetTrigger("Pulse");
    }
}
