using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Zooming dialogue scene. Drives Intro, and SuitUp with one beat per outfit stage.</summary>
public class IntroCutscene : MonoBehaviour
{
    /// <summary>Something that happens during a beat: an animation, a move, or being picked up.</summary>
    [System.Serializable]
    public class Cue
    {
        public float delay;
        public Animator animator;
        public string trigger;
        public Transform target, newParent;
        public Vector3 moveTo;
        public float moveTime;
    }

    [System.Serializable]
    public class Beat
    {
        public string speaker;
        [TextArea] public string line;
        public Animator animator;
        public string animTrigger;
        public Transform camTarget;
        public float zoom = 3f;
        public AudioClip voice;
        public bool burst;
        public Cue[] cues;
    }

    public Beat[] beats;
    public TMP_Text speakerText, lineText;
    public CanvasGroup title, dialogue, prompt;
    public Camera cam;
    public string nextScene;

    bool leaving;

    static bool Advance { get { return Input.GetButtonDown("Submit") || Input.GetMouseButtonDown(0) || MobileInput.TakeJumpPress(); } }

    void Update()
    {
        prompt.alpha = .75f + .25f * Mathf.Sin(Time.unscaledTime * 4f);
        if (Input.GetKeyDown(KeyCode.Escape)) Leave();
    }

    void Leave()
    {
        if (leaving) return;
        leaving = true;
        AudioService.I.PlayVoice(null);
        GameManager.I.Load(nextScene);
    }

    IEnumerator Start()
    {
        dialogue.alpha = 0f;
        yield return null;
        if (title)
        {
            yield return new WaitUntil(() => Advance && !leaving);
            AudioService.I.PlayClick();
            for (float t = 1f; t > 0f; t -= Time.deltaTime / .4f) { title.alpha = t; yield return null; }
            title.gameObject.SetActive(false);
        }

        foreach (var b in beats)
        {
            if (leaving) yield break;
            speakerText.text = b.speaker;
            lineText.text = b.line;
            lineText.maxVisibleCharacters = 0;
            if (b.animator && !string.IsNullOrEmpty(b.animTrigger)) b.animator.SetTrigger(b.animTrigger);
            foreach (var cue in b.cues) StartCoroutine(Run(cue));
            AudioService.I.PlayVoice(b.voice);
            if (b.burst)
            {
                Fx.I.Confetti(b.camTarget.position);
                Fx.I.Shake(.2f);
            }

            Vector3 p0 = cam.transform.position, p1 = new Vector3(b.camTarget.position.x, b.camTarget.position.y, p0.z);
            float z0 = cam.orthographicSize, duration = b.voice ? b.voice.length : 1.5f, elapsed = 0f;
            while (true)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed * 1.5f);
                cam.transform.position = Vector3.Lerp(p0, p1, t);
                cam.orthographicSize = Mathf.Lerp(z0, b.zoom, t);
                dialogue.alpha = Mathf.MoveTowards(dialogue.alpha, 1f, Time.deltaTime * 4f);
                lineText.maxVisibleCharacters = Mathf.CeilToInt(b.line.Length * elapsed / (duration * .8f));
                yield return null;
                if (elapsed > .7f && Advance) break;
            }
        }
        Leave();
    }

    IEnumerator Run(Cue cue)
    {
        yield return new WaitForSeconds(cue.delay);
        if (cue.newParent) cue.target.SetParent(cue.newParent, true);
        if (cue.animator) cue.animator.SetTrigger(cue.trigger);
        if (!cue.target || cue.moveTime <= 0f) yield break;
        Vector3 from = cue.target.localPosition;
        for (float t = 0f; t < 1f; t += Time.deltaTime / cue.moveTime)
        {
            cue.target.localPosition = Vector3.Lerp(from, cue.moveTo, t);
            yield return null;
        }
        cue.target.localPosition = cue.moveTo;
    }
}
