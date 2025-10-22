using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoliceCarTrigger : MonoBehaviour
{
    public AudioSource sirenAudio;
    public GameObject lightsRoot; // Parent GameObject with flashing lights

    private bool triggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        if (other.CompareTag("Player"))
        {
            TriggerSiren();
        }
    }

    void TriggerSiren()
    {
        triggered = true;

        if (sirenAudio != null && !sirenAudio.isPlaying)
            sirenAudio.Play();

        if (lightsRoot != null)
            lightsRoot.SetActive(true);
    }
}

