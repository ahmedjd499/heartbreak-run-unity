using UnityEngine;
using UnityEngine.EventSystems;

public class MobileButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum Action { Left, Right, Jump, Throw }
    public Action action;

    public void OnPointerDown(PointerEventData e) { Set(true); }
    public void OnPointerUp(PointerEventData e) { Set(false); }
    void OnDisable() { Set(false); }

    void Set(bool down)
    {
        transform.localScale = Vector3.one * (down ? .9f : 1f);
        switch (action)
        {
            case Action.Left: MobileInput.SetLeft(down); break;
            case Action.Right: MobileInput.SetRight(down); break;
            case Action.Jump: if (down) MobileInput.PressJump(); else MobileInput.ReleaseJump(); break;
            case Action.Throw: if (down) MobileInput.PressThrow(); break;
        }
    }
}
