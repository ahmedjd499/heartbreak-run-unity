using UnityEngine;

/// <summary>Looping music, sound effects and voice lines. Music ducks while a voice line plays.</summary>
public sealed class AudioService : MonoBehaviour
{
    public static AudioService I { get; private set; }

    public float musicVolume = .28f, duckedVolume = .1f, sfxVolume = .7f;

    AudioSource music, sfx, voice;
    AudioClip jump, shurikenThrow, hit, pickup, stomp, win, lose, click;

    void Awake()
    {
        if (I != null) return; // GameManager destroys the duplicate object
        I = this;
        music = gameObject.AddComponent<AudioSource>();
        sfx = gameObject.AddComponent<AudioSource>();
        voice = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = voice.playOnAwake = false;
        sfx.volume = sfxVolume;
        jump = Load("jump"); shurikenThrow = Load("shuriken_throw"); hit = Load("hit"); pickup = Load("pickup");
        stomp = Load("stomp"); win = Load("win"); lose = Load("lose"); click = Load("click");
        music.clip = Load("ninja_action_loop");
        music.loop = true;
        music.volume = musicVolume;
        music.Play();
    }

    void OnDestroy() { if (I == this) I = null; }

    void Update()
    {
        float target = voice.isPlaying ? duckedVolume : musicVolume;
        music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * .5f);
    }

    static AudioClip Load(string clip) { return Resources.Load<AudioClip>("Audio/" + clip); }
    void Play(AudioClip clip, float volume = 1f) { if (clip) sfx.PlayOneShot(clip, volume); }

    public void PlayJump() { Play(jump, .7f); }
    public void PlayThrow() { Play(shurikenThrow); }
    public void PlayHit() { Play(hit); }
    public void PlayPickup() { Play(pickup); }
    public void PlayStomp() { Play(stomp); }
    public void PlayWin() { Play(win); }
    public void PlayLose() { Play(lose); }
    public void PlayClick() { Play(click, .6f); }

    public void PlayVoice(AudioClip clip)
    {
        voice.Stop();
        if (!clip) return;
        voice.clip = clip;
        voice.Play();
    }
}
