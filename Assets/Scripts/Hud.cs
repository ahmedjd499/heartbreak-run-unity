using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Health, score, ammo, keys, boss health and the level banner, read from GameManager.</summary>
public class Hud : MonoBehaviour
{
    public static Hud I { get; private set; }

    public Image[] hearts;
    public Sprite heartFull, heartEmpty;
    public TMP_Text score, ammo, keys, objective, bannerTitle, bannerBody;
    public GameObject keysGroup, bossGroup;
    public Image bossFill;
    public CanvasGroup banner;
    public Boss boss;
    public string title, body, goal;

    float shownScore;
    int lastHp, lastAmmo;
    Coroutine running;

    void Awake() { I = this; }
    void OnDestroy() { if (I == this) I = null; }

    void Start()
    {
        shownScore = GameManager.I.score;
        lastHp = GameManager.I.hp;
        lastAmmo = GameManager.I.ammo;
        Loc.Put(objective, Loc.T(goal));
        Banner(title, body);
    }

    void Update()
    {
        var g = GameManager.I;
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].sprite = i < g.hp ? heartFull : heartEmpty;
            Settle(hearts[i].transform);
        }
        if (g.hp < lastHp && g.hp >= 0) hearts[g.hp].transform.localScale = Vector3.one * 1.6f;
        lastHp = g.hp;

        shownScore = Mathf.MoveTowards(shownScore, g.score, Time.unscaledDeltaTime * Mathf.Max(120f, Mathf.Abs(g.score - shownScore) * 5f));
        score.text = Mathf.RoundToInt(shownScore).ToString("00000");

        ammo.text = "x" + g.ammo;
        ammo.color = g.ammo == 0 ? Fx.Red : Fx.Cream;
        if (g.ammo != lastAmmo) ammo.transform.localScale = Vector3.one * 1.35f;
        lastAmmo = g.ammo;
        Settle(ammo.transform);

        keysGroup.SetActive(g.keysNeeded > 0);
        keys.text = g.keysGot + "/" + g.keysNeeded;

        bool showBoss = boss && boss.Awoken;
        bossGroup.SetActive(showBoss);
        if (showBoss) bossFill.fillAmount = Mathf.MoveTowards(bossFill.fillAmount, (float)boss.Hp / boss.maxHp, Time.unscaledDeltaTime);
    }

    static void Settle(Transform t) { t.localScale = Vector3.Lerp(t.localScale, Vector3.one, 10f * Time.unscaledDeltaTime); }

    public void Banner(string heading, string text)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(BannerRoutine(heading, text));
    }

    IEnumerator BannerRoutine(string heading, string text)
    {
        Loc.Put(bannerTitle, Loc.T(heading));
        Loc.Put(bannerBody, Loc.T(text));
        for (float t = 0f; t < 1f; t += Time.deltaTime / .35f)
        {
            banner.alpha = t;
            float s = t - 1f;
            banner.transform.localScale = Vector3.one * (1f + 2.7f * s * s * s + 1.7f * s * s); // ease out with overshoot
            yield return null;
        }
        banner.alpha = 1f;
        banner.transform.localScale = Vector3.one;
        yield return new WaitForSeconds(1.8f);
        for (float t = 1f; t > 0f; t -= Time.deltaTime / .3f) { banner.alpha = t; yield return null; }
        banner.alpha = 0f;
    }
}
