using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Plays a cutscene as a list of beats. Drives Intro, SuitUp and Ending.</summary>
public class IntroCutscene : MonoBehaviour
{
    public enum Ease { Smooth, In, Out, Linear }
    public enum Music { Keep, Stop, Play }

    /// <summary>One thing that happens during a beat. Start effects run at delay, the move and fade take time seconds.</summary>
    [System.Serializable]
    public class Cue
    {
        public float delay, time;

        [Header("At the start")]
        public Animator animator;
        public string trigger;
        public Transform newParent;
        public GameObject show;
        public AudioClip sound;
        public float shake;
        [Tooltip("Particle burst at the target")] public bool burst;
        [Tooltip("Leave transparent for confetti")] public Color burstColor;
        public Music music;
        [Tooltip("Music to switch to")] public AudioClip track;

        [Header("Over time")]
        public Transform target;
        public bool move;
        public Vector3 moveTo;
        public float arc, spin;
        [Tooltip("Grow the target from nothing to its size in the scene")] public bool grow;
        public Ease ease;
        public CanvasGroup fade;
        public float fadeFrom, fadeTo;

        [Header("At the end")]
        public GameObject hide;

        [System.NonSerialized] public int state; // 0 waiting, 1 running, 2 done
        [System.NonSerialized] public Vector3 from, size;
        [System.NonSerialized] public float fromAngle;
    }

    [System.Serializable]
    public class Beat
    {
        public string speaker;
        [TextArea, Tooltip("Leave empty for an action beat: no dialogue box, moves on after time")] public string line;
        public float time;
        public AudioClip voice;
        public Transform camTarget;
        public float zoom = 3f;
        [Tooltip("Jump the camera instead of gliding")] public bool cut;
        public Cue[] cues;
    }

    public Beat[] beats;
    public TMP_Text speakerText, lineText;
    public CanvasGroup title, dialogue, prompt;
    public Camera cam;
    public string nextScene;
    [Tooltip("Shown at the end instead of loading a scene")] public GameObject endScreen;

    bool leaving, skip;
    float shake;
    Vector3 camPos;

    static bool Advance { get { return Input.GetButtonDown("Submit") || Input.GetMouseButtonDown(0) || MobileInput.TakeJumpPress(); } }

    void Awake() { camPos = cam.transform.position; }

    void Update()
    {
        prompt.alpha = .75f + .25f * Mathf.Sin(Time.unscaledTime * 4f);
        if (Input.GetKeyDown(KeyCode.Escape)) skip = true;
    }

