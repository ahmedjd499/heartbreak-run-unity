using UnityEngine;

/// <summary>Background layer that follows part of the camera's movement. Far layers use a higher factor.</summary>
[DefaultExecutionOrder(1000)] // after Cinemachine has moved the camera
public class Parallax : MonoBehaviour
{
    public Transform cam;
    public float factor = .3f, drift;
    float startX;

    void Start() { startX = transform.position.x; }

    void LateUpdate()
    {
        startX += drift * Time.deltaTime;
        transform.position = new Vector3(startX + cam.position.x * factor, transform.position.y, transform.position.z);
    }
}
