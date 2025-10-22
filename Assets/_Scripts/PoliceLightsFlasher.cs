using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PoliceLightsFlasher : MonoBehaviour
{
    public GameObject redLight;
    public GameObject blueLight;

    public float flashInterval = 0.2f;

    private bool isFlashing = false;

    void OnEnable()
    {
        StartFlashing();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (redLight) redLight.SetActive(false);
        if (blueLight) blueLight.SetActive(false);
        isFlashing = false;
    }

    public void StartFlashing()
    {
        if (!isFlashing)
        {
            isFlashing = true;
            StartCoroutine(FlashLights());
        }
    }

    System.Collections.IEnumerator FlashLights()
    {
        while (true)
        {
            if (redLight) redLight.SetActive(true);
            if (blueLight) blueLight.SetActive(false);
            yield return new WaitForSeconds(flashInterval);

            if (redLight) redLight.SetActive(false);
            if (blueLight) blueLight.SetActive(true);
            yield return new WaitForSeconds(flashInterval);
        }
    }
}
