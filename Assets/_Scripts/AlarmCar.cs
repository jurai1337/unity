using UnityEngine;

public class AlarmCar : MonoBehaviour
{
    public GameObject glassObject;
    public GameObject shatterFXPrefab;
    public AudioSource alarmSound;

    public Transform carBody; 

    public float bumpDistance = 0.1f;
    public float bumpDuration = 0.3f;

    private bool isBumping = false;
    private Vector3 originalCarBodyPos;
    private float bumpTimer = 0f;

    void Start()
    {
        if (carBody != null)
        {
            originalCarBodyPos = carBody.localPosition;
        }
    }

    public void HitByTire()
    {

        // Play alarm sound
        if (alarmSound != null && !alarmSound.isPlaying)
            alarmSound.Play();

        // Shatter glass
        if (glassObject != null)
        {
            glassObject.SetActive(false);

            if (shatterFXPrefab != null)
            {
                GameObject fx = Instantiate(shatterFXPrefab, glassObject.transform.position, Quaternion.identity);
                Destroy(fx, 2f);
            }
        }

        // Trigger bump
        if (carBody != null && !isBumping)
        {
            isBumping = true;
            bumpTimer = 0f;
        }
    }

    void Update()
    {
        if (isBumping && carBody != null)
        {
            bumpTimer += Time.deltaTime;
            float t = bumpTimer / bumpDuration;

            // Bump down and back up (like a spring)
            float offset = Mathf.Sin(t * Mathf.PI) * -bumpDistance;

            carBody.localPosition = originalCarBodyPos + Vector3.up * offset;

            if (t >= 1f)
            {
                carBody.localPosition = originalCarBodyPos;
                isBumping = false;
            }
        }
    }
}
