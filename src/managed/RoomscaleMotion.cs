using UnityEngine;

namespace GUVR
{
    // One physical sample per game frame. Only the displacement during Move belongs to the headset.
    sealed class RoomscaleMotion
    {
        internal struct Support
        {
            public int id;
            public Vector3 position;
            public Quaternion rotation;

            public bool Same(Support other)
            {
                if (id != other.id) return false;
                if (id == 0) return true;
                Quaternion q = Quaternion.Inverse(rotation) * other.rotation;
                return position == other.position && q.x * q.x + q.y * q.y + q.z * q.z < 1e-10f;
            }
        }

        internal struct Sample
        {
            public int frame, camera, motor;
            public float scale, dt, levelTime;
            public Vector3 head, body;
            public Quaternion room;
            public Support parent, floor;
        }

        Sample last;
        bool have, pending;
        float requested;
        public bool Active { get; private set; }

        public void Reset() { have = pending = Active = false; }

        static bool Finite(Vector3 v) { return v.sqrMagnitude < float.PositiveInfinity; }

        public bool Begin(Sample now, out Vector3 motion)
        {
            motion = Vector3.zero;
            if (have && now.frame == last.frame) return false;
            if (!(now.scale > 0 && now.scale < float.PositiveInfinity && now.dt > 0 && now.dt <= .1f &&
                now.levelTime >= 0 && now.levelTime < float.PositiveInfinity) || !Finite(now.head) || !Finite(now.body))
            {
                Reset();
                return false;
            }

            Sample before = last;
            bool continuous = have && !pending && now.frame == before.frame + 1 &&
                now.motor == before.motor && now.camera == before.camera && now.scale == before.scale &&
                now.levelTime >= before.levelTime && now.parent.Same(before.parent) && now.floor.Same(before.floor);
            last = now;
            have = true;
            pending = Active = false;
            if (!continuous) return false;

            // Discard tracking jumps and teleports. A walking stick or gravity can move the body between samples.
            Vector3 delta = now.head - before.head;
            if (delta.magnitude > Mathf.Min(.25f, .02f + now.dt * 5) ||
                (now.body - before.body).magnitude > now.scale * Mathf.Min(.5f, .12f + now.dt * 12)) return false;

            Active = true;
            delta.y = 0;
            if (delta.sqrMagnitude < 1e-10f) return false;
            motion = now.room * delta * now.scale;
            motion.y = 0;
            if (!Finite(motion)) { Reset(); return false; }
            requested = motion.magnitude;
            pending = true;
            return true;
        }

        // A slide along a wall may differ in direction as well as length. A step up belongs to the game.
        public Vector3 Finish(Vector3 after)
        {
            if (!pending) return Vector3.zero;
            pending = false;
            Vector3 taken = after - last.body;
            last.body = after;
            if (!Finite(taken) || Mathf.Abs(taken.y) > .6f * last.scale) { Reset(); return Vector3.zero; }
            taken.y = 0;
            // Collision callbacks can teleport the player during the sweep.
            if (taken.magnitude > requested + .005f * last.scale) { Reset(); return Vector3.zero; }
            return Quaternion.Inverse(last.room) * taken / last.scale;
        }
    }
}
