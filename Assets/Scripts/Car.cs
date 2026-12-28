using UnityEngine;

/// <summary>Spins the wheels, shakes the body and kicks up dust from how fast the car is being moved.</summary>
public class Car : MonoBehaviour
{
    public Transform body;
    public Transform[] wheels;
    public float wheelRadius = .5f;

    float lastX, lastSpeed, tilt, dust;

    void Start() { lastX = transform.position.x; }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        float dx = transform.position.x - lastX, speed = dx / Time.deltaTime;
        lastX = transform.position.x;
        foreach (var w in wheels) w.Rotate(0f, 0f, -dx / wheelRadius * Mathf.Rad2Deg);

        // Nose down when braking, up when pulling away.
        tilt = Mathf.Lerp(tilt, Mathf.Clamp((speed - lastSpeed) / Time.deltaTime * .12f, -4f, 4f), 8f * Time.deltaTime);
        lastSpeed = speed;
        body.localEulerAngles = new Vector3(0f, 0f, tilt);
        body.localPosition = new Vector3(0f, .012f * Mathf.Sin(Time.time * 45f), 0f);

        dust -= Mathf.Abs(dx);
        if (dust > 0f) return;
        dust = .7f;
        foreach (var w in wheels) Fx.I.Dust(new Vector3(w.position.x, transform.position.y + .1f));
    }
}
