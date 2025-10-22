using UnityEngine;


public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    [Header("UI")]
    public TMPro.TextMeshProUGUI scoreText; // Assign in Inspector
    private int totalScore;

    [Header("Prefabs")]
    public ScorePopup scorePopupPrefab;

    private void Awake()
    {
        //ScorePopup.ScorePopupPrefab = scorePopupPrefab;
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public void AddScore(int amount, string reason = "")
    {
        totalScore += amount;
        HudController.Instance.UpdateScore(totalScore);

        

        // Optional: spawn popup
        if (!string.IsNullOrEmpty(reason))
        {
            //Vector3 popupPosition = Camera.main.transform.position + Camera.main.transform.forward * 0.8f + Vector3.up * 1f;
           // ScorePopup.Create(enemy.transform.position + Vector3.up * 1f, 50);
        }
    }


   

    public int GetScore() => totalScore;
}
