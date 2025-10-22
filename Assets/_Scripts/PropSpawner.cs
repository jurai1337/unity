using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PropSpawner : MonoBehaviour
{
    [System.Serializable]
    public class PropGroup
    {
        public string groupName;
        public Transform[] spawnPoints;
        public GameObject[] possibleProps;
        [Range(0f, 1f)] public float spawnChance = 0.6f;
    }
    public List<PropGroup> propGroups;

    public void SpawnProps()
    {
        foreach (PropGroup group in propGroups)
        {
            foreach (Transform point in group.spawnPoints)
            {
                if (Random.value < group.spawnChance && group.possibleProps.Length > 0)
                {
                    GameObject prefab = group.possibleProps[Random.Range(0, group.possibleProps.Length)];
                    GameObject instance = SpawnUtil.InstantiateBudgeted(prefab, point.position, point.rotation, this.transform);

                    // Optional: Apply random rotation and scale
                    PropSettings settings = instance.GetComponent<PropSettings>();
                    if (settings == null || !settings.lockRotation)
                    {
                        instance.transform.Rotate(0f, Random.Range(0f, 360f), 0f);
                    }
                    if (settings == null || !settings.lockScale)
                    {
                        float scaleMultiplier = Random.Range(0.9f, 1.1f);
                        instance.transform.localScale *= scaleMultiplier;
                    }
                    if (settings != null && settings.lockRotation)
                    {
                        // Optional: Flip based on left/right side of road
                        if (point.position.x < 0)
                            instance.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Facing right
                        else
                            instance.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // Facing left
                    }
                }
            }
        }
    }

}

