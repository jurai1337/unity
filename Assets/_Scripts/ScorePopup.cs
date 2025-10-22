using UnityEngine;
using TMPro;

public class ScorePopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textMesh;

    private float duration = 1.5f;
    private float floatSpeed = 1.5f;
    private float elapsedTime;
    private Vector3 moveDir;
    private CanvasGroup canvasGroup;

    public void Setup(string text, Color color, Vector3 directionOffset)
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

        textMesh.text = text;
        textMesh.color = color;
        moveDir = directionOffset.normalized * 0.5f + Vector3.up;
        transform.localScale = Vector3.one;
        elapsedTime = 0f;
        canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        float t = elapsedTime / duration;

        transform.position += moveDir * Time.deltaTime;
        transform.localScale = Vector3.one * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
        canvasGroup.alpha = 1f - t;

        if (t >= 1f)
        {
            ScorePopupPool.Instance.ReturnPopup(this);
        }

        // Face camera
        transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position);
    }

    public static void Create(Vector3 position, int scoreAmount, string specialText = null)
    {
        if (ScorePopupPool.Instance == null)
        {
            Debug.LogError("ScorePopupPool not set up.");
            return;
        }

        var numberPopup = ScorePopupPool.Instance.GetPopup();
        numberPopup.transform.position = position;
        numberPopup.Setup("+" + scoreAmount, Color.red, Vector3.right * Random.Range(-0.3f, 0.3f));

        if (!string.IsNullOrEmpty(specialText))
        {
            var labelPopup = ScorePopupPool.Instance.GetPopup();
            labelPopup.transform.position = position + Vector3.up * 0.3f;
            labelPopup.Setup(specialText, Color.red, Vector3.left * Random.Range(0.2f, 0.5f));
        }
    }
}
