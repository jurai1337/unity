using UnityEngine;

[ExecuteAlways]
public class FogCurtainFollower : MonoBehaviour
{
    [Header("References")]
    public Transform player;                 // player root
    public Transform laneRoot;               // something centered on the road (optional)
    public ParticleSystem fog;               // the fog particle system

    [Header("Level Geometry")]
    public float tileLength = 20f;           // same as your generator
    public int tilesVisibleAhead = 3;        // how many tiles you keep in front
    public float streetWidth = 12f;          // lane bundle width (curb to curb)
    public float buildingHeight = 18f;       // how tall to cover
    public float thickness = 6f;             // fog curtain depth (along Z)

    [Header("Placement")]
    public float groundY = 0f;               // your ground level
    public float extraZOffset = 0f;          // nudge forward/back if needed
    public float followSmooth = 12f;         // lerp speed

    [Header("Emission vs Speed (optional)")]
    public float baseRateOverTime = 40f;
    public float ratePerUnitSpeed = 2f;      // add particles as speed increases
    public float maxRate = 120f;

    Vector3 _vel;

    void Reset()
    {
        fog = GetComponent<ParticleSystem>();
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    void LateUpdate()
    {
        if (!player) return;

        // 1) Compute target Z at the spawn frontier
        //    (half a thickness before the first not-yet-spawned tile)
        float frontierZ = player.position.z + tilesVisibleAhead * tileLength - (thickness * 0.5f) + extraZOffset;

        // 2) Keep fog centered on road X (use laneRoot if you have a central transform; else player X)
        float centerX = laneRoot ? laneRoot.position.x : player.position.x;

        // 3) Target position for fog box center
        Vector3 targetPos = new Vector3(centerX, groundY + buildingHeight * 0.5f, frontierZ);

        // 4) Smooth follow to avoid jitter
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSmooth);

        // 5) Keep the particle shape sized to your street
        if (fog)
        {
            var sh = fog.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(streetWidth, buildingHeight, thickness);

            // 6) Optional: scale emission by player forward speed
            var main = fog.main;
            var em = fog.emission;

            // Try to get speed from a Movement component if you have it; else estimate by z-velocity
            float speed = Mathf.Abs((player.forward.z * Vector3.Dot(player.forward, Vector3.forward))) * 10f;
            // If you have a Movement.cs with currentSpeed, replace the line above with that field.

            float rate = Mathf.Min(maxRate, baseRateOverTime + ratePerUnitSpeed * speed);
            var rat = em.rateOverTime;
            rat.mode = ParticleSystemCurveMode.Constant;
            rat.constant = rate;
            em.rateOverTime = rat;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.7f, 0.9f, 1f, 0.25f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawCube(Vector3.zero, new Vector3(streetWidth, buildingHeight, thickness));
        Gizmos.color = new Color(0.7f, 0.9f, 1f, 0.6f);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(streetWidth, buildingHeight, thickness));
    }
#endif
}
