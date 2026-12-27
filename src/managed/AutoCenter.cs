// Whoever slowly slides about on the chair or turns away from where VR began is brought back to the middle without noticing.
// Place and height drift back only while the game moves the view anyway, a few centimetres a second. Counts is where the head is on average, so leaning and peeking stay as they are.
// The direction is put right without any visible change where the view is ours (first person); elsewhere it hides in turns of the camera, as 15 % of them.
using UnityEngine;
namespace GUVR
{
    public class AutoCenter
    {
        const float Near = .08f, Low = .1f, Aside = 20;   // m, m, degrees: less than that is left alone
        public Vector3 move; public float turn; Vector3 avg; float avgYaw, swing, lastYaw; Vector3 lastHead; bool any, shift, lift, round;
        public void Reset() { any = shift = lift = round = false; }
        // moving: the game moves the view by itself. free: turning is invisible. turned: degrees the game turned the camera in this frame
        public bool Step(Vector3 head, float yaw, Vector3 center, float centerYaw, bool moving, bool free, float turned, float dt)
        {
            move = Vector3.zero; turn = 0; dt = Mathf.Clamp(dt, 0, .1f); if (!any) { any = true; avg = lastHead = head; avgYaw = lastYaw = yaw; swing = 99; return false; }
            float now = (head - lastHead).magnitude / Mathf.Max(dt, .001f) * 100 + Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw)) / Mathf.Max(dt, .001f); lastHead = head; lastYaw = yaw; swing += (now - swing) * (1 - Mathf.Exp(-dt * 4));
            float k = 1 - Mathf.Exp(-dt / 3); /* the average looks back about three seconds */ avg.x += (head.x - avg.x) * k; avg.z += (head.z - avg.z) * k; avg.y += (head.y - avg.y) * k; avgYaw += Mathf.DeltaAngle(avgYaw, yaw) * k;
            Vector3 d = avg - center; float up = d.y, side = Mathf.Sqrt(d.x * d.x + d.z * d.z), a = Mathf.DeltaAngle(centerYaw, avgYaw);
            // once begun it goes on until the average has arrived at the head, or it would stop halfway
            Vector3 late = head - avg; shift = side > (shift ? .015f : Near) || shift && late.x * late.x + late.z * late.z > .0006f; lift = Mathf.Abs(up) > (lift ? .015f : Low) || lift && Mathf.Abs(late.y) > .03f; round = Mathf.Abs(a) > (round ? 2 : Aside) || round && Mathf.Abs(Mathf.DeltaAngle(avgYaw, yaw)) > 4;
            if (moving && shift && side > 1e-4f) { float s = Mathf.Min(side, Speed(side) * dt) / side; move.x = d.x * s; move.z = d.z * s; }
            if (moving && lift) move.y = Mathf.Sign(up) * Mathf.Min(Mathf.Abs(up), Speed(Mathf.Abs(up)) * dt);
            if (round) { float most = free ? 10 * dt : Mathf.Abs(turned) < 25 ? Mathf.Abs(turned) * .15f : 0; turn = Mathf.Clamp(a, -most, most); }
            return move != Vector3.zero || turn != 0;
        }
        static float Speed(float off) { return Mathf.Min(.08f, .03f + .1f * off); }
        // The first picture of a new scene: everything may be put right at once, unless the player is just looking around.
        public bool Off(Vector3 head, float yaw, Vector3 center, float centerYaw) { Vector3 d = head - center; return any && swing < 40 && (d.x * d.x + d.z * d.z > Near * Near || Mathf.Abs(d.y) > Low || Mathf.Abs(Mathf.DeltaAngle(centerYaw, yaw)) > Aside); }
    }
}
