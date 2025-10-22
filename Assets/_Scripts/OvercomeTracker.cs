using UnityEngine;

public class OvercomeTracker : MonoBehaviour
{
    [Tooltip("Time window after an overcome where a 'jump over' won't count.")]
    public float recentWindow = 0.75f;

    float _until;

    public void MarkOvercome() { _until = Time.time + recentWindow; }
    public bool WasOvercomeRecently => Time.time < _until;
}
