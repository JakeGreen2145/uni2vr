// Third person games through the eyes of the character: finds the player's body and its head bone, puts the camera there and hides the head while the eyes are drawn.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GUVR
{
    static class Body
    {
        static Transform root, head, model; static bool sure; static Vector3 local, headScale; static bool smooth, hidden; static float next, size = 1.7f; static string told = "";
        // Who the player is must not change because somebody else walks into the picture. It is proven by the stick: whoever walks when it is pushed is the one. After that only a new scene can change it.
        static bool proven; static readonly List<int> others = new List<int>(); static string known = ""; static Vector3 watchAt, watchCam; static float watched, gone = -1; static int stood; static float stuckAt;
        public static Transform Root { get { return root; } } public static Vector3 HeadAt { get { return turnedOn ? srcHead : head != null ? head.position : Vector3.zero; } } public static Vector3 At { get { return turnedOn ? srcRoot : root != null ? root.position : Vector3.zero; } }
        public static void Forget() { Show(); head = root = model = null; proven = sure = smooth = false; others.Clear(); known = ""; next = 0; gone = -1; told = ""; }
        public static void Watch(bool walking, Vector3 cam, float dt)
        {
            if (root == null || !root.gameObject.activeInHierarchy) return; if (!walking || Time.timeScale == 0) { watched = 0; return; } if (watched == 0) { watchAt = At; watchCam = cam; } watched += dt; if (watched < 1.2f) return; watched = 0; if (Flatly(At - watchAt) < size * .02f && Flatly(cam - watchCam) < size * .02f && Time.unscaledTime > stuckAt) { stuckAt = Time.unscaledTime + 20; Native.guvr_log("own eyes: " + root.name + " does not move although the stick is pushed, body " + (Cfg.B("HideBody", false) ? "hidden" : "shown") + (proven ? ", walked before" : "")); }
            float own = Flatly(At - watchAt), view = Flatly(cam - watchCam), near = size * .35f; if (proven && own > near * .2f) { stood = 0; return; } if (own > near && own < size * 25) { proven = true; stood = 0; known = root.name; Native.guvr_log("own eyes: " + root.name + " walks with the stick, that is the player"); }
            else if (view > near * 2 && own < near * .2f && /* a camera that only swings round the figure is no walking */ Mathf.Abs(Flatly(cam - At) - Flatly(watchCam - watchAt)) > near) { if (proven && ++stood < 3) return; /* somebody in a film may walk just while the stick is pushed (a bug in the opening of Sable) */ stood = 0; proven = false; known = ""; others.Add(root.GetInstanceID()); Native.guvr_log("own eyes: " + root.name + " stands still while the player walks, somebody else"); Show(); head = root = model = null; sure = smooth = false; next = 0; }
        }
        // A plane, a car, a ship: it keeps moving although nobody touches the stick, and it never stands still like somebody on foot. Its stick must reach the game as it is, and the view goes along with it.
        public static bool Riding; static Transform rideRoot; static Vector3 rideAt; static float rideT; static int rideGo, rideStill; static bool rested;
        public static void Ride(bool idle, float dt)
        {
            if (root != rideRoot) { rideRoot = root; Riding = rested = false; rideGo = rideStill = 0; rideT = 0; } if (root == null || !sure || !root.gameObject.activeInHierarchy || Time.timeScale == 0 || !idle) { rideT = 0; return; }
            if (rideT == 0) rideAt = root.position; rideT += dt; if (rideT < .5f) return; float v = Flatly(root.position - rideAt) / rideT / Mathf.Max(size, .5f); rideT = 0; if (v > 200) return;
            if (v > 1.5f) { rideGo++; rideStill = 0; } else if (v < .15f && ++rideStill >= 2) { if (Riding) Native.guvr_log("own eyes: on foot again"); rested = true; Riding = false; rideGo = 0; }
            if (!Riding && rideGo >= (rested ? 10 : 3)) { Riding = true; Native.guvr_log("own eyes: " + root.name + " moves by itself, a vehicle. The sticks go to the game as they are"); }
        }
        static float Flatly(Vector3 v) { v.y = 0; return v.magnitude; }
        public static bool On { get { return Cfg.B("BodyView", false); } }

        public static bool Marked(Transform t) { for (; t != null; t = t.parent) { string n = t.name.ToLowerInvariant(); if (Bare.Tag(t.gameObject) == "Player" || n.Contains("player") || n.Contains("hero") || n.Contains("protagonist")) return true; } return false; }
        static int Depth(Transform t) { int d = 0; for (; t != null; t = t.parent) d++; return d; }
        static Transform HeadOf(SkinnedMeshRenderer r, Animator a)
        {
            if (a != null && a.isHuman) { Transform h = a.GetBoneTransform(HumanBodyBones.Head); if (h != null) return h; }
            Transform best = null; foreach (Transform b in r.bones) { if (b == null) continue; string n = b.name.ToLowerInvariant(); if (!n.Contains("head") || n.Contains("headlight") || n.Contains("forehead") || n.Contains("end") || n.Contains("nub")) continue; if (best == null || Depth(b) < Depth(best)) best = b; } return best;
        }
        // No bone is called head (robots, creatures): what carries both eyes is the head, else the last bone of the neck.
        static readonly string[] limbs = { "hand", "arm", "elbow", "shoulder", "finger", "thumb", "leg", "knee", "foot", "spine", "hip", "pelvis", "wheel" };
        static Transform HeadByEyes(SkinnedMeshRenderer r)
        {
            Transform eye = null, both = null, neck = null; foreach (Transform b in r.bones)
            {
                if (b == null) continue; string n = b.name.ToLowerInvariant(); if (n.Contains("neck") && !n.Contains("necklace") && !n.Contains("end") && !n.Contains("nub") && (neck == null || Depth(b) > Depth(neck))) neck = b;
                if (!n.Contains("eye") || n.Contains("brow") || n.Contains("lid") || n.Contains("lash")) continue; if (eye == null) { eye = b; continue; } if (b.IsChildOf(eye) || both != null && b.IsChildOf(both)) continue; Transform t = both ?? eye.parent; while (t != null && !b.IsChildOf(t)) t = t.parent; both = t;
            }
            Transform h = both != null ? both : eye != null ? eye.parent : null; if (h == null) return neck; if (neck != null && neck != h && neck.IsChildOf(h)) return neck;   // eyes that hang on the body do not make the body a head
            foreach (Transform b in r.bones) { if (b == null || !b.IsChildOf(h)) continue; string n = b.name.ToLowerInvariant(); foreach (string k in limbs) if (n.Contains(k)) return neck; } return h;
        }
        // The figure the game's camera is fixed to: an object that moves by physics, with a camera and a drawn figure below it. Nobody else can be the player.
        static Transform carrier, carrierOf; static float carrierAt; static bool saidCarrier;
        static Transform Carrier()
        {
            Transform cam = Rig.I == null || Rig.I.Main == null ? null : Rig.I.Main.transform; if (cam == null || !Fixes.On(Fix.BodyOfCamera)) return null; if (cam.parent == carrierOf && Time.unscaledTime < carrierAt && (carrier == null || cam.IsChildOf(carrier))) return carrier;
            carrierOf = cam.parent; carrierAt = Time.unscaledTime + 5; carrier = null;
            for (Transform t = cam.parent; t != null && carrier == null; t = t.parent)
            {
                if (t.GetComponent<CharacterController>() == null && t.GetComponent<Rigidbody>() == null) continue;
                foreach (SkinnedMeshRenderer r in t.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r != null && (r.enabled || off.Contains(r)) && !r.transform.IsChildOf(cam) && (HeadOf(r, r.GetComponentInParent<Animator>()) ?? (Fixes.On(Fix.HeadlessBones) ? HeadByEyes(r) : null)) != null) { carrier = t; break; }
            }
            return carrier;
        }
        static void Find(Vector3 cam, Quaternion rot)
        {
            Transform bestRoot = null, bestHead = null, bestModel = null; bool bestSure = false; float best = 0; SkinnedMeshRenderer skin = null;
            Transform holds = Carrier(); foreach (SkinnedMeshRenderer r in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>())
            {
                if (!r.enabled && !off.Contains(r) /* hidden by us just now */) continue; bool held = holds != null && r.transform.IsChildOf(holds); Animator a = r.GetComponentInParent<Animator>(); Transform h = HeadOf(r, a); if (h == null && Fixes.On(Fix.HeadlessBones) && (held || Marked(r.transform))) h = HeadByEyes(r); if (h == null) continue;
                float d = Vector3.Distance(h.position, cam), side = Vector3.Angle(rot * Vector3.forward, h.position - cam); CharacterController c = r.GetComponentInParent<CharacterController>(); Rigidbody b = r.GetComponentInParent<Rigidbody>();
                float score = 60 - d * 2 - side + (Marked(r.transform) ? 80 : 0) + (c != null ? 30 : b != null ? 15 : 0) + (h == head ? 60 : 0) + (held ? 400 : 0); if (d > 40 || score <= best) continue; Transform top = c != null ? c.transform : b != null ? b.transform : a != null ? a.transform : r.transform.parent != null ? r.transform.parent : r.transform; if (!held && others.Contains(top.GetInstanceID())) continue; if (known != "" && top.name == known) { score += 200; if (score <= best) continue; }
                best = score; bestHead = h; bestModel = a != null ? a.transform : null; bestSure = c != null || Marked(r.transform); bestRoot = c != null ? c.transform : b != null ? b.transform : a != null ? a.transform : r.transform.parent != null ? r.transform.parent : r.transform; skin = r;
            }
            if (bestHead == null) others.Clear();   // nobody left: ask everybody again
            if (bestHead != head) { Show(); smooth = false; if (skin != null) { Vector3 e = skin.bounds.size; size = Mathf.Clamp(Mathf.Max(e.x, Mathf.Max(e.y, e.z)), .3f, 12f); } }
            head = bestHead; root = bestRoot; model = bestModel != null && root != null && bestModel.IsChildOf(root) ? bestModel : root; sure = bestSure; if (head != lastHead) { lastHead = head; refused = 0; } string s = head == null ? "no character with a head found" : "character: " + root.name + ", head " + head.name + ", size " + size.Txt("F1"); if (s != told) { told = s; Native.guvr_log("own eyes: " + s); }
        }
        static Quaternion Flat(Quaternion q) { return Quaternion.Euler(0, Rig.Yaw(q), 0); }

        // now and then is enough while the known figure is still there
        public static void Search(Vector3 cam, Quaternion rot) { bool exists = head != null && root != null, there = exists && head.gameObject.activeInHierarchy; if (there) gone = -1; else if (exists && gone < 0) gone = Time.unscaledTime;
            Transform holds = Carrier(); if (exists && holds != null && root != holds && !root.IsChildOf(holds) && !holds.IsChildOf(root)) { if (!saidCarrier) { saidCarrier = true; Fixes.May(Fix.BodyOfCamera, "the camera hangs on " + holds.name + ", that is the player and not " + root.name); } proven = false; known = ""; next = 0; }
            if (exists && proven && (there || Time.unscaledTime - gone < 8)) return; /* switched off for a moment, in a vehicle or a film */ if (there && Time.unscaledTime < next) return; next = Time.unscaledTime + 10; Transform was = root; Find(cam, rot); if (root != was) proven = false; }
        public static bool Figure { get { return sure && head != null && root != null && head.gameObject.activeInHierarchy; } }
        // Standing still, the figure turns to where the player turned with body or stick. True when it looks there. Games that turn it back every frame are left alone.
        static Transform lastHead; static int refused; static float before, wanted; static bool turned;
        public static bool Face(Camera cam, float yaw, float dt)
        {
            if (!Figure || turnedOn /* already drawn that way */ || refused > 25 || cam == null || cam.transform.IsChildOf(root)) return true; float now = Rig.Yaw(model.rotation); if (turned && Mathf.Abs(Mathf.DeltaAngle(wanted, before)) > 1 && Mathf.Abs(Mathf.DeltaAngle(now, before)) < Mathf.Abs(Mathf.DeltaAngle(now, wanted))) { if (++refused == 26) Native.guvr_log("the game turns the figure back, left alone"); } turned = false;
            float d = Mathf.DeltaAngle(now, yaw); if (Mathf.Abs(d) < 3) return true; float step = Mathf.Clamp(d, -420 * dt, 420 * dt); root.Rotate(0, step, 0, Space.World); Rigidbody b = root.GetComponent<Rigidbody>(); if (b != null) b.rotation = root.rotation; before = now; wanted = now + step; turned = true; return false;
        }

        // Front: where the player looks when the head is straight, in the game world. Under: how far the player's neck is from where it was at the last centring. The headset sits well in front of the axis
        // a person turns about, so without it the body would be at another distance for every direction.
        public static float Front; public static Vector3 Under; static float Ahead { get { return Cfg.F("BodyForward", .05f) * size / 1.75f; } } static bool Turns { get { return !Riding && Fixes.On(Fix.BodyFollowsView); } }
        // The animated head nods and sways with every step. Only its slow movement is followed, the position comes from the body.
        public static bool Eye(Vector3 cam, Quaternion rot, float dt, out Vector3 eye)
        {
            eye = cam; if (head == null || root == null || model == null || !head.gameObject.activeInHierarchy) return false;
            Quaternion y = Flat(turnedOn ? turnRot : model.rotation), o = Turns ? Quaternion.Euler(0, Front, 0) : y; /* the way the figure faces must not move the eyes */ Vector3 at = At, want = Quaternion.Inverse(y) * (HeadAt - at); if (!smooth || (want - local).magnitude > size * .6f) { local = want; smooth = true; } else local = Vector3.Lerp(local, want, 1 - Mathf.Exp(-dt * 4));
            eye = at + o * (local + new Vector3(0, Cfg.F("BodyUp", .08f) * size / 1.75f, Ahead)); return true;
        }
        // Skinned meshes are computed between the last script and the rendering, so the head has to shrink before that.
        // Option: the player's own figure is not drawn at all. What hangs on the camera (arms and weapon of a first person game) stays.
        static readonly List<Renderer> skins = new List<Renderer>(), off = new List<Renderer>(); static Transform skinsOf; static float skinsAt; static bool saidGone;
        static void Vanish()
        {
            if (gone_ || Rig.I == null || !Cfg.B("HideBody", false)) return; Transform of = Rig.I.FirstPerson ? Rig.I.PlayerBody : model, cam = Rig.I.Main == null ? null : Rig.I.Main.transform; if (of == null) return;
            Lively.Figure(of); if (of != skinsOf || Time.unscaledTime > skinsAt) { skinsOf = of; skinsAt = Time.unscaledTime + 2; skins.Clear(); foreach (Renderer r in of.GetComponentsInChildren<Renderer>()) if (r != null && (cam == null || !r.transform.IsChildOf(cam))) skins.Add(r); if (!saidGone && skins.Count > 0) { saidGone = true; Native.guvr_log("player body hidden: " + of.name + ", " + skins.Count + " parts"); } }
            gone_ = true; foreach (Renderer r in skins) if (r != null && r.enabled && !Lively.Undress(r)) { r.enabled = false; off.Add(r); }
        }
        public static void Hurry() { skinsAt = 0; Fur.Hurry(); }
        static bool gone_; static float seenAt; static void Appear()
        {
            if (!gone_) return; gone_ = false; Lively.DressAll(); if (Time.unscaledTime > seenAt) { seenAt = Time.unscaledTime + 30; int n = 0, all = 0; foreach (Renderer r in skins) if (r != null && (r.enabled || off.Contains(r))) { all++; if (Bare.Visible(r)) n++; } Native.guvr_log("hidden body: " + n + " of " + all + " parts still count as seen, " + off.Count + " switched off"); }
            foreach (Renderer r in off) if (r != null) r.enabled = true; off.Clear(); }
        public static void Hide() { Cabin.Shift(); FurRest(); if (On && Rig.I != null && Rig.I.InBody) Lively.Figure(root); Turn(); Vanish(); if (!On || hidden || head == null || Rig.I == null || !Rig.I.InBody || !Fixes.On(Fix.HideHead)) return; headScale = head.localScale; head.localScale = Vector3.one * .0001f; hidden = true; HideParts(); }
        // Eyes, glasses, a hat: objects of their own on the head bone. Some games set their size or place again after us, so they are not drawn either. What hangs on the camera stays.
        static readonly List<Renderer> onHead = new List<Renderer>(); static Transform onHeadOf; static float onHeadAt; static bool partsOff;
        static void HideParts()
        {
            if (gone_ /* the whole body is hidden already */ || !Fixes.On(Fix.HeadParts)) return;
            if (head != onHeadOf || Time.unscaledTime > onHeadAt)
            {
                Transform cam = Rig.I.Main == null ? null : Rig.I.Main.transform; bool fresh = head != onHeadOf; onHeadOf = head; onHeadAt = Time.unscaledTime + 2; onHead.Clear(); string s = "";
                foreach (MeshRenderer r in head.GetComponentsInChildren<MeshRenderer>()) if (r != null && (cam == null || !r.transform.IsChildOf(cam))) { onHead.Add(r); if (onHead.Count < 6) s += (s == "" ? "" : ", ") + r.name; } if (fresh && s != "") Fixes.May(Fix.HeadParts, onHead.Count + " objects on " + head.name + " of " + root.name + ": " + s);
            }
            foreach (Renderer r in onHead) if (r != null && r.enabled && !Lively.Undress(r)) { r.enabled = false; off.Add(r); } partsOff = true;
        }
        // Fur that a script draws goes with the body, and with the head when the body stays
        static void FurRest()
        {
            Rig r = Rig.I; if (r == null) return; bool all = Cfg.B("HideBody", false), eyes = On && r.InBody; if (!all && !eyes) { Fur.Wake(); return; } Transform of = r.FirstPerson ? r.PlayerBody : model; if (of == null) return;
            foreach (Renderer x in Fur.Rest(of, head, all)) if (x != null && x.enabled && !all && !Lively.Undress(x)) { x.enabled = false; off.Add(x); } if (!all) partsOff = true;
        }
        public static void Show() { Unturn(); Cabin.Back(); Appear(); if (partsOff) { partsOff = false; Lively.DressAll(); foreach (Renderer r in off) if (r != null) r.enabled = true; off.Clear(); } if (!hidden) return; hidden = false; if (head != null) head.localScale = headScale; }
        // Through the eyes of the figure the body hangs below the player's eyes: while the eyes are drawn it is turned to where the player looks, its neck always under them. Many games keep
        // the figure facing their own way (or turn it back), and looking down the body would stand crosswise. The game never sees the turn: right after the eyes it is back.
        static bool turnedOn; static Vector3 turnPos; static Quaternion turnRot; static Transform turnT; static Vector3 srcRoot, srcHead;
        static void Turn()
        {
            if (turnedOn || !smooth || !On || !Turns || Time.timeScale == 0 || model == null || head == null || Rig.I == null || !Rig.I.InBody) return; float look = Rig.I.LookYaw, d = Mathf.DeltaAngle(Rig.Yaw(model.rotation), look);
            turnT = model; turnPos = model.position; turnRot = model.rotation; srcRoot = root.position; srcHead = head.position; turnedOn = true;
            Quaternion q = Quaternion.Euler(0, d, 0), front = Quaternion.Euler(0, Front, 0); Vector3 neck = srcRoot + Flat(turnRot) * local, to = srcRoot + front * local + Under + front * new Vector3(0, 0, Ahead) - Quaternion.Euler(0, look, 0) * new Vector3(0, 0, Ahead); to.y = neck.y; model.position = to + q * (turnPos - neck); model.rotation = q * turnRot;
        }
        static void Unturn() { if (!turnedOn) return; turnedOn = false; if (turnT != null) { turnT.position = turnPos; turnT.rotation = turnRot; } }
    }
}
