using UnityEngine;

public static class BallisticSolver
{
    // Low-arc closed-form. Returns a unit direction; false if unsolvable.
    public static bool TrySolveLow(Vector3 origin, Vector3 target, float muzzleVel, float gravity, out Vector3 dir)
    {
        dir = Vector3.forward;
        Vector3 to = target - origin;
        Vector3 toXZ = new Vector3(to.x, 0f, to.z);
        float x = toXZ.magnitude;
        float y = to.y;

        float v2 = muzzleVel * muzzleVel;
        float under = v2 * v2 - gravity * (gravity * x * x + 2f * y * v2);
        if (under <= 0f || x < 0.05f) return false;

        float root = Mathf.Sqrt(under);
        float angleLow = Mathf.Atan2(v2 - root, gravity * x);
        Vector3 flatDir = toXZ.sqrMagnitude > 1e-4f ? toXZ.normalized : Vector3.forward;
        Vector3 axis = Vector3.Cross(flatDir, Vector3.up);
        dir = (Quaternion.AngleAxis(angleLow * Mathf.Rad2Deg, axis) * flatDir).normalized;
        return true;
    }
}
