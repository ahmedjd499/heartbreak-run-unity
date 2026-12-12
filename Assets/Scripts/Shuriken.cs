using UnityEngine;

public class Shuriken : MonoBehaviour
{
    public float speed = 14f, spin = 720f, life = 1.5f;
    int dir = 1;
    bool used;

    public void Launch(int direction) { dir = direction; Destroy(gameObject, life); }

    void Update()
    {
        transform.Translate(Vector2.right * (dir * speed * Time.deltaTime), Space.World);
        transform.Rotate(0f, 0f, -spin * dir * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        if (used) return;
        bool enemy = c.CompareTag("Enemy");
        if (!enemy && c.gameObject.layer != LayerMask.NameToLayer("Ground")) return;
        used = true;
        if (enemy) { c.GetComponent<Enemy>().TakeHit(75); AudioService.I.PlayHit(); }
        else Fx.I.Burst(transform.position, Fx.Steel, 5);
        Destroy(gameObject);
    }
}
