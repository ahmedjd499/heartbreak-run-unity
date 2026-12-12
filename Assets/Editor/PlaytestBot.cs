using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays the whole game from the title to the ending through the same input path as the touch buttons.
/// Menu: Heartbreak Run > Run Bot, or Record Bot to also save an MP4 with sound in the Recordings folder.
/// </summary>
public static class PlaytestBot
{
    const string Key = "PlaytestBot.log", Mode = "PlaytestBot.mode";
    static readonly LayerMask Ground = 1 << 6;

    // Surfaces to visit on the way (x, height). Everything else is handled by reacting to what is ahead.
    static readonly Vector2[] KeyRoute = { new Vector2(17.5f, 2), new Vector2(22.5f, 4), new Vector2(61.5f, 2), new Vector2(65.5f, 4), new Vector2(69.5f, 6), new Vector2(83.5f, 2), new Vector2(87.5f, 4) };

    static string scene;
    static bool running;
    static int hp, step, retries, lastShot;
    static float sceneStart, endAt, nextShot, nextPress, nextThrow, stuckSince;
    static Vector2 stuckAt;
    static GameObject player;
    static RecorderController recorder;

    [MenuItem("Heartbreak Run/Run Bot (title to ending)")] static void RunMenu() { Launch(false); }
    [MenuItem("Heartbreak Run/Record Bot (title to ending)")] static void RecordMenu() { Launch(true); }
    [MenuItem("Heartbreak Run/Run Bot (title to ending)", true), MenuItem("Heartbreak Run/Record Bot (title to ending)", true)] static bool CanLaunch() { return !EditorApplication.isPlayingOrWillChangePlaymode; }

