/// <summary>State written by the on-screen buttons and read next to the keyboard by PlayerController.</summary>
public static class MobileInput
{
    static bool left, right, jumpPressed, jumpReleased, throwPressed;

    public static float Horizontal { get { return (right ? 1f : 0f) - (left ? 1f : 0f); } }

    public static void SetLeft(bool down) { left = down; }
    public static void SetRight(bool down) { right = down; }
    public static void PressJump() { jumpPressed = true; jumpReleased = false; }
    public static void ReleaseJump() { jumpReleased = true; }
    public static void PressThrow() { throwPressed = true; }

    public static bool TakeJumpPress() { return Take(ref jumpPressed); }
    public static bool TakeJumpRelease() { return Take(ref jumpReleased); }
    public static bool TakeThrow() { return Take(ref throwPressed); }

    public static void Reset() { left = right = jumpPressed = jumpReleased = throwPressed = false; }

    static bool Take(ref bool flag) { bool value = flag; flag = false; return value; }
}
