using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioController : MonoBehaviour
{
    public static AudioController Instance;

    [Header("Audio Sources")]
    public AudioSource sfxSource;
    public AudioSource playerSource;
    public AudioSource zombieSource;
    public AudioSource environmentSource;
    public AudioSource musicSource;
    [Header("Player Clips")]
    public AudioClip footstepClip;
    public AudioClip playerHurtClip;
    public AudioClip playerLandClip;
    public AudioClip playerJumpClip;
    public AudioClip playerSlideClip;
    public AudioClip playerDeathClip;

    [Header("Clips")]
    public AudioClip zombieAttackClip;
    public AudioClip zombieGrowlClip;
    public AudioClip impactClip;
    public AudioClip environmentWindClip;
    public AudioClip backgroundMusicClip;

    void Awake()
    {
        Instance = this;
    }

    public void PlayJump() => playerSource.PlayOneShot(playerJumpClip);
    public void PlayLand() => playerSource.PlayOneShot(playerLandClip);
    public void PlaySlide() => playerSource.PlayOneShot(playerSlideClip);
    public void PlayHurt() => playerSource.PlayOneShot(playerHurtClip);
    public void PlayDeath() => playerSource.PlayOneShot(playerDeathClip);
    public void PlayZombieAttack() => zombieSource.PlayOneShot(zombieAttackClip);
    public void PlayZombieGrowl() => zombieSource.PlayOneShot(zombieGrowlClip);
    public void PlayImpact() => sfxSource.PlayOneShot(impactClip);
    public void PlayEnvironmentSound() => environmentSource.PlayOneShot(environmentWindClip);
    public void PlayMusic() => musicSource.clip = backgroundMusicClip;

    public void PlayFootstep()
    {
        if (footstepClip != null)
            playerSource.PlayOneShot(footstepClip);
    }
}
