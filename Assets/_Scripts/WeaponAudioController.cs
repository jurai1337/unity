using UnityEngine;

public class WeaponAudioController : MonoBehaviour
{
    private AudioSource audioSource;
    private WeaponData currentWeapon;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void SetWeapon(WeaponData weaponData)
    {
        currentWeapon = weaponData;
    }

    public void PlayFireSound()
    {
        if (currentWeapon?.fireSfx != null)
            PlaySound(currentWeapon.fireSfx);
    }

   /*
    public void PlayEmptyMagazineSound()
    {
        if (currentWeapon?.empt != null)
            PlaySound(currentWeapon.emptyMagazineSound);
    }*/
    private void PlaySound(AudioClip clip)
    {
        if (audioSource == null)
        {
            Debug.LogError("AudioSource is missing!");
            return;
        }

        if (clip == null)
        {
            Debug.LogWarning("Trying to play a null sound clip.");
            return;
        }

        audioSource.PlayOneShot(clip);
    }
}
