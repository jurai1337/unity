using UnityEngine;

[DefaultExecutionOrder(1000)]
public class CameraShake : MonoBehaviour
{
    public float freq = 28f;
    public float ampPos = 0.35f;
    public float ampRot = 0.9f;
    public float decay = 1.6f;

    float _trauma;
    float _sx, _sy, _sz;

    // NEW: remember the neutral local pose
    Vector3 _restLocalPos;
    Quaternion _restLocalRot;

    void Awake()
    {
        _sx = Random.value * 10f + 10f;
        _sy = Random.value * 10f + 20f;
        _sz = Random.value * 10f + 30f;

        _restLocalPos = transform.localPosition;
        _restLocalRot = transform.localRotation;
    }

    void LateUpdate()
    {
        if (_trauma <= 0f)
        {
            // Snap back to neutral local pose when not shaking
            transform.localPosition = _restLocalPos;
            transform.localRotation = _restLocalRot;
            return;
        }

        float t = Time.time * freq;
        float tr = _trauma * _trauma;

        float nx = (Mathf.PerlinNoise(_sx, t) - 0.5f) * 2f;
        float ny = (Mathf.PerlinNoise(_sy, t) - 0.5f) * 2f;
        float nz = (Mathf.PerlinNoise(_sz, t) - 0.5f) * 2f;

        Vector3 posOff = new Vector3(nx, ny * 0.6f, 0f) * ampPos * tr;
        Vector3 eulOff = new Vector3(ny * 1.2f, nx * 0.6f, nz) * ampRot * tr;

        transform.localPosition = _restLocalPos + posOff;
        transform.localRotation = Quaternion.Euler(eulOff) * _restLocalRot;

        _trauma = Mathf.Max(0f, _trauma - decay * Time.deltaTime);
    }

    public void AddTrauma(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);
    public void Clear() { _trauma = 0f; transform.localPosition = _restLocalPos; transform.localRotation = _restLocalRot; }
}
