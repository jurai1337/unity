using UnityEngine;

public class TargetIndicatorManager : MonoBehaviour
{
    public static TargetIndicatorManager Instance { get; private set; }
    public TargetIndicator indicatorPrefab;

    TargetIndicator _inst;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (indicatorPrefab == null) return;
        _inst = Instantiate(indicatorPrefab);
        DontDestroyOnLoad(_inst.gameObject); // optional
    }

    public void PointAt(Transform t)
    {
        if (!_inst) return;
        if (t) _inst.Show(t);
        else _inst.Unfollow();
    }

    public void Hide() => PointAt(null);
}
