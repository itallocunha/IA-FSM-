using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile2D : MonoBehaviour
{
    Rigidbody2D rb;
    float damage;
    float life;
    bool inited = false;

    public void Init(Vector2 dir, float speed, float damage, float lifetime)
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.linearVelocity = dir.normalized * speed;

        this.damage = damage;
        this.life = lifetime;
        inited = true;

        gameObject.SetActive(true);
        CancelInvoke(nameof(SelfDestruct));
        Invoke(nameof(SelfDestruct), life);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        var col = GetComponent<Collider2D>();
        col.isTrigger = true; // usamos trigger para simplificar
    }

    void OnEnable()
    {
        if (!inited) return;
        CancelInvoke(nameof(SelfDestruct));
        Invoke(nameof(SelfDestruct), life);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // inimigos comuns
        var inimigo = other.GetComponentInParent<guardiao2d_noob>();
        if (inimigo != null)
        {
            Vector2 push = rb != null ? rb.linearVelocity.normalized : Vector2.zero;
            inimigo.ReceberDano(damage, push);
            SelfDestruct();
            return;
        }

        // CHEFÃO
        var boss = other.GetComponentInParent<chefao2d_noob>();
        if (boss != null)
        {
            Vector2 push = rb != null ? rb.linearVelocity.normalized : Vector2.zero;
            boss.ReceberDano(damage, push);
            SelfDestruct();
            return;
        }

        // bateu em algo sólido (parede etc.)
        if (!other.isTrigger)
            SelfDestruct();
    }


    void SelfDestruct()
    {
        Destroy(gameObject);
    }
}
