using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Drug Product")]
public class DrugProductData : ScriptableObject
{
    public enum DrugType
    {
        Weed,
        Shrooms,
        Meth,
        Heroin,
        Cocaine
    }
    public DrugType type;
    public string displayName;
    public int valuePerGram;
    public float weight; // in grams
    public GameObject visualPrefab;
}

