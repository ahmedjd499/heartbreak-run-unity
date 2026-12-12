using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>"Lina is safe", her last line, the final score and a restart.</summary>
public class EndingScreen : MonoBehaviour
{
    public AudioClip voice;
    public TMP_Text scoreText;
    public CanvasGroup prompt;
    public Transform heartsAt;

    IEnumerator Start()
    {
        prompt.alpha = 0f;
        scoreText.text = "0";
        yield return new WaitForSeconds(.5f);
        AudioService.I.PlayVoice(voice);
        int final = GameManager.I.score;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
        {
            scoreText.text = Mathf.RoundToInt(final * (1f - (1f - t) * (1f - t))).ToString();
            yield return null;
        }
        scoreText.text = final.ToString();
        Fx.I.Confetti(heartsAt.position);
        while (!GameManager.I.Loading)
        {
            prompt.alpha = .75f + .25f * Mathf.Sin(Time.time * 4f);
            if (Input.GetButtonDown("Submit")) PlayAgain();
            yield return null;
        }
    }

    public void PlayAgain()
    {
        AudioService.I.PlayClick();
        AudioService.I.PlayVoice(null);
        GameManager.I.StartNewGame();
    }
}
