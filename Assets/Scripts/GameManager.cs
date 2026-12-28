using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns the run state (score, health, ammo, keys) and every scene change. Survives scene loads.</summary>
public sealed class GameManager : MonoBehaviour
{
    public const int MaxHp = 3, StartAmmo = 8;
    public static GameManager I { get; private set; }

    public int score, hp = MaxHp, ammo = StartAmmo, keysGot, keysNeeded;
    public SceneFader fader;
    public bool Loading { get; private set; }

    int levelStartScore;

    void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (I != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        I = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hp = MaxHp; ammo = StartAmmo; keysGot = 0; keysNeeded = 0;
        levelStartScore = score;
        Time.timeScale = 1f;
        MobileInput.Reset();
        Loc.TranslateScene();
        if (AudioService.I) AudioService.I.PlayTrack();
        Loading = false;
        if (fader) StartCoroutine(fader.Fade(1f, 0f));
    }

    public void AddScore(int amount) { score += amount; }
    public void NextLevel() { Load(SceneManager.GetActiveScene().buildIndex + 1); }

    /// <summary>Restarts the level with the score it started with, so retries can't farm points.</summary>
    public void Retry() { if (!Loading) score = levelStartScore; Load(SceneManager.GetActiveScene().buildIndex); }
    public void StartNewGame() { if (!Loading) score = 0; Load(0); }

    public void Load(int buildIndex) { if (!Loading) StartCoroutine(LoadRoutine(buildIndex)); }
    public void Load(string sceneName) { Load(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + sceneName + ".unity")); }

    IEnumerator LoadRoutine(int buildIndex)
    {
        Loading = true;
        if (fader) yield return fader.Fade(0f, 1f);
        SceneManager.LoadScene(buildIndex);
    }
}
