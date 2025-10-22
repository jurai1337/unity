using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BoostUIController : MonoBehaviour
{
    [Header("References")]
    public Movement movement;            // drag your Movement here (or it will Find)
    public Image fillBar;                // Image (Filled)
    public Image ringGlow;               // optional outer ring that we pulse (can be null)
    public TextMeshProUGUI labelText;    // e.g., "BOOST", "READY", "ACTIVE"
    public TextMeshProUGUI hintText;     // e.g., "Press B"
    public TextMeshProUGUI timeText;     // countdown "1.3s" while active

    [Header("Colors")]
    public Color chargingColor = new Color(0.25f, 0.75f, 1f); // blue
    public Color readyColor = new Color(1f, 0.85f, 0.2f);  // yellow
    public Color activeColor = new Color(1f, 0.35f, 0.2f);  // orange/red

    [Header("Pulse")]
    public float readyPulseSpeed = 3.0f;
    public float endBlinkHz = 7.0f;   // blink near end
    public float endBlinkFromSec = 0.35f;  // start blinking when <= this

    float _visFill; // smoothed

    void Awake()
    {
        if (!movement) movement = FindObjectOfType<Movement>();
        if (fillBar) fillBar.type = Image.Type.Filled;
        if (fillBar) fillBar.fillMethod = Image.FillMethod.Radial360; // works for a ring; set to Horizontal if bar
    }

    void Update()
    {
        if (!movement || !fillBar) return;

        // detect state change to avoid ugly cross-lerp
        bool nowActive = movement.IsBoosted();
        if (nowActive != _wasActive)
        {
            _visFill = nowActive ? 1f : movement.BoostCharge01; // snap to start of each state
            if (labelText) labelText.text = nowActive ? "ACTIVE" : (movement.BoostReady ? "READY" : "BOOST");
        }
        _wasActive = nowActive;

        float targetFill;
        Color targetCol;

        if (nowActive)
        {
            // COUNTDOWN MODE: ring drains from full to empty, in reverse direction
            if (timeText) timeText.text = ""; // no numbers
            if (hintText) hintText.text = "";

            fillBar.fillMethod = Image.FillMethod.Radial360;
            fillBar.fillClockwise = false;     //  reverse direction while active
                                               // optionally choose where the drain starts:
                                               // fillBar.fillOrigin = 2; // 0=Right,1=Top,2=Left,3=Bottom (UI uses 0..3)

            targetFill = movement.BoostTimeFrac01; // 1 to 0 countdown
            targetCol = activeColor;

            // near-the-end blink/pulse
            if (ringGlow && movement.BoostSecondsRemaining <= endBlinkFromSec)
            {
                float k = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * endBlinkHz) * 0.5f + 0.5f);
                ringGlow.color = Color.Lerp(activeColor * 0.2f, activeColor, k);
                ringGlow.enabled = true;
            }
            else if (ringGlow)
            {
                ringGlow.enabled = true;
                ringGlow.color = activeColor * 0.35f;
            }
        }
        else
        {
            // CHARGE MODE: ring fills up normally and pulses when ready
            fillBar.fillMethod = Image.FillMethod.Radial360;
            fillBar.fillClockwise = true;      //  normal direction while charging
                                               // fillBar.fillOrigin = 1;         // e.g., start from top in charge state (optional)

            targetFill = movement.BoostCharge01;                      // 0 to 1
            targetCol = movement.BoostReady ? readyColor : chargingColor;

            if (labelText) labelText.text = movement.BoostReady ? "READY" : "BOOST";
            if (hintText) hintText.text = movement.BoostReady ? $"{movement.BoostKey}" : "";

            if (ringGlow)
            {
                if (movement.BoostReady)
                {
                    float p = (Mathf.Sin(Time.unscaledTime * readyPulseSpeed) * 0.5f + 0.5f);
                    ringGlow.enabled = true;
                    ringGlow.color = Color.Lerp(readyColor * 0.25f, readyColor, p);
                }
                else
                {
                    ringGlow.enabled = true;
                    ringGlow.color = chargingColor * 0.25f;
                }
            }

            if (timeText) timeText.text = "";
        }

        // smooth towards the target fill
        _visFill = Mathf.Lerp(_visFill, targetFill, Time.unscaledDeltaTime * 10f);
        fillBar.fillAmount = _visFill;
        fillBar.color = targetCol;
    }
    bool _wasActive = false;

}
