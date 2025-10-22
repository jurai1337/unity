using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;
    
    private Movement movement;


    [Header("Damage Feedback")]
    public ParticleSystem bloodEffect;
    public AudioSource audioSource;
    public AudioClip hitSound;
    public CanvasGroup screenFlash; // optional: for red flash UI

    void Start()
    {
        currentHealth = maxHealth;
        movement = GetComponent<Movement>();
        if (screenFlash != null)
        {
            screenFlash.alpha = 0f;
        }
    }
    private void Update()
    {
        HudController.Instance.UpdateHealth(currentHealth);
       // health.text = currentHealth.ToString();
      
    }


    public void TakeDamage(int damage, GameObject source = null)
    {
        if (IsDead()) return;
        var mv = GetComponent<Movement>();
        if (mv && mv.IsBoostActive && source != null && mv.IsInvulnerableTo(source))
            return; // ignore while boosted
        currentHealth -= damage;
        //Debug.Log($"Player took {damage} damage. Current HP: {currentHealth}");

        // Trigger feedback
        if (bloodEffect != null)
            bloodEffect.Play();

        if (audioSource != null && hitSound != null)
            audioSource.PlayOneShot(hitSound);

        if (screenFlash != null)
            StartCoroutine(FlashScreen());

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            movement.Die();
        }
    }

    IEnumerator FlashScreen()
    {
        screenFlash.alpha = 1f;
        float duration = 0.3f;

        while (screenFlash.alpha > 0f)
        {
            screenFlash.alpha -= Time.deltaTime / duration;
            yield return null;
        }

        screenFlash.alpha = 0f;
    }
    public bool IsDead()
    {
        return movement.isDead;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }
}
