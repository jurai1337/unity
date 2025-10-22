using UnityEngine;
using System;

public static class PlayerDeathEvents
{
    /// <summary>Fired exactly once when the player dies. Args: (playerTransform, deathPoint)</summary>
    public static event Action<Transform, Vector3> OnPlayerDied;

    public static void Raise(Transform player, Vector3 deathPoint)
    {
        OnPlayerDied?.Invoke(player, deathPoint);
    }
}
