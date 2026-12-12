using UnityEngine;

/// <summary>Turns a cutscene actor toward the direction it is moving in.</summary>
public class FaceMovement : MonoBehaviour
{
    float lastX;

    void Start() { lastX = transform.position.x; }

    void LateUpdate()
    {
        float dx = transform.position.x - lastX;
        lastX = transform.position.x;
        if (Mathf.Abs(dx) > .001f) transform.localScale = new Vector3(dx > 0f ? 1f : -1f, 1f, 1f);
    }
}