    void LateUpdate()
    {
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * .8f);
        cam.transform.position = camPos + (Vector3)(Random.insideUnitCircle * shake * .3f);
    }

    IEnumerator Start()
    {
        dialogue.alpha = 0f;
        yield return null;
        if (title)
        {
            var language = title.GetComponentInChildren<LanguageButton>();
            yield return new WaitUntil(() => !GameManager.I.Loading && (skip || Advance && !(language && Input.GetMouseButtonDown(0) && language.UnderPointer)));
            AudioService.I.PlayClick();
            for (float t = 1f; t > 0f; t -= Time.deltaTime / .4f) { title.alpha = t; yield return null; }
            title.gameObject.SetActive(false);
        }

        for (int i = 0; i < beats.Length; i++)
        {
            bool last = i == beats.Length - 1;
            yield return Play(beats[i], last);
            if (!skip) continue;
            // A skipped cutscene that ends in the same scene still has to look finished.
            if (endScreen) for (; i < beats.Length; i++) Complete(beats[i]);
            break;
        }

        AudioService.I.PlayVoice(null);
        if (endScreen)
        {
            for (; dialogue.alpha > 0f; dialogue.alpha -= Time.deltaTime * 4f) yield return null;
            endScreen.SetActive(true);
        }
        else GameManager.I.Load(nextScene);
    }

    IEnumerator Play(Beat b, bool last)
    {
        bool talking = !string.IsNullOrEmpty(b.line);
        if (talking)
        {
            Loc.Put(speakerText, Loc.T(b.speaker));
            Loc.Put(lineText, Loc.T(b.line));
            lineText.horizontalAlignment = Loc.Tunisian ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Left;
            lineText.maxVisibleCharacters = 0;
        }
        var voice = Loc.Voice(b.voice);
        int length = talking ? lineText.text.Length : 0;
        AudioService.I.PlayVoice(voice);

        Vector3 p0 = camPos;
        float z0 = cam.orthographicSize, elapsed = 0f;
        float typing = voice ? voice.length * .8f : length * .04f;
        int typed = 0;
        MobileInput.TakeJumpPress();
        while (true)
        {
            elapsed += Time.deltaTime;
            foreach (var cue in b.cues) Tick(cue, elapsed);

            float t = b.cut ? 1f : Mathf.SmoothStep(0f, 1f, elapsed * 1.5f);
            camPos = Vector3.Lerp(p0, new Vector3(b.camTarget.position.x, b.camTarget.position.y, p0.z), t);
            cam.orthographicSize = Mathf.Lerp(z0, b.zoom, t);
            dialogue.alpha = Mathf.MoveTowards(dialogue.alpha, talking ? 1f : 0f, Time.deltaTime * 4f);

            int letters = Mathf.Min(length, Mathf.CeilToInt(length * elapsed / Mathf.Max(typing, .01f)));
            if (!voice && letters / 3 > typed / 3) AudioService.I.PlayBlip();
            typed = lineText.maxVisibleCharacters = letters;

            yield return null;
            if (skip || (talking ? elapsed > .7f && Advance : elapsed >= b.time)) break;
        }
        // The last beat keeps its pose while the next scene fades in.
        if (!last && !skip) foreach (var cue in b.cues) Tick(cue, float.MaxValue);
    }

    void Complete(Beat b)
    {
        foreach (var cue in b.cues) { cue.sound = null; cue.shake = 0f; cue.burst = false; Tick(cue, float.MaxValue); }
        camPos = new Vector3(b.camTarget.position.x, b.camTarget.position.y, camPos.z);
        cam.orthographicSize = b.zoom;
    }

    void Tick(Cue c, float elapsed)
    {
        if (c.state == 2 || elapsed < c.delay) return;
        if (c.state == 0) Begin(c);

        float t = c.time > 0f ? Mathf.Clamp01((elapsed - c.delay) / c.time) : 1f;
        float e = c.ease == Ease.In ? t * t : c.ease == Ease.Out ? 1f - (1f - t) * (1f - t) : c.ease == Ease.Linear ? t : Mathf.SmoothStep(0f, 1f, t);
        if (c.move) c.target.localPosition = Vector3.Lerp(c.from, c.moveTo, e) + Vector3.up * (c.arc * 4f * t * (1f - t));
        if (c.spin != 0f) c.target.localEulerAngles = new Vector3(0f, 0f, c.fromAngle + c.spin * e);
        if (c.grow) c.target.localScale = c.size * e;
        if (c.fade) c.fade.alpha = Mathf.Lerp(c.fadeFrom, c.fadeTo, t);

        if (t < 1f) return;
        if (c.hide) c.hide.SetActive(false);
        c.state = 2;
    }

    void Begin(Cue c)
    {
        c.state = 1;
        if (c.show) c.show.SetActive(true);
        if (c.newParent) c.target.SetParent(c.newParent, true);
        if (c.animator) c.animator.SetTrigger(c.trigger);
        if (c.target) { c.from = c.target.localPosition; c.fromAngle = c.target.localEulerAngles.z; c.size = c.target.localScale; }
        if (c.burst && c.burstColor.a > 0f) Fx.I.Burst(c.target.position, c.burstColor, 22);
        else if (c.burst) Fx.I.Confetti(c.target.position);
        AudioService.I.PlayClip(c.sound);
        if (c.music != Music.Keep) AudioService.I.MusicOn = c.music == Music.Play;
        if (c.track) AudioService.I.PlayTrack(c.track);
        shake = Mathf.Max(shake, c.shake);
    }
}
