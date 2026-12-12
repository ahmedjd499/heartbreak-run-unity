using TMPro;
using UnityEngine;

/// <summary>Title screen button that switches between English and Tunisian. It shows the language you would switch to. L does the same.</summary>
public class LanguageButton : MonoBehaviour
{
    public TMP_Text label;

    /// <summary>True while the pointer is on the button, so the click does not also start the game.</summary>
    public bool UnderPointer { get { return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Input.mousePosition); } }

    void Start() { Loc.Put(label, Loc.Tunisian ? "ENGLISH" : "تونسي"); }
    void Update() { if (Input.GetKeyDown(KeyCode.L)) Switch(); }

    public void Switch()
    {
        if (GameManager.I.Loading) return;
        AudioService.I.PlayClick();
        Loc.Tunisian = !Loc.Tunisian;
        GameManager.I.StartNewGame(); // reloads the title in the other language
    }
}
