// Some games draw everything the player can touch (torches, gates, runes) with a camera of its own, just as others draw the weapon (Doorways). Where a thing is drawn says little then, how it moves says all:
// what is held goes along when the player walks or turns, what belongs to the room stays where it is.
using System.Collections.Generic;
using UnityEngine;

namespace GUVR
{
    public class Loose
    {
        public const int Unknown = 0, Stands = 1, Carried = 2;
        class Spot { public Vector3 at, eye; public float yaw; public int state, votes, last; }
        readonly Dictionary<int, Spot> spots = new Dictionary<int, Spot>();
        public void Clear() { spots.Clear(); }
        static float Flat(Vector3 v) { return Mathf.Sqrt(v.x * v.x + v.z * v.z); }
        public static Vector3 Turn(Vector3 v, float deg) { float c = Mathf.Cos(deg * Mathf.Deg2Rad), n = Mathf.Sin(deg * Mathf.Deg2Rad); return new Vector3(v.x * c + v.z * n, v.y, v.z * c - v.x * n); }
        public int State(int id) { Spot s; return spots.TryGetValue(id, out s) ? s.state : Unknown; }
        // at: the middle of the thing, eye and yaw: the game's camera, turns: turning on the spot counts as proof too, not only walking
        public int Look(int id, Vector3 at, Vector3 eye, float yaw, float pitch, float scale, bool turns)
        {
            Spot s; if (!spots.TryGetValue(id, out s)) { if (spots.Count > 3000) spots.Clear(); s = new Spot(); spots[id] = s; s.at = at; s.eye = eye; s.yaw = yaw; return Unknown; }
            if (Mathf.Abs(pitch) > 70) { s.at = at; s.eye = eye; s.yaw = yaw; return s.state; }   // straight up or down the yaw means nothing
            float walked = Flat(eye - s.eye); Vector3 goes = eye + Turn(s.at - s.eye, Mathf.DeltaAngle(s.yaw, yaw)); float way = Flat(goes - s.at), least = .12f * scale;   // where it would be now if it were held
            if (way < least || walked < least && !turns) return s.state;
            float moved = Flat(at - s.at); int say = moved < way * .2f ? Stands : Flat(at - goes) < way * .4f ? Carried : Unknown; s.at = at; s.eye = eye; s.yaw = yaw;
            if (say != s.last) s.votes = 0; s.last = say; if (say == Unknown || say == s.state) { s.votes = 0; return s.state; }
            /* where the room is drawn by the same camera, a turning wheel or a rune that lights up may go along by chance for a moment: that takes more proof */ if (++s.votes >= (say == Stands ? 2 : turns ? 4 : s.state == Unknown ? 1 : 2)) { s.state = say; s.votes = 0; } return s.state;
        }
    }
}
