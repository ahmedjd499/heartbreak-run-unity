// Plays the whole game from the title to the ending through the same input path as the touch buttons.
// Enter Play mode in the Intro scene first, then:
//   unity command script run --file AgentScripts/PlaytestBot.cs --entry PlaytestBot.Begin
//   unity command script run --file AgentScripts/PlaytestBot.cs --entry PlaytestBot.Report
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlaytestBot
{
    const string Key = "PlaytestBot.log";
    static readonly LayerMask Ground = 1 << 6;

    // Surfaces to visit on the way (x, height). Everything else is handled by reacting to what is ahead.
    static readonly Vector2[] KeyRoute = { new Vector2(17.5f, 2), new Vector2(22.5f, 4), new Vector2(61.5f, 2), new Vector2(65.5f, 4), new Vector2(69.5f, 6), new Vector2(83.5f, 2), new Vector2(87.5f, 4) };

    static string scene = "";
    static int hp, step, retries, lastShot;
    static float sceneStart, nextPress, nextThrow, stuckSince;
    static Vector2 stuckAt;
    static GameObject player;

    public static string Begin()
    {
        SessionState.SetString(Key, "");
        EditorApplication.update += Tick;
        return "bot running";
    }

    public static string Report() { return SessionState.GetString(Key, ""); }
    static void Log(string s) { SessionState.SetString(Key, SessionState.GetString(Key, "") + s + "\n"); }
    static void Stop(string why) { Log("STOP " + why); EditorApplication.update -= Tick; MobileInput.Reset(); }

    static void Move(float h) { MobileInput.SetLeft(h < -.1f); MobileInput.SetRight(h > .1f); }
    static bool Near(string tag, Vector2 p, float dir, float reach, float height)
    {
        return GameObject.FindGameObjectsWithTag(tag).Any(o => { float d = (o.transform.position.x - p.x) * dir; return d > -.2f && d < reach && Mathf.Abs(o.transform.position.y - p.y) < height; });
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) { Stop("play mode ended"); return; }
        if (!GameManager.I) return;
        var g = GameManager.I;

        string now = SceneManager.GetActiveScene().name;
        if (now != scene || (!player && now.StartsWith("Level")))
        {
            if (now == scene) { retries++; Log("  retry " + retries + " in " + now); if (retries > 12) { Stop("too many retries"); return; } }
            else Log(now + " at " + Time.time.ToString("F1") + "s score=" + g.score);
            scene = now; step = 0; lastShot = -1; hp = g.hp; sceneStart = stuckSince = Time.time;
            player = GameObject.FindWithTag("Player");
        }
        if (g.Loading) return;

        if (now == "Ending")
        {
            if (Time.time - sceneStart < 4f) return;
            ScreenCapture.CaptureScreenshot("Temp/shots/bot_Ending.png");
            Stop("reached the ending, score=" + g.score + " retries=" + retries);
            return;
        }
        if (!now.StartsWith("Level"))
        {
            if (Time.time - sceneStart < 1f || Time.time < nextPress) return;
            nextPress = Time.time + 1.6f;
            ScreenCapture.CaptureScreenshot("Temp/shots/bot_" + now + "_" + (++lastShot) + ".png");
            MobileInput.PressJump();
            return;
        }

        Vector2 p = player.transform.position;
        if (g.hp != hp) { if (g.hp < hp) Log("  hurt at " + p + " hp=" + g.hp); hp = g.hp; }
        if ((int)(p.x / 12f) > lastShot && p.x > 0f) { lastShot = (int)(p.x / 12f); ScreenCapture.CaptureScreenshot("Temp/shots/bot_" + now + "_" + lastShot + ".png"); }
        if (Vector2.Distance(p, stuckAt) > 1.5f) { stuckAt = p; stuckSince = Time.time; }
        if (Time.time - stuckSince > 25f) { ScreenCapture.CaptureScreenshot("Temp/shots/bot_stuck.png"); Stop("stuck in " + now + " at " + p + " step=" + step + " ammo=" + g.ammo + " keys=" + g.keysGot); return; }

        var rb = player.GetComponent<Rigidbody2D>();
        bool grounded = rb.linearVelocity.y < .1f && Physics2D.OverlapCircle(p + Vector2.up * .05f, .15f, Ground);

        var boss = Object.FindAnyObjectByType<Boss>();
        if (boss && boss.Awoken) { Fight(boss, p, grounded, g); return; }

        float dir = 1f;
        bool jump = false;
        if (now == "Level3_Bargaining" && step < KeyRoute.Length)
        {
            var w = KeyRoute[step];
            float dx = w.x - p.x;
            if (grounded && Mathf.Abs(dx) < .6f && Mathf.Abs(p.y - w.y) < .3f) { step++; return; }
            if (dx < 4f)
            {
                dir = Mathf.Abs(dx) < .3f ? 0f : Mathf.Sign(dx);
                bool edge = !Physics2D.Raycast(p + new Vector2(dir * .5f, .3f), Vector2.down, 1f, Ground);
                // Missed a higher platform: go back to the lower one first.
                if (w.y - p.y > 2.5f && step > 0) { step--; return; }
                if (w.y > p.y + .5f) jump = edge || Mathf.Abs(dx) < 1.2f;
            }
        }

        if (dir != 0f)
        {
            Vector2 feet = p + Vector2.up * .3f;
            jump |= !Physics2D.Raycast(feet + Vector2.right * dir * .55f, Vector2.down, 1.2f, Ground) && p.y < 1.5f;
            jump |= Near("Hazard", p, dir, 1.5f, .8f);
            jump |= Physics2D.Raycast(feet, Vector2.right * dir, .8f, Ground);
            if (Near("Enemy", p, dir, 6f, .8f) && g.ammo > 0 && Time.time > nextThrow) { MobileInput.PressThrow(); nextThrow = Time.time + .45f; }
            jump |= Near("Enemy", p, dir, 1.7f, .8f);
        }
        Move(dir);
        if (jump && grounded) MobileInput.PressJump();
    }

    static void Fight(Boss boss, Vector2 p, bool grounded, GameManager g)
    {
        float dx = boss.transform.position.x - p.x, side = Mathf.Sign(dx), gap = Mathf.Abs(dx);
        bool knife = Object.FindObjectsByType<Knife>().Any(k => Mathf.Abs(k.transform.position.x - p.x) < 2.6f);
        if (g.ammo == 0)
        {
            var box = Object.FindObjectsByType<Pickup>().Where(k => k.kind == Pickup.Kind.Ammo && k.transform.position.x > 106f).OrderBy(k => Mathf.Abs(k.transform.position.x - p.x)).FirstOrDefault();
            if (box)
            {
                float bx = box.transform.position.x - p.x;
                Move(Mathf.Abs(bx) < .2f ? 0f : bx);
                if (grounded && (knife || gap < 2f && side == Mathf.Sign(bx) || Mathf.Abs(bx) < .8f && box.transform.position.y > p.y + 1.5f)) MobileInput.PressJump();
                return;
            }
        }
        Move(gap < 3.5f ? -side : gap > 6f ? side : 0f);
        if (gap >= 3.5f && Time.time > nextThrow)
        {
            Move(side); // face him before throwing
            nextThrow = Time.time + .6f;
            EditorApplication.delayCall += MobileInput.PressThrow;
        }
        if (grounded && (knife || gap < 1.8f)) MobileInput.PressJump();
    }
}
