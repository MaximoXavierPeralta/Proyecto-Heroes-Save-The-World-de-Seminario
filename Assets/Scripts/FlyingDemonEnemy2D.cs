using UnityEngine;

public class FlyingDemonEnemy2D : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3.2f;
    [SerializeField] private float hoverHeight = 1.05f;
    [SerializeField] private float preferredRange = 4.5f;
    [SerializeField] private float meleeRange = 1.65f;
    [SerializeField] private float screenEdgeMargin = 0.6f;
    [SerializeField] private float attackInterval = 2.2f;
    [SerializeField] private float initialAttackDelay = 0.9f;
    [SerializeField] private float projectileSpeed = 6.4f;
    [SerializeField] private int projectileDamage = 12;
    [SerializeField] private int meleeDamage = 16;
    [SerializeField] private float animationFramesPerSecond = 10f;
    [SerializeField] private float deathAnimationDuration = 0.8f;

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private CombatHealth2D health;
    private Transform player;
    private CombatHealth2D playerHealth;
    private Sprite[] idleFrames = new Sprite[0];
    private Sprite[] flyingFrames = new Sprite[0];
    private Sprite[] attackFrames = new Sprite[0];
    private Sprite[] hurtFrames = new Sprite[0];
    private Sprite[] deathFrames = new Sprite[0];
    private Sprite projectileSprite;
    private float groundY;
    private float bobPhase;
    private float attackTimer;
    private float attackDuration;
    private float nextAttackTime;
    private float hurtTimer;
    private float deathTimer;
    private int facingDirection = -1;
    private bool isAttacking;
    private bool attackTriggered;
    private bool isDead;
    private bool initialized;

    public bool IsDead { get { return isDead; } }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<CombatHealth2D>();

        idleFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip("CombatAssets/FlyingDemon/IDLE", 79, 69, 64f);
        flyingFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip("CombatAssets/FlyingDemon/FLYING", 79, 69, 64f);
        attackFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip("CombatAssets/FlyingDemon/ATTACK", 79, 69, 64f);
        hurtFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip("CombatAssets/FlyingDemon/HURT", 79, 69, 64f);
        deathFrames = CombatAssetLoader.LoadTrimmedHorizontalStrip("CombatAssets/FlyingDemon/DEATH", 79, 69, 64f);
        LoadProjectileSprite();

        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        if (spriteRenderer != null && idleFrames.Length > 0)
        {
            spriteRenderer.sprite = idleFrames[0];
        }
    }

    public void Initialize(Transform target, CombatHealth2D targetHealth, float floorHeight, float staggerDelay)
    {
        player = target;
        playerHealth = targetHealth;
        groundY = floorHeight;
        bobPhase = staggerDelay * 2.1f;
        nextAttackTime = Time.time + initialAttackDelay + staggerDelay;
        initialized = true;

        if (body != null)
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
            body.position = new Vector2(transform.position.x, groundY + hoverHeight);
            body.simulated = true;
        }

        if (bodyCollider != null)
        {
            bodyCollider.enabled = true;
            Collider2D playerCollider = player != null ? player.GetComponent<Collider2D>() : null;
            if (playerCollider != null)
            {
                Physics2D.IgnoreCollision(bodyCollider, playerCollider, true);
            }
        }
    }

    private void FixedUpdate()
    {
        if (!initialized || body == null || isDead)
        {
            return;
        }

        bobPhase += Time.fixedDeltaTime * 3.2f;
        float targetY = groundY + hoverHeight + Mathf.Sin(bobPhase) * 0.22f;
        float verticalVel = (targetY - body.position.y) * 5f;

        if (isAttacking || hurtTimer > 0f || player == null || playerHealth == null || playerHealth.IsDead)
        {
            body.linearVelocity = new Vector2(0f, verticalVel);
            return;
        }

        float dx = player.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.05f)
        {
            FaceDirection(dx);
        }

        float dist = Mathf.Abs(dx);
        float vx = 0f;
        if (dist > preferredRange + 0.6f)
        {
            vx = facingDirection * moveSpeed;
        }
        else if (dist < preferredRange - 1.6f && dist > meleeRange)
        {
            vx = -facingDirection * (moveSpeed * 0.55f);
        }

        vx = ClampHorizontalVelocity(vx);
        body.linearVelocity = new Vector2(vx, verticalVel);
    }

    private float ClampHorizontalVelocity(float vx)
    {
        Camera camera = Camera.main;
        if (camera == null || !camera.orthographic)
        {
            return vx;
        }

        float halfWidth = camera.orthographicSize * camera.aspect;
        float minX = camera.transform.position.x - halfWidth + screenEdgeMargin;
        float maxX = camera.transform.position.x + halfWidth - screenEdgeMargin;
        if (minX > maxX)
        {
            return vx;
        }

        float currentX = body.position.x;
        if (currentX <= minX && vx < 0f)
        {
            return 0f;
        }

        if (currentX >= maxX && vx > 0f)
        {
            return 0f;
        }

        float clampedX = Mathf.Clamp(currentX, minX, maxX);
        if (!Mathf.Approximately(clampedX, currentX))
        {
            Vector2 position = body.position;
            position.x = clampedX;
            body.position = position;
        }

        return vx;
    }

    private void Update()
    {
        if (!initialized)
        {
            return;
        }

        if (isDead)
        {
            UpdateDeathAnimation();
            return;
        }

        if (isAttacking)
        {
            UpdateAttackAnimation();
            return;
        }

        if (hurtTimer > 0f)
        {
            hurtTimer -= Time.deltaTime;
            if (hurtFrames.Length > 0)
            {
                float elapsed = Mathf.Max(0f, (hurtFrames.Length / animationFramesPerSecond) - hurtTimer);
                int frame = Mathf.FloorToInt(elapsed * animationFramesPerSecond);
                SetFrame(hurtFrames, Mathf.Clamp(frame, 0, hurtFrames.Length - 1));
            }
            return;
        }

        if (player != null && playerHealth != null && !playerHealth.IsDead && Time.time >= nextAttackTime)
        {
            BeginAttack();
            return;
        }

        Sprite[] moveFrames = flyingFrames.Length > 0 ? flyingFrames : idleFrames;
        if (moveFrames.Length > 0)
        {
            int frame = Mathf.FloorToInt(Time.time * animationFramesPerSecond) % moveFrames.Length;
            SetFrame(moveFrames, frame);
        }
    }

    private void BeginAttack()
    {
        if (attackFrames.Length == 0)
        {
            return;
        }

        if (player != null)
        {
            FaceDirection(player.position.x - transform.position.x);
        }

        isAttacking = true;
        attackTriggered = false;
        attackTimer = 0f;
        attackDuration = attackFrames.Length / animationFramesPerSecond;
        GameAudio.PlaySfx(GameAudio.DemonAttack, 0.7f);
    }

    private void UpdateAttackAnimation()
    {
        attackTimer += Time.deltaTime;
        int frame = Mathf.FloorToInt(attackTimer * animationFramesPerSecond);
        SetFrame(attackFrames, Mathf.Min(frame, attackFrames.Length - 1));

        if (!attackTriggered && frame >= 4)
        {
            attackTriggered = true;
            ExecuteAttack();
        }

        if (attackTimer >= attackDuration)
        {
            isAttacking = false;
            nextAttackTime = Time.time + attackInterval;
        }
    }

    private void ExecuteAttack()
    {
        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            return;
        }

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        if (dx <= meleeRange && dy <= 2.1f)
        {
            Vector2 knockback = new Vector2(facingDirection * 3.2f, 2.0f);
            playerHealth.ApplyDamage(meleeDamage, knockback, 0.16f);
            return;
        }

        if (projectileSprite == null)
        {
            return;
        }

        Vector3 spawnPos = transform.position + new Vector3(facingDirection * 0.65f, 0.2f, 0f);
        Vector2 targetCenter = (Vector2)player.position + Vector2.up * 0.75f;
        Vector2 dir = targetCenter - (Vector2)spawnPos;
        if (dir.sqrMagnitude < 0.001f)
        {
            dir = new Vector2(facingDirection, 0f);
        }

        GameObject projObj = new GameObject("FlyingDemonFireball");
        projObj.transform.position = spawnPos;
        FlyingDemonProjectile2D proj = projObj.AddComponent<FlyingDemonProjectile2D>();
        proj.Initialize(projectileSprite, dir, projectileSpeed, projectileDamage, player, playerHealth);
    }

    private void OnDamaged(int damage)
    {
        if (isDead)
        {
            return;
        }

        isAttacking = false;
        hurtTimer = hurtFrames.Length > 0 ? hurtFrames.Length / animationFramesPerSecond : 0.2f;
    }

    private void OnDied()
    {
        isDead = true;
        isAttacking = false;
        hurtTimer = 0f;
        deathTimer = 0f;
        GameAudio.PlaySfx(GameAudio.DemonDeath, 0.7f);

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
    }

    private void UpdateDeathAnimation()
    {
        if (deathFrames.Length == 0)
        {
            Destroy(gameObject);
            return;
        }

        deathTimer += Time.deltaTime;
        int frame = Mathf.FloorToInt(deathTimer / Mathf.Max(0.01f, deathAnimationDuration) * deathFrames.Length);
        if (frame >= deathFrames.Length)
        {
            Destroy(gameObject);
            return;
        }

        SetFrame(deathFrames, frame);
    }

    private void FaceDirection(float horizontalDistance)
    {
        if (Mathf.Abs(horizontalDistance) < 0.001f)
        {
            return;
        }

        facingDirection = horizontalDistance < 0f ? -1 : 1;
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingDirection > 0;
        }
    }

    private void LoadProjectileSprite()
    {
        Texture2D tex = Resources.Load<Texture2D>("CombatAssets/FlyingDemon/projectile");
        if (tex == null)
        {
            return;
        }

        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        projectileSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            48f);
    }

    private void SetFrame(Sprite[] frames, int frame)
    {
        if (spriteRenderer != null && frames != null && frames.Length > 0)
        {
            Sprite s = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            if (s != null)
            {
                spriteRenderer.sprite = s;
            }
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
    }
}
