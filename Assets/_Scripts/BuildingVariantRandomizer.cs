using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildingVariantRandomizer : MonoBehaviour
{
    public Transform leftParent;
    public Transform rightParent;

    void Start()
    {
        ActivateRandomChild(leftParent);
        ActivateRandomChild(rightParent);
    }

    void ActivateRandomChild(Transform parent)
    {
        if (parent == null || parent.childCount == 0)
            return;

        int randomIndex = Random.Range(0, parent.childCount);
        for (int i = 0; i < parent.childCount; i++)
        {
            parent.GetChild(i).gameObject.SetActive(i == randomIndex);
        }
    }
}
