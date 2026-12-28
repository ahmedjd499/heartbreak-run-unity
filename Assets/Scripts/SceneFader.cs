using System.Collections;
using UnityEngine;

/// <summary>Full-screen fade between scenes. Runs on unscaled time so it also works while paused.</summary>
public sealed class SceneFader : MonoBehaviour
{
    public CanvasGroup overlay;
    public float duration = .3f;

    public IEnumerator Fade(float from, float to)
    {
        overlay.blocksRaycasts = to > .5f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            overlay.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        overlay.alpha = to;
    }
}