    /// <summary>Opens the title scene, enters Play mode and starts the bot, with a recording if asked.</summary>
    public static string Launch(bool record)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "leave Play mode first";
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "cancelled";
        EditorSceneManager.OpenScene("Assets/Scenes/Intro.unity");
        SessionState.SetString(Key, "");
        SessionState.SetInt(Mode, record ? 2 : 1);
        EditorApplication.EnterPlaymode();
        return record ? "recording" : "running";
    }

    [InitializeOnLoadMethod]
    static void Hook() { EditorApplication.playModeStateChanged -= OnPlayMode; EditorApplication.playModeStateChanged += OnPlayMode; }

    static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingPlayMode && running) { Stop("Play mode was stopped"); return; }
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        // The request is used up here, so a later press of Play is never taken over by the bot.
        int mode = SessionState.GetInt(Mode, 0);
        SessionState.SetInt(Mode, 0);
        if (mode == 0 || running) return;
        running = true;
        scene = ""; player = null; endAt = nextShot = nextPress = nextThrow = 0f; retries = 0;
        Directory.CreateDirectory("Temp/shots");
        if (mode == 2) StartRecording();
        EditorApplication.update += Tick;
    }

    static void StartRecording()
    {
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Bot playthrough";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings { Codec = CoreEncoderSettings.OutputCodec.MP4, EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High };
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        movie.OutputFile = Path.GetFullPath("Recordings/Playthrough_" + System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")).Replace('\\', '/');
        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 30f;
        recorder = new RecorderController(settings);
        recorder.PrepareRecording();
        Log(recorder.StartRecording() ? "recording to " + movie.OutputFile + ".mp4" : "RECORDER FAILED TO START");
    }

    public static string Report() { return SessionState.GetString(Key, ""); }
    static void Log(string s) { SessionState.SetString(Key, SessionState.GetString(Key, "") + s + "\n"); }

    static void Stop(string why)
    {
        running = false;
        EditorApplication.update -= Tick;
        MobileInput.Reset();
        if (recorder != null) { recorder.StopRecording(); recorder = null; }
        Log("STOP " + why);
        Debug.Log("Playtest bot:\n" + Report());
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
    }

    static void Shot(string name) { if (recorder == null) ScreenCapture.CaptureScreenshot("Temp/shots/bot_" + name + ".png"); }
    static bool Talking() { return AudioService.I.GetComponents<AudioSource>().Any(a => a.clip && !a.loop && a.isPlaying); }

    static void Move(float h) { MobileInput.SetLeft(h < -.1f); MobileInput.SetRight(h > .1f); }
    static bool Near(string tag, Vector2 p, float dir, float reach, float height)
    {
        return GameObject.FindGameObjectsWithTag(tag).Any(o => { float d = (o.transform.position.x - p.x) * dir; return d > -.2f && d < reach && Mathf.Abs(o.transform.position.y - p.y) < height; });
    }

    static void Tick()
    {
        // Also catches a stop the play mode event missed, so the bot never drives the next session.
        if (!EditorApplication.isPlaying) { Stop("Play mode was stopped"); return; }
        if (!GameManager.I) return;
        var g = GameManager.I;

        string now = SceneManager.GetActiveScene().name;
        if (now != scene || (!player && now.StartsWith("Level")))
        {
            if (now == scene) { retries++; Log("  retry " + retries + " in " + now + ", last seen at " + stuckAt); if (retries > 8) { Stop("too many retries"); return; } }
            else Log(now + " at " + Time.time.ToString("F1") + "s score=" + g.score);
            scene = now; step = 0; lastShot = -1; hp = g.hp; sceneStart = stuckSince = Time.time;
            player = GameObject.FindWithTag("Player");
        }
        if (g.Loading) return;

        if (Object.FindAnyObjectByType<EndingScreen>())
        {
            if (endAt == 0f) endAt = Time.time;
            if (Time.time - endAt < 4f) return;
            Shot("End");
            Stop("reached the ending, score=" + g.score + " retries=" + retries);
            return;
        }
        if (!now.StartsWith("Level"))
        {
            if (Time.time - sceneStart < 1f) { nextPress = Time.time + 1.5f; return; }
            if (Time.time > nextShot) { nextShot = Time.time + .7f; Shot(now + "_" + (++lastShot).ToString("00")); }
            if (Talking()) nextPress = Mathf.Max(nextPress, Time.time + .5f);
            if (Time.time > nextPress) { nextPress = Time.time + 2.8f; MobileInput.PressJump(); }
            return;
        }

        Vector2 p = player.transform.position;
        if (g.hp != hp) { if (g.hp < hp) Log("  hurt at " + p + " hp=" + g.hp); hp = g.hp; }
        if ((int)(p.x / 12f) > lastShot && p.x > 0f) { lastShot = (int)(p.x / 12f); Shot(now + "_" + lastShot); }
        if (Vector2.Distance(p, stuckAt) > 1.5f) { stuckAt = p; stuckSince = Time.time; }
        if (Time.time - stuckSince > 25f) { Shot("stuck"); Stop("stuck in " + now + " at " + p + " step=" + step + " ammo=" + g.ammo + " keys=" + g.keysGot); return; }

        var rb = player.GetComponent<Rigidbody2D>();
        bool grounded = rb.linearVelocity.y < .1f && Physics2D.OverlapCircle(p + Vector2.up * .05f, .15f, Ground);

        var boss = Object.FindAnyObjectByType<Boss>();
        if (boss && boss.Awoken) { Fight(boss, p, grounded, g); return; }

        // Head for the gate, and walk back if a jump carried us over it.
        float toGate = Object.FindAnyObjectByType<LevelGoal>().transform.position.x - p.x;
        float dir = toGate < -.4f ? -1f : 1f;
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

        bool steering = now == "Level3_Bargaining" && step < KeyRoute.Length && KeyRoute[step].x - p.x < 4f;
        if (!grounded && !steering && dir > 0f && !LandsSafely(p, rb.linearVelocity)) dir = 0f;

        if (dir != 0f)
        {
            Vector2 feet = p + Vector2.up * .3f;
            jump |= !Physics2D.Raycast(feet + Vector2.right * dir * (.5f + 6f * Mathf.Min(Time.deltaTime, .1f)), Vector2.down, 14f, Ground); // a pit: nothing at all below
            jump |= Near("Hazard", p, dir, 1.5f, .8f);
            jump |= Physics2D.Raycast(feet, Vector2.right * dir, .8f, Ground);
            if (Near("Enemy", p, dir, 6f, .8f) && g.ammo > 0 && Time.time > nextThrow) { MobileInput.PressThrow(); nextThrow = Time.time + .45f; }
            jump |= Near("Enemy", p, dir, 1.7f, .8f);
        }
        Move(dir);
        if (jump && grounded) MobileInput.PressJump();
    }

    /// <summary>False if holding forward would end this jump in a pit or on spikes while there is still safe ground to drop onto here.</summary>
    static bool LandsSafely(Vector2 p, Vector2 v)
    {
        var below = Physics2D.Raycast(p + Vector2.up * .3f, Vector2.down, 14f, Ground);
        if (!below) return true; // already over the pit: keep going
        float g = -Physics2D.gravity.y * 3f, height = Mathf.Max(0f, p.y - below.point.y);
        float x = p.x + 6f * (v.y + Mathf.Sqrt(v.y * v.y + 2f * g * height)) / g;
        var hazards = GameObject.FindGameObjectsWithTag("Hazard").Where(o => Mathf.Abs(o.transform.position.y - below.point.y) < .5f).Select(o => o.transform.position.x).ToArray();
        if (hazards.Any(h => Mathf.Abs(h - x) < 1f) && !hazards.Any(h => Mathf.Abs(h - p.x) < 1f)) return false;
        return Physics2D.Raycast(new Vector2(x + .25f, below.point.y + 1.2f), Vector2.down, 14f, Ground);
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
