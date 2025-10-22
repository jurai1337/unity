using UnityEngine;

public class PlayerUpperBodyController : MonoBehaviour
{
    [SerializeField] Animator anim;
    [SerializeField] Movement movement;

    // names used in Animator
    static readonly int ID_BoostActive = Animator.StringToHash("BoostActive");

    // optional: weight lerp for aim layer
    [Header("Layer Names")]
    public string aimLayerName = "Upper_Aim";
    public string boostLayerName = "Upper_Boost";
    [Header("Blend Speeds")]
    public float layerBlendSpeed = 8f;

    int aimLayerIndex = -1;
    int boostLayerIndex = -1;
    float targetAimWeight = 1f;

    void Awake()
    {
        if (!anim) anim = GetComponent<Animator>();
        if (!movement) movement = FindObjectOfType<Movement>();
    }

    void OnEnable()
    {
        if (movement != null)
        {
            movement.OnBoostStarted += HandleBoostStart;
            movement.OnBoostEnded += HandleBoostEnd;
        }
    }

    void OnDisable()
    {
        if (movement != null)
        {
            movement.OnBoostStarted -= HandleBoostStart;
            movement.OnBoostEnded -= HandleBoostEnd;
        }
    }

    void Start()
    {
        aimLayerIndex = anim.GetLayerIndex(aimLayerName);
        boostLayerIndex = anim.GetLayerIndex(boostLayerName);
        if (boostLayerIndex >= 0) anim.SetLayerWeight(boostLayerIndex, 0f);
    }

    void HandleBoostStart()
    {
        // flag the animator state
        anim.SetBool(ID_BoostActive, true);

        // turn off aiming layer smoothly
        targetAimWeight = 0f;

        // turn on boost layer
        if (boostLayerIndex >= 0) anim.SetLayerWeight(boostLayerIndex, 1f);
    }

    void HandleBoostEnd()
    {
        anim.SetBool(ID_BoostActive, false);

        // restore aiming layer after boost
        targetAimWeight = 1f;

        // fade out boost layer
        if (boostLayerIndex >= 0) anim.SetLayerWeight(boostLayerIndex, 0f);
    }

    void Update()
    {
        // continuously blend aim layer toward target
        if (aimLayerIndex >= 0)
        {
            float w = anim.GetLayerWeight(aimLayerIndex);
            w = Mathf.Lerp(w, targetAimWeight, Time.deltaTime * layerBlendSpeed);
            anim.SetLayerWeight(aimLayerIndex, w);
        }
    }
}
