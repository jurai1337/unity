using UnityEngine;
using System.Collections;

public class FogCurtainReveal : MonoBehaviour
{
    [Header("Scene refs")]
    public Transform player;   // your runner character transform
    public Transform curtain;  // the FogCurtain quad

    [Header("Placement")]
    [Tooltip("Curtain sits this far BEFORE the next spawn Z (toward player).")]
    public float fogInset = 2f;
    [Tooltip("Curtain vertical center. Set so the bottom edge sits near ground.")]
    public float curtainCenterY = 3.5f;

    [Header("Reveal motion")]
    [Tooltip("How far AHEAD (positive Z) we first push the curtain to fully hide new tile.")]
    public float sweepForward = 6f;
    [Tooltip("Time to glide back from pushed position to target edge.")]
    public float sweepDuration = 0.55f;
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    float _targetZ;
    Coroutine _sweep;

    void Reset()
    {
        // Try to auto-find obvious objects if you add the script in-editor
        if (!player) player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (!curtain) curtain = GameObject.Find("FogCurtain")?.transform;
    }

    /// <summary>
    /// Call this whenever your level spawner updates the next tile spawn Z.
    /// Keeps the curtain at the 'edge' (slightly inset toward the player).
    /// </summary>
    public void RepositionToSpawn(float spawnZ)
    {
        _targetZ = spawnZ - fogInset;

        // Place curtain (keep current X, set Y center, set Z)
        var p = curtain.position;
        curtain.position = new Vector3(p.x, curtainCenterY, _targetZ);

        // Keep the curtain facing opposite of the runner's forward
        if (player)
            curtain.forward = -player.forward;
        else
            curtain.forward = Vector3.back; // default (runner goes +Z)
    }

    /// <summary>
    /// Call this right AFTER you spawn a new tile.
    /// It pushes the curtain forward, then eases back to the edge, creating a reveal.
    /// </summary>
    public void PlayRevealSweep()
    {
        if (!isActiveAndEnabled || curtain == null) return;
        if (_sweep != null) StopCoroutine(_sweep);
        _sweep = StartCoroutine(Sweep());
    }

    IEnumerator Sweep()
    {
        float startZ = _targetZ + sweepForward;  // push away from player to hide the new tile
        var p = curtain.position;
        curtain.position = new Vector3(p.x, p.y, startZ);

        float t = 0f;
        while (t < sweepDuration)
        {
            t += Time.deltaTime;
            float k = ease.Evaluate(Mathf.Clamp01(t / sweepDuration));
            float z = Mathf.Lerp(startZ, _targetZ, k);
            curtain.position = new Vector3(p.x, p.y, z);
            yield return null;
        }

        curtain.position = new Vector3(p.x, p.y, _targetZ);
        _sweep = null;
    }
}
