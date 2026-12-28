using UnityEngine;

/// <summary>Escape or the pause button. The buttons call the public methods.</summary>
public class PauseMenu : MonoBehaviour
{
    public GameObject panel;

    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Toggle(); }

    public void Toggle()
    {
        if (GameManager.I.Loading) return;
        bool pause = !panel.activeSelf;
        panel.SetActive(pause);
        Time.timeScale = pause ? 0f : 1f;
        AudioService.I.PlayClick();
    }

    public void Restart() { AudioService.I.PlayClick(); GameManager.I.Retry(); }
    public void QuitToTitle() { AudioService.I.PlayClick(); GameManager.I.StartNewGame(); }
}
