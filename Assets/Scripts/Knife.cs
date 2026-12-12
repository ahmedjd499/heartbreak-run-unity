using UnityEngine;

public class Knife : MonoBehaviour
{
    public float speed = 8f, life = 3f;
    int dir = 1;

    public void Launch(int direction)
    {
        dir = direction;
        transform.localScale = new Vector3(dir, 1f, 1f);
        Destroy(gameObject, life);
    }

    void Update() { transform.position += Vector3.right * (dir * speed * Time.deltaTime); }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (c.CompareTag("Player")) c.GetComponent<PlayerHealth>().Hurt();
        else if (c.gameObject.layer != LayerMask.NameToLayer("Ground")) return;
        Destroy(gameObject);
    }
}
