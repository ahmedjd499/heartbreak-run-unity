using UnityEngine;

/// <summary>Looping music, sound effects and voice lines. Music ducks while a voice line plays.</summary>
public sealed class AudioService : MonoBehaviour
{
    public static AudioService I { get; private set; }

    public float musicVolume = .28f, trackVolume = .6f, duckScale = .4f, sfxVolume = .7f;

    /// <summary>Cutscenes switch the music off for effect. It comes back when a scene loads.</summary>
    public bool MusicOn { get; set; } = true;

    AudioSource music, sfx, voice;
    AudioClip jump, shurikenThrow, hit, pickup, stomp, win, lose, click, blip, theme;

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
        stomp = Load("stomp"); win = Load("win"); lose = Load("lose"); click = Load("click"); blip = Load("blip");
        music.clip = theme = Load("ninja_action_loop");
        music.loop = true;
        music.volume = musicVolume;
        music.Play();
    }

    void OnDestroy() { if (I == this) I = null; }

    void Update()
    {
        float target = !MusicOn ? 0f : (music.clip == theme ? musicVolume : trackVolume) * (voice.isPlaying ? duckScale : 1f);
        music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * .5f);
    }

    /// <summary>Switches the looping music and fades it in. Pass nothing for the main theme.</summary>
    public void PlayTrack(AudioClip clip = null)
    {
        MusicOn = true;
        if (!clip) clip = theme;
        if (music.clip == clip) return;
        music.clip = clip;
        music.volume = 0f;
        music.Play();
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
    public void PlayBlip() { Play(blip, .5f); }
    public void PlayClip(AudioClip clip) { Play(clip); }

    public void PlayVoice(AudioClip clip)
    {
        voice.Stop();
        if (!clip) return;
        voice.clip = clip;
        voice.Play();
    }
}
