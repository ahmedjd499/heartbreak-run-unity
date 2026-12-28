using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    public TextMeshPro label;
    public float life = .9f, rise = 1f;
    float age;

    public void Show(string message, Color color) { Loc.Put(label, message); label.color = color; }

    void Update()
    {
        age += Time.deltaTime / life;
        transform.position += Vector3.up * (rise * Time.deltaTime);
        transform.localScale = Vector3.one * Mathf.Min(1f, age * 8f);
        label.alpha = Mathf.Clamp01(2f - 2f * age);
        if (age >= 1f) Destroy(gameObject);
    }
}
