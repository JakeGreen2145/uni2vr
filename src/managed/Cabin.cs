// The player sits or stands in something that moves: a landing pod, a car, a train, a lift. Two things make that judder in the headset: our calming of the walk measured in the world swings the eyes about inside the cabin,
// and many games move the vehicle in physics steps or unevenly. So the calming is measured in the cabin (the eyes stand firm in it), and an uneven way of the whole vehicle, player included, is drawn evenly.
// The game never notices: the vehicle is moved right before the eyes are drawn and is back right after them. A vehicle that moves evenly is not touched at all.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GUVR
{
    static class Cabin
    {
        static Transform who, whoUp, cab; static bool inside; static readonly List<Transform> ups = new List<Transform>(); static readonly List<Vector3> was = new List<Vector3>(); static readonly List<int> go = new List<int>();
        static readonly Dictionary<int, float> no = new Dictionary<int, float>(); static float lookAt; static Vector3 anchor, from; static bool movable; static int parts;
        public static bool On { get { return cab != null; } }
        // a place in the world as seen from the cabin, with the directions of the world, and a small way back
        static Quaternion Level { get { return Quaternion.Euler(0, Rig.Yaw(cab.rotation), 0); } }
        public static Vector3 In(Vector3 p) { return cab == null ? p : anchor + Level * (Quaternion.Inverse(cab.rotation) * (p - cab.position)); }
        public static Vector3 Out(Vector3 d) { return cab == null ? d : cab.rotation * (Quaternion.Inverse(Level) * d); }
        public static float Yaw { get { return cab == null ? 0 : Rig.Yaw(cab.rotation); } }
        static void Leave() { cab = null; round = false; valid = false; weight = want = 0; }

        // In a vehicle games often switch the body of the player off, then nobody knows it any more: the highest thing above the camera that is still a person, else the camera itself.
        static Transform sat, satUp, person; static Transform Sitting(Transform cam)
        {
            if (cam == sat && cam.parent == satUp && person != null && cam.IsChildOf(person)) return person; sat = cam; satUp = cam.parent; person = cam;
            for (Transform t = cam.parent; t != null; t = t.parent) { string n = t.name.ToLowerInvariant(); if (n.Contains("player") || n.Contains("character") || n.Contains("fps") || n.Contains("firstperson") || Bare.Tag(t.gameObject) == "Player" || t.GetComponent<CharacterController>() != null || t.GetComponent<CapsuleCollider>() != null) person = t; } return person;
        }

        // Which of the things above the player moves? The highest one that does is the vehicle. Nothing above moves: maybe the ground does (a train, a lift the player only stands on).
        static void Look(float u)
        {
            Rig r = Rig.I; Transform w = r == null || r.Main == null ? null : r.FirstPerson ? r.PlayerBody ?? Sitting(r.Main.transform) : r.InBody ? Body.Root : null; if (w == null || Rig.Tilted) { who = null; if (cab != null) Leave(); return; }
            bool self = !r.FirstPerson && Body.Riding; Transform up = self ? w : w.parent; if (w != who || up != whoUp || Time.unscaledTime > lookAt)
            {
                if (w != who || up != whoUp) Leave(); who = w; whoUp = up; lookAt = Time.unscaledTime + .7f; List<Transform> l = new List<Transform>(); for (Transform t = up; t != null && l.Count < 12; t = t.parent) l.Add(t);
                if (l.Count == 0 || cab == null) { RaycastHit h; if (Physics.Raycast(r.Main.transform.position, Vector3.down, out h, 3 * u, -5) && !h.collider.isTrigger && !h.collider.transform.IsChildOf(w)) { Rigidbody b = h.collider.attachedRigidbody; for (Transform t = b != null ? b.transform : h.collider.transform; t != null && l.Count < 16; t = t.parent) if (!l.Contains(t)) l.Add(t); } }
                else if (!inside) { if (!round && (r.Main.transform.position - cab.position).magnitude < 60 * u && !l.Contains(cab)) l.Add(cab); }
                if (round && cab != null && !l.Contains(cab)) l.Add(cab); else if (cab == null) Around(r.Main.transform.position, w, u, l);
                bool same = l.Count == ups.Count; for (int i = 0; same && i < l.Count; i++) same = l[i] == ups[i]; if (!same) { ups.Clear(); was.Clear(); go.Clear(); foreach (Transform t in l) { ups.Add(t); was.Add(t.position); go.Add(0); } }
            }
            if (Time.timeScale == 0) return; Vector3 eye = r.Main.transform.position; if (round && cab != null && (Quaternion.Inverse(cab.rotation) * (eye - cab.position) - seat).magnitude > 1.2f * u) { no[cab.GetInstanceID()] = Time.unscaledTime + 3; Leave(); return; }   // got out
            Transform best = null; for (int i = 0; i < ups.Count; i++)
            {
                if (ups[i] == null) { lookAt = 0; continue; } Vector3 p = ups[i].position; float d = (p - was[i]).magnitude; was[i] = p; /* physics steps: it stands still in some pictures */ go[i] = d > .0005f * u && d < 20 * u ? Mathf.Min(go[i] + 8, 60) : Mathf.Max(go[i] - 1, 0); if (go[i] >= 30 && (!near.Contains(ups[i]) || With(ups[i], eye, u) && best == null)) best = ups[i];
            }
            if (best == null || best == cab) return; float till; if (no.TryGetValue(best.GetInstanceID(), out till) && Time.unscaledTime < till) return; if (!Fits(best, u)) { if (Cfg.B("Debug", false)) Native.guvr_log("cabin: " + best.name + " moves above or below " + who.name + ", but is no vehicle (" + parts + " parts)"); if (no.Count > 200) no.Clear(); no[best.GetInstanceID()] = Time.unscaledTime + 5; return; }
            if (!Fixes.May(Fix.CabinCalm, who.name + " rides in " + best.name)) { no[best.GetInstanceID()] = Time.unscaledTime + 60; return; } Leave(); cab = best; anchor = best.position; from = best.position; round = near.Contains(best); seat = Quaternion.Inverse(best.rotation) * (eye - best.position); inside = who.IsChildOf(best) && r.Main.transform.IsChildOf(best) || best == who;
            // drawing it elsewhere for a moment is only safe where physics takes no offence: a body Unity moves smoothly itself, or loose things inside, would be put back
            movable = inside && parts < 800; if (movable) foreach (Rigidbody b in best.GetComponentsInChildren<Rigidbody>()) if ((int)b.interpolation != 0 || b.transform != best && !b.isKinematic) movable = false;
            Native.guvr_log("the player rides in " + best.name + ": the eyes stand firm in it" + (movable ? "" : inside ? ", its own way is left as the game has it" : round ? " (it is around the player)" : " (only the ground moves)"));
        }
        // Some games move the player next to the vehicle instead of hanging them on it (Kona, the truck). Then it is whatever solid thing around the head goes exactly the way of the head.
        static bool round; static Vector3 seat; static readonly List<Transform> near = new List<Transform>(); static readonly Dictionary<Transform, Vector4> rides = new Dictionary<Transform, Vector4>(); static Vector3 eyeWas; static float eyeAt;
        static void Around(Vector3 eye, Transform w, float u, List<Transform> l)
        {
            float dt = Time.unscaledTime - eyeAt; bool goes = eyeAt > 0 && dt < 3 && (eye - eyeWas).magnitude > .7f * u * dt; eyeWas = eye; eyeAt = Time.unscaledTime; if (!goes) { near.Clear(); rides.Clear(); return; } List<Transform> found = new List<Transform>();
            foreach (Collider c in Physics.OverlapSphere(eye, 1.6f * u)) { if (c == null || c.transform.IsChildOf(w)) continue; Rigidbody b = c.attachedRigidbody; Transform t = b != null ? b.transform : c.transform; if (b == null) while (t.parent != null && t.parent.childCount < 60 && found.Count < 6 && Moves(t.parent)) t = t.parent; if (!found.Contains(t) && !l.Contains(t) && !w.IsChildOf(t) && found.Count < 8) found.Add(t); }
            near.Clear(); foreach (Transform t in found) { near.Add(t); l.Add(t); } if (near.Count == 0) rides.Clear();
        }
        static readonly Dictionary<Transform, Vector3> stood = new Dictionary<Transform, Vector3>(); static bool Moves(Transform t) { Vector3 o; bool m = stood.TryGetValue(t, out o) && (o - t.position).sqrMagnitude > 1e-6f; if (stood.Count > 200) stood.Clear(); stood[t] = t.position; return m; }
        // does the head keep its place in it, while it goes some way?
        static bool With(Transform t, Vector3 eye, float u)
        {
            Vector3 s = Quaternion.Inverse(t.rotation) * (eye - t.position); Vector4 a; if (!rides.TryGetValue(t, out a)) { if (rides.Count > 30) rides.Clear(); rides[t] = new Vector4(s.x, s.y, s.z, Time.unscaledTime); return false; }
            if ((s - new Vector3(a.x, a.y, a.z)).magnitude > .25f * u) { rides[t] = new Vector4(s.x, s.y, s.z, Time.unscaledTime); return false; } return Time.unscaledTime - a.w > 1;
        }
        // A vehicle has walls or a floor of its own near the player. What only carries the player (an empty object, the figure itself) is none.
        static bool Fits(Transform t, float u)
        {
            if (t.GetComponent<CharacterController>() != null) return false; Transform cam = Rig.I.Main.transform; Vector3 e = cam.position; bool near = false; parts = 0;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) { if (r == null || !r.enabled) continue; parts++; if (near || !(r is MeshRenderer) || r.transform.IsChildOf(cam) || who != t && r.transform.IsChildOf(who)) continue; Bounds b = r.bounds; Vector3 s = b.size; if (Mathf.Max(s.x, s.z) < .8f * u) continue; b.Expand(6 * u); if (Box.Contains(b, e)) near = true; } return near;
        }

        static Vector3 at, way; static bool valid; static float weight, want, still, win, sum, sq, shown; static int n; static Vector3 mean, last; static bool moved, said; static Vector3 back;
        public static void Shift()
        {
            if (moved || Rig.I == null || !Fixes.On(Fix.CabinCalm)) return; float u = Mathf.Max(Rig.I.worldScale, .01f), dt = Time.deltaTime; Look(u); if (cab == null || !movable || dt <= 0 || Time.timeScale == 0) return;
            Vector3 p = cab.position; if (!valid || (p - from).magnitude > Mathf.Max(3 * u, way.magnitude * dt * 6)) { valid = true; at = from = p; way = mean = Vector3.zero; still = win = sum = sq = 0; n = 0; weight = want = 0; return; }
            Vector3 v = (p - from) / dt; from = p; still = v.magnitude < .01f * u ? still + dt : 0;
            // how uneven is it? the speed of every picture against the mean speed
            n++; win += dt; mean += v; sq += v.sqrMagnitude; if (win > .5f) { Vector3 m = mean / n; float even = Mathf.Sqrt(Mathf.Max(0, sq / n - m.sqrMagnitude)); bool rough = m.magnitude > .2f * u && even > Mathf.Max(.12f * u, m.magnitude * .08f); if (rough && !said) { said = true; Native.guvr_log(cab.name + " moves unevenly (" + m.magnitude.Txt("F2") + " +- " + even.Txt("F2") + " per second): drawn evenly"); } want = rough ? 1 : 0; win = sq = 0; n = 0; mean = Vector3.zero; }
            weight += Mathf.Clamp(want - weight, -dt * 2, dt * 2);
            float a = 1 - Mathf.Exp(-dt * /* the rarer the physics steps, the calmer */ Mathf.Clamp(.18f / Mathf.Max(Time.fixedDeltaTime, .001f), 4, 9)), b = a * a / (2 - a); Vector3 g = at + way * dt, d = p - g; at = g + d * a; way += d * (b / dt); if (still > .1f) way *= Mathf.Exp(-dt * 20);
            Vector3 o = at - p; float most = Mathf.Max(.12f * u, way.magnitude * Mathf.Max(Time.fixedDeltaTime, dt) * 3); if (o.magnitude > most) { o = o.normalized * most; at = p + o; } o *= weight; if (o.magnitude < .0005f * u) return;
            back = cab.localPosition; cab.position = p + o; moved = true;
        }
        // Debug: how even the way of the vehicle is, as the game has it and as drawn, and how much the eyes swing about in it
        static Vector3 dbG, dbS, dbE; static readonly float[] db = new float[7]; static float dbAt;
        public static void Eyes(Vector3 eye)
        {
            if (cab == null || !Cfg.B("Debug", false)) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f); Vector3 s = cab.position, g = moved ? from : s, e = Quaternion.Inverse(cab.rotation) * (eye - s), vg = (g - dbG) / dt, vs = (s - dbS) / dt; float ve = (e - dbE).magnitude / dt; dbG = g; dbS = s; dbE = e; if (vg.magnitude > 200 || ve > 50) return;
            db[0]++; db[1] += vg.magnitude; db[2] += vg.sqrMagnitude; db[3] += vs.magnitude; db[4] += vs.sqrMagnitude; db[5] += ve * ve; if (Time.unscaledTime < dbAt || db[0] < 30) return; dbAt = Time.unscaledTime + 2; float n = db[0], a = db[1] / n, b = db[3] / n;
            Native.guvr_log("cabin " + cab.name + ": game " + a.Txt("F2") + " +- " + Mathf.Sqrt(Mathf.Max(0, db[2] / n - a * a)).Txt("F2") + ", shown " + b.Txt("F2") + " +- " + Mathf.Sqrt(Mathf.Max(0, db[4] / n - b * b)).Txt("F2") + ", eyes in it " + Mathf.Sqrt(db[5] / n).Txt("F3") + " per second"); for (int i = 0; i < 7; i++) db[i] = 0;
        }
        public static void Back() { if (!moved) return; moved = false; if (cab != null) cab.localPosition = back; }
    }

    // Fur is often drawn by a script of its own, layer by layer, past the renderer: a hidden body left its fur collar floating before the eyes (Praey for the Gods). While the body is hidden, its fur rests.
    // In first person view with a visible body only what is fastened to the neck or head goes: it lies right around the eyes.
    static class Fur
    {
        static readonly List<Behaviour> resting = new List<Behaviour>(); static readonly List<Renderer> collar = new List<Renderer>(); static float next; static Transform was; static int mode = -1;
        static bool Named(string s) { s = s.ToLowerInvariant(); return s.Contains("fur") && !s.Contains("furn") && !s.Contains("further") || s.Contains("collar"); }
        static bool AtNeck(Renderer r, Transform head)
        {
            SkinnedMeshRenderer k = r as SkinnedMeshRenderer; if (head == null) return false; Transform neck = head.parent; if (k == null) return r.transform.IsChildOf(head) || r.transform.parent == neck; foreach (Transform b in k.bones) if (b != null && (b == head || b == neck && neck.name.ToLowerInvariant().Contains("neck"))) return true; return false;
        }
        // all: the whole figure is hidden. Returns what else has to go besides.
        public static List<Renderer> Rest(Transform figure, Transform head, bool all)
        {
            if (!Fixes.On(Fix.FurRests)) { Wake(); return collar; } int m = all ? 1 : 0; if (figure == was && m == mode && Time.unscaledTime < next) return collar; if (figure != was || m != mode) Wake(); was = figure; mode = m; next = Time.unscaledTime + 2; collar.Clear(); if (figure == null) return collar;
            Transform cam = Rig.I == null || Rig.I.Main == null ? null : Rig.I.Main.transform; foreach (Renderer r in figure.GetComponentsInChildren<Renderer>())
            {
                if (r == null || cam != null && r.transform.IsChildOf(cam)) continue; bool fur = Named(r.name); List<Behaviour> own = null;
                foreach (MonoBehaviour b in r.GetComponents<MonoBehaviour>()) if (b != null && (b.enabled || resting.Contains(b))) { string n = Ty.Of(b).Name; if (n.IndexOf("fur", StringComparison.OrdinalIgnoreCase) < 0 || n.IndexOf("regist", StringComparison.OrdinalIgnoreCase) >= 0 || !Named(n)) continue; fur = true; if (own == null) own = new List<Behaviour>(); own.Add(b); }
                if (!fur || !all && !AtNeck(r, head) || !Fixes.May(Fix.FurRests, r.name + (own == null ? "" : ", drawn by " + Ty.Of(own[0]).Name))) continue; if (own != null) foreach (Behaviour b in own) if (b.enabled) { b.enabled = false; if (!resting.Contains(b)) resting.Add(b); } if (!all) collar.Add(r);
            }
            return collar;
        }
        public static void Hurry() { next = 0; }
        public static void Wake() { was = null; mode = -1; collar.Clear(); if (resting.Count == 0) return; foreach (Behaviour b in resting) if (b != null) b.enabled = true; resting.Clear(); }
    }
}
