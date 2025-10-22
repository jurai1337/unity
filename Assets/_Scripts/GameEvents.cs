using System;
using UnityEngine;

public static class GameEvents
{
    // Combat
    public static event Action<int> OnZombieKilled;              // pass optional zombie type ID if you want
    public static void ZombieKilled(int zombieType = 0) => OnZombieKilled?.Invoke(zombieType);

    public static event Action<string> OnBossKilled;             // bossId if you have multiple bosses
    public static void BossKilled(string bossId) => OnBossKilled?.Invoke(bossId);

    // Traversal
    public static event Action OnJumpedOverCar;
    public static void JumpedOverCar() => OnJumpedOverCar?.Invoke();

    public static event Action OnSlidUnderObstacle;
    public static void SlidUnderObstacle() => OnSlidUnderObstacle?.Invoke();

    public static event Action<string> OnObstacleOvercame; // pass obstacle id/kind if you want
    public static void ObstacleOvercame(string id = "") => OnObstacleOvercame?.Invoke(id);
    // Pickups
    public static event Action<int> OnNumericPickup;             // digit 0..9
    public static void NumericPickup(int digit) => OnNumericPickup?.Invoke(digit);

    // Run/time
    public static event Action<float> OnRunTimeTick;             // seconds since level start
    public static void RunTimeTick(float elapsed) => OnRunTimeTick?.Invoke(elapsed);
}
