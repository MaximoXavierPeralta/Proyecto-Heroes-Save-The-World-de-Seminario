using System;
using UnityEngine;

public class CombatHealth2D : MonoBehaviour, IDamageable2D
{
    [SerializeField] private int maxHealth = 200;
    [SerializeField] private bool isPlayer;
    [SerializeField] private float playerDamageCooldown = 0.45f;
    [SerializeField] private float bossDamageCooldown = 0.08f;
    [SerializeField] private float damageFlashDuration = 0.22f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private PlayerController2D playerController;
    private Color originalColor = Color.white;
    private float nextDamageTime;
    private float flashEndTime;
    private bool isFlashing;

    public int CurrentHealth { get; private set; }
    public int MaxHealth { get { return maxHealth; } }
    public bool IsDead { get; private set; }

    public event Action<int, int> HealthChanged;
    public event Action<int> Damaged;
    public event Action Died;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerController = GetComponent<PlayerController2D>();
        CurrentHealth = Mathf.Max(1, maxHealth);

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void Update()
    {
        if (!isFlashing || spriteRenderer == null)
        {
            return;
        }

        if (Time.time >= flashEndTime)
        {
            spriteRenderer.color = originalColor;
            isFlashing = false;
            return;
        }

        bool showFlash = Mathf.Repeat(Time.time * 24f, 1f) < 0.5f;
        spriteRenderer.color = showFlash
            ? new Color(1f, 0.22f, 0.22f, originalColor.a)
            : originalColor;
    }

    public void Configure(int health, bool player)
    {
        maxHealth = Mathf.Max(1, health);
        isPlayer = player;
        CurrentHealth = maxHealth;
        IsDead = false;
        nextDamageTime = 0f;
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int damage)
    {
        ApplyDamage(damage, Vector2.zero, 0f);
    }

    public void ApplyDamage(int damage, Vector2 knockback, float stunDuration)
    {
        if (IsDead || damage <= 0 || Time.time < nextDamageTime)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        nextDamageTime = Time.time + (isPlayer ? playerDamageCooldown : bossDamageCooldown);

        if (spriteRenderer != null)
        {
            flashEndTime = Time.time + damageFlashDuration;
            isFlashing = true;
        }

        if (isPlayer && knockback.sqrMagnitude > 0f)
        {
            if (playerController != null)
            {
                playerController.ApplyHitReaction(knockback, stunDuration);
            }
            else if (body != null)
            {
                body.linearVelocity = knockback;
            }
        }

        IsDead = CurrentHealth == 0;
        if (isPlayer && playerController != null)
        {
            if (IsDead)
            {
                playerController.PlayDeathAnimation();
            }
            else
            {
                playerController.PlayHurtAnimation();
            }
        }

        if (isPlayer)
        {
            GameAudio.PlaySfx(GameAudio.PlayerHurt, 0.8f);
        }

        Damaged?.Invoke(damage);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (IsDead)
        {
            if (isPlayer)
            {
                if (body != null)
                {
                    body.linearVelocity = Vector2.zero;
                }

            }

            Died?.Invoke();
        }
    }
}
