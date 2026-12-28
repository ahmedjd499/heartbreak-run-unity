using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>Shared particles, floating text, camera shake and hit-stop, all in the game palette.</summary>
public sealed class Fx : MonoBehaviour
{
    public static readonly Color Red = new Color32(0xE5, 0x38, 0x3B, 255), Gold = new Color32(0xFF, 0xC8, 0x57, 255),
        Coral = new Color32(0xFF, 0x6B, 0x8A, 255), Cyan = new Color32(0x2E, 0xC4, 0xF0, 255),
        Steel = new Color32(0xC9, 0xD8, 0xEA, 255), Violet = new Color32(0x9A, 0x6A, 0xDC, 255), Cream = new Color32(0xFF, 0xF4, 0xE0, 255);

    public static Fx I { get; private set; }

    public ParticleSystem burst, dust;
    public CinemachineImpulseSource impulse;
    public FloatingText textPrefab;

    void Awake() { if (I == null) I = this; }
    void OnDestroy() { if (I == this) I = null; }

    public void Burst(Vector3 position, Color color, int count)
    {
        burst.Emit(new ParticleSystem.EmitParams { position = position, startColor = color, applyShapeToPosition = true }, count);
    }

    public void Confetti(Vector3 position)
    {
        Burst(position, Gold, 16);
        Burst(position, Coral, 16);
        Burst(position, Cyan, 12);
    }

    public void Dust(Vector3 position)
    {
        dust.Emit(new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true }, 5);
    }

    public void Text(Vector3 position, string message, Color color) { Instantiate(textPrefab, position, Quaternion.identity).Show(message, color); }
    public void Shake(float force) { impulse.GenerateImpulse(force); }
    public void HitStop() { if (Time.timeScale == 1f) StartCoroutine(HitStopRoutine()); }

    static IEnumerator HitStopRoutine()
    {
        Time.timeScale = .05f;
        yield return new WaitForSecondsRealtime(.06f);
        if (Time.timeScale == .05f) Time.timeScale = 1f; // leave a pause alone
    }
}
