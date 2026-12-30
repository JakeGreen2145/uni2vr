using System;
using UnityEngine;

namespace GUVR
{
    public partial class Rig
    {
        readonly RoomscaleMotion roomscale = new RoomscaleMotion();
        bool roomscaleFailed;

        // A spectator camera can follow a network player. There is no general ownership API for these motors.
        Type[] networkTypes;
        bool NetworkedCamera()
        {
            if (networkTypes == null) networkTypes = new Type[] {
                Ty.Find("UnityEngine.Networking.NetworkIdentity"), Ty.Find("Mirror.NetworkIdentity"),
                Ty.Find("Unity.Netcode.NetworkObject"), Ty.Find("FishNet.Object.NetworkObject"),
                Ty.Find("Photon.Pun.PhotonView"), Ty.Find("PhotonView"), Ty.Find("Fusion.NetworkObject")
            };
            foreach (Type type in networkTypes)
                if (type != null && Ty.Is(typeof(Component), type) && Plain.Above(main, type) != null) return true;
            return false;
        }

        // Person() may also recognize a nearby figure, a seated body or a third-person camera.
        // For movement require agreement with the live hierarchy and one unambiguous player.
        CharacterController LocalMotor()
        {
            if (main == null || main != Camera.main || !main.enabled || main.orthographic ||
                !main.gameObject.activeInHierarchy || !ctl.firstPerson || bodyOn || Tilted || Cabin.On) return null;
            CharacterController[] motors = main.GetComponentsInParent<CharacterController>();
            if (motors.Length != 1) return null;
            CharacterController motor = motors[0];
            if (motor == null || motor != who || !motor.enabled || !motor.gameObject.activeInHierarchy ||
                motor.transform != bodyRoot || main.transform == bodyRoot || !Near(motor.bounds, main.transform.position) ||
                !motor.detectCollisions || motor.isTrigger) return null;
            GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
            return players.Length == 1 && players[0] == motor.gameObject && !NetworkedCamera() ? motor : null;
        }

        static RoomscaleMotion.Support Support(Transform t)
        {
            if (t == null) return new RoomscaleMotion.Support();
            return new RoomscaleMotion.Support { id = t.GetInstanceID(), position = t.position, rotation = t.rotation };
        }

        // Track the floor as well as the parent. Lifts can carry an unparented player.
        static Transform Floor(CharacterController motor, float scale)
        {
            Bounds b = motor.bounds;
            float distance = b.extents.y + .15f * scale;
            Transform floor = null;
            foreach (RaycastHit hit in Physics.RaycastAll(b.center, Vector3.down, distance, -5))
            {
                Collider c = hit.collider;
                if (c == null || c.isTrigger || c.transform.IsChildOf(motor.transform) || hit.distance >= distance) continue;
                distance = hit.distance;
                floor = c.transform;
            }
            return floor;
        }

        void WalkRoom(int ms, int slot)
        {
            if (roomscaleFailed || !Cfg.B("Roomscale", false) || Cfg.B("StereoPortal", false) || ms < 0 || !haveCenter || centerAt > 0 ||
                ctl.menu.open || ctl.menu.frame == Time.frameCount || ctl.mode == Controls.Mode.Menu ||
                UiProbe.menu || Time.timeScale <= 0 || !ctl.hasView || (!lockHorizon && ctl.mode != Controls.Mode.Aim))
            {
                roomscale.Reset();
                return;
            }

            // Keep optional Unity calls behind the exception boundary even when Mono resolves them at JIT time.
            try { MoveInRoom(ms, slot); }
            catch (Exception e)
            {
                roomscale.Reset();
                roomscaleFailed = true;
                Log("Physical roomscale unavailable, keeping normal leaning: " + e.Message);
            }
        }

        void MoveInRoom(int ms, int slot)
        {
            if (Native.guvr_room_tracking(slot) == 0) { roomscale.Reset(); return; }
            CharacterController motor = LocalMotor();
            if (motor == null) { roomscale.Reset(); return; }
            Transform floor = Floor(motor, worldScale);
            if (floor == null) { roomscale.Reset(); return; }

            Transform body = motor.transform;
            RoomscaleMotion.Sample sample = new RoomscaleMotion.Sample {
                frame = Time.frameCount, camera = main.GetInstanceID(), motor = motor.GetInstanceID(),
                dt = Time.unscaledDeltaTime, scale = worldScale, levelTime = UnityEngine.Time.timeSinceLevelLoad,
                head = Head(), body = body.position, parent = Support(body.parent), floor = Support(floor),
                room = Quaternion.Euler(0, Yaw(Anchor(world[ms])) - centerYaw, 0)
            };
            Vector3 motion;
            if (!roomscale.Begin(sample, out motion)) return;
            motor.Move(motion);
            Vector3 after = body.position;
            Vector3 accepted = roomscale.Finish(after);
            if (!roomscale.Active || motor == null || !motor.enabled || main == null || !main.transform.IsChildOf(body))
            {
                roomscale.Reset();
                return;
            }

            // Collect already sampled the game cameras. Move their cached anchors now, before either eye,
            // keeping local restoration poses and the existing lean and wall correction intact.
            Vector3 moved = after - sample.body;
            if (moved == Vector3.zero) return;
            for (int i = 0; i < world.Count; i++)
            {
                Shot shot = world[i];
                if (shot.cam == null || !shot.cam.transform.IsChildOf(body)) continue;
                shot.real += moved;
                shot.pos += moved;
                world[i] = shot;
            }
            center += accepted;  // The panel anchored in the physical room stays at uiCenter.
            // The game camera filters should see only the game's part of the next step.
            paceA += moved; paceB += moved; paceLast += moved;
            shRaw += moved; shPos += moved;
            bobAt += moved; swayAt += moved;
        }
    }
}
