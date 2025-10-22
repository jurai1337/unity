using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
// Optional: add using Cinemachine; if you use it

public class DeathCinematicDirector : MonoBehaviour
{
    [Header("Hook up")]
    public Camera mainCam;                       // if null, will use Camera.main
    [Tooltip("Optional pelvis/chest name search (Hips/Spine) if the passed transform is the root.")]
    public string[] corpseFocusBoneNames = { "Hips", "Pelvis", "Spine", "Spine1", "Spine2", "Root" };

    [Header("Timing")]
    public float delayBeforeCinematic = 0.8f;    // wait after death, keep gameplay cam
    public float panAndSlowmoDuration = 1.2f;    // do both together
    public float holdAtMinForMenu = 0.6f;        // extra beat before menu
    public float minTimeScale = 0.2f;            // don’t freeze instantly; go to 0 later

    [Header("Camera move (small + gentle)")]
    [Tooltip("Local offset from corpse at the start of the move (x=side, y=up, z=back).")]
    public Vector3 startLocalOffset = new Vector3(0.0f, 1.2f, -4.0f);
    [Tooltip("Local offset at the end of the move (tiny dolly/pan).")]
    public Vector3 endLocalOffset = new Vector3(0.25f, 1.35f, -3.4f);
    public Vector3 lookLocalOffset = new Vector3(0f, 0.65f, 0f);
    [Tooltip("Tiny FOV change for a subtle close-up.")]
    public float endFOVDelta = -4f;              // e.g., 60 -> 56

    [Header("Easing")]
    public AnimationCurve moveEase = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve slowmoEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Menu / Debug")]
    public bool autoShowMenu = true;             // turn OFF while tweaking
    public bool debugHoldNoMenu = false;         // stays at min timescale, no menu
    public string restartButtonText = "Restart";
    public string titleText = "You Died";
    public Font fallbackFont;

    float originalFOV, originalFixed;
    bool running;
    Transform corpse;        // what we’ll frame
    Vector3 corpseAnchor;    // focus point (pelvis/chest)
    Transform focusBone;     // resolved bone if found

    void Awake()
    {
        if (!mainCam) mainCam = Camera.main;
        if (mainCam) originalFOV = mainCam.fieldOfView;
        originalFixed = Time.fixedDeltaTime;
    }

    void OnEnable() { PlayerDeathEvents.OnPlayerDied += OnPlayerDied; }
    void OnDisable() { PlayerDeathEvents.OnPlayerDied -= OnPlayerDied; }

    void OnPlayerDied(Transform player, Vector3 deathPoint)
    {
        var followScript = FindObjectOfType<FollowPlayer>();
        if (followScript != null)
            followScript.enabled = false;
        if (running) return;
        running = true;
        corpse = player;
        focusBone = FindFocusBone(player);
        corpseAnchor = (focusBone ? focusBone.position : player.position) + lookLocalOffset;

        StartCoroutine(Sequence());
    }

    Transform FindFocusBone(Transform root)
    {
        foreach (var name in corpseFocusBoneNames)
        {
            var t = root.GetComponentInChildren<Transform>(true);
        }
        // manual search for common names
        foreach (var n in corpseFocusBoneNames)
        {
            var trs = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in trs) if (t.name.ToLower().Contains(n.ToLower())) return t;
        }
        return null;
    }

    IEnumerator Sequence()
    {
        if (!mainCam) yield break;


        // Show Game Over menu immediately
        if (autoShowMenu && !debugHoldNoMenu)
        {
            BuildRestartMenu();
        }

        yield return new WaitForSecondsRealtime(1f); // Optional pause before camera pans

        Vector3 corpsePos = (focusBone ? focusBone.position : corpseAnchor);
        float duration = 10f;
        float elapsed = 0f;

        Vector3 startPos = corpsePos + Vector3.up * 5f;
        Vector3 endPos = corpsePos + Vector3.up * 15f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t); // Easing

            Vector3 currentPos = Vector3.Lerp(startPos, endPos, eased);
            mainCam.transform.position = currentPos;
            mainCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // Look straight down

            yield return null;
        }
    }


    void BuildRestartMenu()
    {
        var canvasGO = new GameObject("DeathMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);

        var bg = new GameObject("Panel", typeof(Image)); bg.transform.SetParent(canvasGO.transform, false);
        var bgImg = bg.GetComponent<Image>(); bgImg.color = new Color(0, 0, 0, 0.5f);
        var rBg = (RectTransform)bg.transform; rBg.anchorMin = Vector2.zero; rBg.anchorMax = Vector2.one; rBg.offsetMin = rBg.offsetMax = Vector2.zero;

        var title = new GameObject("Title", typeof(Text)); title.transform.SetParent(bg.transform, false);
        var tText = title.GetComponent<Text>(); tText.text = titleText; tText.fontSize = 64; tText.alignment = TextAnchor.MiddleCenter; tText.color = Color.white;
        if (fallbackFont) tText.font = fallbackFont;
        var rtTitle = (RectTransform)title.transform; rtTitle.anchorMin = rtTitle.anchorMax = new Vector2(0.5f, 0.65f); rtTitle.sizeDelta = new Vector2(800, 120);

        var btnGO = new GameObject("RestartButton", typeof(Image), typeof(Button)); btnGO.transform.SetParent(bg.transform, false);
        var btnImg = btnGO.GetComponent<Image>(); btnImg.color = new Color(1, 1, 1, 0.9f);
        var rtBtn = (RectTransform)btnGO.transform; rtBtn.anchorMin = rtBtn.anchorMax = new Vector2(0.5f, 0.4f); rtBtn.sizeDelta = new Vector2(320, 80);

        var btnTextGO = new GameObject("Text", typeof(Text)); btnTextGO.transform.SetParent(btnGO.transform, false);
        var bText = btnTextGO.GetComponent<Text>(); bText.text = restartButtonText; bText.fontSize = 36; bText.alignment = TextAnchor.MiddleCenter; bText.color = Color.black;
        if (fallbackFont) bText.font = fallbackFont;
        var rtBT = (RectTransform)btnTextGO.transform; rtBT.anchorMin = Vector2.zero; rtBT.anchorMax = Vector2.one; rtBT.offsetMin = rtBT.offsetMax = Vector2.zero;

        btnGO.GetComponent<Button>().onClick.AddListener(RestartNow);

        if (!FindObjectOfType<UnityEngine.EventSystems.EventSystem>())
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }

    void RestartNow()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
