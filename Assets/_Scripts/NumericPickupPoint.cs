using UnityEngine;

public class NumericPickupPoint : MonoBehaviour
{
    void OnEnable() => NumericSequenceSpawner.Register(this);
    void OnDisable() => NumericSequenceSpawner.Unregister(this);
}
