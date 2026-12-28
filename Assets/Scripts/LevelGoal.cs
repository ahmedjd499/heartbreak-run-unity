using System.Collections;
using UnityEngine;

/// <summary>The gate. Opens once the keys are collected and the boss, if any, is beaten.</summary>
public class LevelGoal : MonoBehaviour
{
    public int keysNeeded;
    public Boss boss;
    public GameObject lockedVisual, openVisual;

    bool done;
    float nextHint;

    public bool Open { get { return GameManager.I.keysGot >= keysNeeded && !boss; } }

    void Start() { GameManager.I.keysNeeded = keysNeeded; }

    void Update() { bool open = Open; lockedVisual.SetActive(!open); openVisual.SetActive(open); }

    void OnTriggerStay2D(Collider2D c)
    {
        if (done || !c.CompareTag("Player") || GameManager.I.Loading) return;
        if (Open) { done = true; StartCoroutine(Finish(c.GetComponent<PlayerController>())); }
        else if (Time.time > nextHint)
        {
            nextHint = Time.time + 2f;
            Fx.I.Text(transform.position + Vector3.up * 2.3f, boss ? Loc.T("DEFEAT THE KIDNAPPER") : Loc.T("FIND {0} MORE", keysNeeded - GameManager.I.keysGot), Fx.Gold);
        }
    }

    IEnumerator Finish(PlayerController player)
    {
        player.controlEnabled = false;
        GameManager.I.AddScore(100);
        AudioService.I.PlayWin();
        Fx.I.Confetti(transform.position + Vector3.up);
        Fx.I.Text(transform.position + Vector3.up * 2.3f, "+100", Fx.Gold);
        if (Hud.I) Hud.I.Banner("LEVEL CLEAR", "");
        yield return new WaitForSeconds(1.4f);
        GameManager.I.NextLevel();
    }
}
