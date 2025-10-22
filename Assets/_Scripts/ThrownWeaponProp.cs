using System.Collections.Generic;
using UnityEngine;

public class ThrownWeaponProp : MonoBehaviour
{
    [System.Serializable]
    public struct Variant
    {
        public string weaponId;   // e.g., "pistol", "uzi", "magnum"
        public GameObject model;  // the child mesh GO
    }

    [Tooltip("Map weaponId -> child model GameObject.")]
    public List<Variant> variants = new();

    // Optional: auto-destroy fallback if spawner forgets
    public float autoDestroyAfter = 4f;

    public void Apply(string id)
    {
        bool any = false;
        for (int i = 0; i < variants.Count; i++)
        {
            var v = variants[i];
            bool on = !string.IsNullOrEmpty(id) && v.weaponId == id;
            if (v.model) v.model.SetActive(on);
            any |= on;
        }

        // If unknown id, show nothing (or keep your pistol as default if you prefer)
        if (!any)
        {
            for (int i = 0; i < variants.Count; i++)
                if (variants[i].model) variants[i].model.SetActive(false);
        }

        if (autoDestroyAfter > 0f)
            Destroy(gameObject, autoDestroyAfter);
    }
}
