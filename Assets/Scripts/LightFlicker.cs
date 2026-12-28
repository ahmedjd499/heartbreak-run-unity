using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Light2D))]
public class LightFlicker : MonoBehaviour
{
    public float amount = .25f, speed = 4f;
    public Transform flame;
    Light2D source;
    float intensity;

    void Awake() { source = GetComponent<Light2D>(); intensity = source.intensity; }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * speed, transform.position.x) * 2f - 1f;
        source.intensity = intensity * (1f + n * amount);
        if (flame) flame.localScale = new Vector3(1f - n * .12f, 1f + n * .2f, 1f);
    }
}
