using UnityEngine;
using System.Linq;

public class ArrowGuide : MonoBehaviour
{
    [Header("Refs")]
    public Transform player;
    public Movement movement;
    public EndlessLevelGenerator generator;

    [Header("Behavior")]
    public float showWindow = 5f;      // show when within 5m of switch
    public float anchorBack = 1.5f;    // place arrow this far *before* the seam (world Z)
    public float hideAfterPassDelay = 0f; // 0 = instant hide at seam

    [Header("Visuals")]
    public SpriteRenderer sprite;
    public float groundY = 0f;         // or raycast if needed
    public LayerMask groundMask;

    [Header("Animation")]
    public bool animate = true;
    public float flickerHz = 6.0f;          // how fast opacity flickers
    public float flickerStrength = 0.25f;   // 0..1 extra alpha added at peaks
    public float pulseHz = 2.0f;            // scale “breathing”
    public float pulseStrength = 0.05f;     // 0.0–0.15 feels subtle
    public bool animateEmission = true;     // if your material supports emission
    public float emissionStrength = 0.6f;   // added on top of original emission
    MaterialPropertyBlock _mpb;
    Color _baseColor;
    float _baseEmission;        // if using emission
    Vector3 _baseScale;

    LaneWidthTrigger _lockedTrigger;
    bool _visible;

    void OnEnable()
    {
        LaneWidthTrigger.OnPlayerEntered += OnPlayerEnteredTrigger;
        Show(false);

        if (sprite)
        {
            _mpb = new MaterialPropertyBlock();
            sprite.GetPropertyBlock(_mpb);
            _baseColor = sprite.color;
            // try read emission (URP/HDRP/Lit or custom). If not present, we'll just skip.
            if (sprite.sharedMaterial && sprite.sharedMaterial.HasProperty("_EmissionColor"))
            {
                var e = sprite.sharedMaterial.GetColor("_EmissionColor");
                _baseEmission = Mathf.Max(e.maxColorComponent, 0f);
            }
            _baseScale = transform.localScale;
        }
    }


    void OnDisable()
    {
        LaneWidthTrigger.OnPlayerEntered -= OnPlayerEnteredTrigger;
    }

    void LateUpdate()
    {
        if (!player || !movement || !generator) { Show(false); return; }

        // maintain / acquire target trigger (nearest ahead)
        if (_lockedTrigger == null)
        {
            var pz = player.position.z;
            float bestDz = float.PositiveInfinity;

            for (int i = 0; i < LaneWidthTrigger.Active.Count; i++)
            {
                var t = LaneWidthTrigger.Active[i];
                if (!t) continue;
                float dz = t.transform.position.z - pz;
                if (dz <= 0f) continue;
                if (dz < bestDz) { bestDz = dz; _lockedTrigger = t; }
            }
            if (_lockedTrigger == null || bestDz > showWindow) { Show(false); return; }
        }

        // distance to current target
        float dzAhead = _lockedTrigger.transform.position.z - player.position.z;
        if (dzAhead <= 0f) { Show(false); _lockedTrigger = null; return; }   // already passed

        if (dzAhead > showWindow) { Show(false); return; }

        // compute desired arrow pose (STATIC Z near seam; only rotation updates)
        int lane = movement.CurrentLaneIndex;
        int lanes = movement.numberOfLanes;
        int half = lanes / 2;

        float currentWidth = generator.CurrentLaneWidth;                // expose getter
        float targetWidth = _lockedTrigger.targetWidth;

        float startX = (lane - half) * currentWidth;                    // where the lane is now
        float endX = (lane - half) * targetWidth;                     // where the lane will be

        float zArrow = _lockedTrigger.transform.position.z - anchorBack;
        float yArrow = groundY;

        if (groundMask.value != 0)
        {
            var origin = new Vector3(startX, yArrow + 5f, zArrow);
            if (Physics.Raycast(origin, Vector3.down, out var hit, 20f, groundMask, QueryTriggerInteraction.Ignore))
                yArrow = hit.point.y + 0.01f;
        }

        // point arrow from current lane X toward where this lane lands at the switch
        Vector3 pos = new Vector3(startX, yArrow, zArrow);
        Vector3 toEnd = new Vector3(endX - startX, 0f, anchorBack);     // (dx, 0, forward distance)
        float yawDeg = Mathf.Atan2(toEnd.x, toEnd.z) * Mathf.Rad2Deg;

        transform.position = pos;
        transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        Show(true);
        TickAnim();
    }
    void TickAnim()
    {
        if (!animate || !_visible || sprite == null) return;

        float t = Time.time;
        // Soft, non-uniform flicker: sine + a little hash noise
        float sFlick = 0.5f * (1f + Mathf.Sin(t * Mathf.PI * 2f * flickerHz));
        float n = Hash11(t * 0.37f); // 0..1 tiny variation
        float alphaBoost = flickerStrength * (0.75f * sFlick + 0.25f * n);

        // Apply alpha/emission via MPB (no material instancing)
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        sprite.GetPropertyBlock(_mpb);

        var col = _baseColor;
        col.a = Mathf.Clamp01(_baseColor.a * (1f + alphaBoost));
        _mpb.SetColor("_Color", col);

        if (animateEmission && sprite.sharedMaterial && sprite.sharedMaterial.HasProperty("_EmissionColor"))
        {
            // emissive pulse tied to the same flicker
            float e = _baseEmission + emissionStrength * (0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * (flickerHz * 0.5f)));
            var ec = new Color(e, e, e, 1f);
            _mpb.SetColor("_EmissionColor", ec);
        }

        sprite.SetPropertyBlock(_mpb);

        // Scale pulse (doesn't change the anchor position)
        if (pulseStrength > 0f)
        {
            float s = 1f + pulseStrength * Mathf.Sin(t * 2f * Mathf.PI * pulseHz);
            transform.localScale = _baseScale * s;
        }
    }

    static float Hash11(float x)
    {
        // tiny, fast, deterministic noise 0..1
        return Mathf.Repeat(Mathf.Sin(x * 127.1f) * 43758.5453f, 1f);
    }

    void OnPlayerEnteredTrigger(LaneWidthTrigger t)
    {
        if (_lockedTrigger == t)
        {
            if (hideAfterPassDelay <= 0f) { Show(false); }
            else Invoke(nameof(HideNow), hideAfterPassDelay);
            _lockedTrigger = null;
        }
    }

    void HideNow() => Show(false);

    void Show(bool v)
    {
        if (_visible == v) return;
        _visible = v;
        if (sprite) sprite.enabled = v;
        else
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr) sr.enabled = v;
        }

        if (!v && sprite)
        {
            // reset visuals when hiding so next show is clean
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            sprite.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", _baseColor);
            if (animateEmission && sprite.sharedMaterial && sprite.sharedMaterial.HasProperty("_EmissionColor"))
                _mpb.SetColor("_EmissionColor", new Color(_baseEmission, _baseEmission, _baseEmission, 1f));
            sprite.SetPropertyBlock(_mpb);
            transform.localScale = _baseScale;
        }
        // keep transform static when hidden
    }
}
