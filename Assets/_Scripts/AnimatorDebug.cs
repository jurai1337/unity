using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimatorDebug : MonoBehaviour
{
    public Animator animator;
    public bool debug = true;
    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (debug)
        {
            for (int i = 0; i < animator.layerCount; i++)
            {
                Debug.Log($"Layer {i}: Weight = {animator.GetLayerWeight(i)}");
            }
        }

    }
}

