using UnityEngine;

public class FlyingDemonProjectile2D : MonoBehaviour
{
    private Vector2 velocity;
    private int damage;
    private float hitRadius;
    private float maxLifetime;
    private float elapsed;
    private Transform playerTransform;
    private CombatHealth2D playerHealth;
    private SpriteRenderer spriteRenderer;
    private Sprite ownedSprite;

    public void Initialize(
        Sprite projectileSprite,
        Vector2 direction,
        float speed,
        int projectileDamage,
        Transform target,
        CombatHealth2D targetHealth)
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        ownedSprite = projectileSprite;
        spriteRenderer.sprite = projectileSprite;
        spriteRenderer.sortingOrder = 5;
        spriteRenderer.flipX = direction.x > 0f;

        float angle = Mathf.Atan2(direction.y, Mathf.Abs(direction.x)) * Mathf.Rad2Deg;
        if (direction.x < 0f)
        {
            angle = -angle;
        }
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        transform.localScale = new Vector3(1.8f, 1.8f, 1f);

        velocity = direction.normalized * speed;
        damage = projectileDamage;
        hitRadius = 0.65f;
        maxLifetime = 4f;
        playerTransform = target;
        playerHealth = targetHealth;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        elapsed += dt;
        if (elapsed >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(velocity * dt);

        if (playerTransform == null || playerHealth == null || playerHealth.IsDead)
        {
            return;
        }

        Vector2 playerCenter = (Vector2)playerTransform.position + Vector2.up * 0.75f;
        if (Vector2.Distance(transform.position, playerCenter) <= hitRadius)
        {
            Vector2 knockback = new Vector2(velocity.x >= 0f ? 2.6f : -2.6f, 1.8f);
            playerHealth.ApplyDamage(damage, knockback, 0.14f);
            Destroy(gameObject);
        }
    }
}
