using UnityEngine;
using System.Collections;

public class PrewarmFX : MonoBehaviour
{
    public GameObject[] prefabsToWarm;

    IEnumerator Start()
    {
        yield return null;
        if (prefabsToWarm == null) yield break;

        for (int i = 0; i < prefabsToWarm.Length; i++)
        {
            var pf = prefabsToWarm[i];
            if (!pf) continue;

            var fx = Pool.Spawn(pf, new Vector3(9999, 9999, 9999), Quaternion.identity);
            var ps = fx.GetComponentsInChildren<ParticleSystem>(true);
            for (int p = 0; p < ps.Length; p++) ps[p].Play(true);
            yield return new WaitForSeconds(0.05f);
            Pool.Despawn(fx);
        }
    }
}
