using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Final title, the score counting up and a restart. Switched on by the ending cutscene.</summary>
public class EndingScreen : MonoBehaviour
{
    public TMP_Text scoreText;
    public CanvasGroup group, prompt;

    IEnumerator Start()
    {
        prompt.alpha = group.alpha = 0f;
        scoreText.text = "0";
        for (; group.alpha < 1f; group.alpha += Time.deltaTime / .6f) yield return null;
        int final = GameManager.I.score;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
        {
            scoreText.text = Mathf.RoundToInt(final * (1f - (1f - t) * (1f - t))).ToString();
            yield return null;
        }
        scoreText.text = final.ToString();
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
        GameManager.I.StartNewGame();
    }
}
