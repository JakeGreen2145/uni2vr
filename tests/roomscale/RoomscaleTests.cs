using System;
using GUVR;
using UnityEngine;
using Sample = GUVR.RoomscaleMotion.Sample;

static class RoomscaleTests
{
    static int checks;

    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        checks++;
    }

    static void Near(Vector3 got, Vector3 expected, string name)
    {
        Check((got - expected).magnitude < .00001f, name + " got " + got.ToString("F5"));
    }

    static Sample Frame(int frame, float x)
    {
        return new Sample {
            frame = frame, camera = 1, motor = 2, scale = 2, dt = .02f, levelTime = 10 + frame * .02f,
            head = new Vector3(x, 1.7f, 0), body = new Vector3(10, 0, 5),
            room = Quaternion.Euler(0, 90, 0),
            floor = new RoomscaleMotion.Support { id = 3, rotation = Quaternion.identity },
            parent = new RoomscaleMotion.Support { id = 4, rotation = Quaternion.identity }
        };
    }

    static RoomscaleMotion Start()
    {
        var policy = new RoomscaleMotion();
        Vector3 move;
        Check(!policy.Begin(Frame(1, 0), out move), "first sample is a baseline");
        return policy;
    }

    static void Skip(Sample sample, string name)
    {
        var policy = Start();
        Vector3 move;
        Check(!policy.Begin(sample, out move) && !policy.Active, name);
        Near(move, Vector3.zero, name + " sent no movement");
    }

    static void Main()
    {
        Vector3 move;
        var policy = Start();
        Sample step = Frame(2, .05f);
        step.head.y -= .04f;
        Check(policy.Begin(step, out move), "walk");
        Near(move, new Vector3(0, 0, -.1f), "yaw, scale and no vertical movement");
        Vector3 taken = new Vector3(.03f, .12f, -.04f);
        Vector3 accepted = policy.Finish(step.body + taken);
        Near(accepted, new Vector3(.02f, 0, .015f), "partial slide and step up");
        Vector3 residual = step.head - Frame(1, 0).head - accepted;
        Near(taken + step.room * residual * step.scale, new Vector3(0, .04f, -.1f), "body plus tracked residual");
        Near(policy.Finish(step.body + taken), Vector3.zero, "single consumption");
        Check(!policy.Begin(Frame(2, .09f), out move), "duplicate frame");
        Sample next = Frame(3, .06f);
        next.body += taken + Vector3.right * .1f;
        Check(policy.Begin(next, out move), "game locomotion");
        Near(move, new Vector3(0, 0, -.02f), "no replay or game input in the request");
        Near(policy.Finish(next.body), Vector3.zero, "blocked");
        Sample still = Frame(4, .06f);
        still.body = next.body;
        Check(!policy.Begin(still, out move), "blocked motion is not retried");

        policy = Start();
        step = Frame(2, 0);
        step.head.y += .06f;
        Check(!policy.Begin(step, out move), "crouch");
        step = Frame(3, .04f);
        Check(policy.Begin(step, out move), "horizontal step");
        Near(policy.Finish(step.body + move), Vector3.right * .04f, "full acceptance");
        policy.Reset();
        Check(!policy.Begin(Frame(4, .08f), out move), "menu, tracking loss or recenter");
        Check(policy.Begin(Frame(5, .1f), out move), "walk again");
        Near(move, new Vector3(0, 0, -.04f), "only the new step");
        Near(policy.Finish(step.body + Vector3.right), Vector3.zero, "teleport during sweep");
        Check(!policy.Begin(Frame(6, .11f), out move), "discard interrupted sweep");

        policy = Start();
        step = Frame(2, .05f);
        Check(policy.Begin(step, out move), "interrupted move");
        Check(!policy.Begin(Frame(3, .07f), out move), "incomplete move rebases");
        Near(policy.Finish(step.body + Vector3.right), Vector3.zero, "late result ignored");
        Check(policy.Begin(Frame(4, .08f), out move), "resume after interruption");
        Near(move, new Vector3(0, 0, -.02f), "new motion after interruption");
        Near(policy.Finish(new Vector3(float.NaN, 0, 0)), Vector3.zero, "nonfinite result ignored");
        Check(!policy.Active, "invalid motor result resets history");

        policy = Start();
        step = Frame(2, .05f);
        step.floor.position.y += .01f;
        Check(!policy.Begin(step, out move), "moving platform rebases");
        next = Frame(3, .07f);
        next.floor = step.floor;
        Check(policy.Begin(next, out move), "platform stopped");
        Near(move, new Vector3(0, 0, -.04f), "no catch-up after platform motion");

        Skip(Frame(3, .05f), "skipped frame");
        Skip(Frame(2, .4f), "tracking jump");
        Skip(Frame(2, float.NaN), "bad pose");
        step = Frame(2, .05f); step.dt = .2f; Skip(step, "long stall");
        step = Frame(2, .05f); step.motor++; Skip(step, "changed controller");
        step = Frame(2, .05f); step.camera++; Skip(step, "changed camera");
        step = Frame(2, .05f); step.scale = 1; Skip(step, "scale change");
        step = Frame(2, .05f); step.scale = 0; Skip(step, "invalid scale");
        step = Frame(2, .05f); step.body.z += 5; Skip(step, "teleport");
        step = Frame(2, .05f); step.levelTime = .01f; Skip(step, "scene load");
        step = Frame(2, .05f); step.floor.id++; Skip(step, "new platform");
        step = Frame(2, .05f); step.floor.position.y += .01f; Skip(step, "moving floor");
        step = Frame(2, .05f); step.parent.rotation = Quaternion.Euler(0, 1, 0); Skip(step, "turning parent");
        step = Frame(2, .05f); step.parent.id = 0; Skip(step, "reparenting");
        Console.WriteLine("Roomscale passed " + checks + " checks.");
    }
}
