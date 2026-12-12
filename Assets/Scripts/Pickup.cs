using UnityEngine;

/// <summary>Hearts are worth score, bundles refill shurikens, keys open the Level 3 gate.</summary>
public class Pickup : MonoBehaviour
{
    public enum Kind { Heart, Ammo, Key }
    public Kind kind;
    public Transform visual;

    bool taken;
    float phase;

    void Start() { phase = transform.position.x; }
    void Update() { visual.localPosition = Vector3.up * (.1f * Mathf.Sin(Time.time * 3f + phase)); }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (taken || !c.CompareTag("Player")) return;
        taken = true;
        var g = GameManager.I;
        string label;
        Color color;
        if (kind == Kind.Heart) { g.AddScore(10); label = "+10"; color = Fx.Coral; }
        else if (kind == Kind.Ammo) { g.ammo += 4; label = "+4"; color = Fx.Cyan; }
        else { g.keysGot++; g.AddScore(25); label = Loc.T("KEY {0}/{1}", g.keysGot, g.keysNeeded); color = Fx.Gold; }
        AudioService.I.PlayPickup();
        Fx.I.Burst(transform.position, color, 10);
        Fx.I.Text(transform.position + Vector3.up * .5f, label, color);
        Destroy(gameObject);
    }
}
