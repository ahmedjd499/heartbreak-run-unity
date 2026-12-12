using UnityEngine;

/// <summary>Shows the touch buttons on phones, or as soon as a touch is seen on any other device.</summary>
public class MobileControls : MonoBehaviour
{
    public GameObject buttons;

    void Start() { buttons.SetActive(Application.isMobilePlatform); }
    void Update() { if (!buttons.activeSelf && Input.touchCount > 0) buttons.SetActive(true); }
}
