using System.Collections;
using UnityEngine;

public class FrostGuardianBoss2D : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2.2f;
    [SerializeField] private float meleeRange = 2.675f;
    [SerializeField] private float leapRange = 7f;
    [SerializeField] private float leapDistance = 5f;
    [SerializeField] private float leapHeight = 2.6f;
    [SerializeField] private float verticalAttackRange = 2.4f;
    [SerializeField] private float animationFramesPerSecond = 12f;
    [SerializeField] private float appearanceDelay = 4f;
    [SerializeField] private float appearanceAnimationDuration = 2.5f;
    [SerializeField] private float appearanceLift = 3f;
    [SerializeField] private float deathAnimationDuration = 3f;
    [SerializeField] private int meleeDamage = 28;
    [SerializeField] private int leapDamage = 40;

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private CombatHealth2D health;
    private Transform player;
    private CombatHealth2D playerHealth;
    private Sprite[] idleFrames;
    private Sprite[] walkFrames;
    private Sprite[] attackFrames;
    private Sprite[] hitFrames;
    private Sprite[] deathFrames;
    private float groundY;
    private float attackTimer;
    private float attackDuration;
    private float attackStartX;
    private float attackTravelDistance;
    private float nextAttackTime;
    private float hitTimer;
    private float deathTimer;
    private float appearanceTimer;
    private Vector3 appearanceStartPosition;
    private Vector3 appearanceBasePosition;
    private Color appearanceColor;
    private int facingDirection = -1;
    private bool isAppeared;
    private bool isAppearing;
    private bool isAttacking;
    private bool isLeapAttack;
    private bool damageApplied;
    private bool isDead;
    private Vector3 fullScale;

    public bool IsAppeared { get { return isAppeared; } }
    public float DeathAnimationDuration { get { return Mathf.Max(0.01f, deathAnimationDuration); } }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<CombatHealth2D>();

        if (body != null)
        {
            // El jefe se reposiciona directamente (body.position) durante la
            // aparicion, el salto y al recibir golpes. Con la interpolacion activa
            // esas escrituras desincronizan el render y el jefe puede desaparecer;
            // por eso se fuerza la interpolacion a None.
            body.interpolation = RigidbodyInterpolation2D.None;
        }

        idleFrames = LoadFrames("idle", "idle_", 6);
        walkFrames = LoadFrames("walk", "walk_", 10);
        attackFrames = LoadFrames("attack", "1_atk_", 14);
        hitFrames = LoadFrames("hit", "take_hit_", 7);
        deathFrames = LoadFrames("death", "death_", 16);

        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        if (idleFrames.Length > 0)
        {
            spriteRenderer.sprite = idleFrames[0];
        }

        fullScale = transform.localScale;
        appearanceColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
    }

    public void Initialize(Transform target, CombatHealth2D targetHealth, float floorHeight)
    {
        player = target;
        playerHealth = targetHealth;
        groundY = floorHeight;

        if (body != null)
        {
            body.gravityScale = 0f;
            body.position = new Vector2(body.position.x, groundY);
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        transform.position = new Vector3(transform.position.x, groundY, transform.position.z);

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        StartCoroutine(AppearAfterDelay());
    }

    private IEnumerator AppearAfterDelay()
    {
        yield return new WaitForSeconds(appearanceDelay);

        if (isDead)
        {
            yield break;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = new Color(
                appearanceColor.r,
                appearanceColor.g,
                appearanceColor.b,
                0f);
        }

        appearanceTimer = 0f;
        appearanceBasePosition = transform.position;
        appearanceStartPosition = appearanceBasePosition + Vector3.up * appearanceLift;
        transform.position = appearanceStartPosition;
        transform.localScale = fullScale * 0.1f;
        isAppearing = true;
        GameAudio.PlayMusic(GameAudio.MusicBossNivel2);
    }

    private void FixedUpdate()
    {
        if (body == null || !isAppeared || isDead)
        {
            return;
        }

        // Durante el ataque o el golpe el jefe fija su velocidad a cero y las
        // paredes de camara (Arena Boundary) dejan de arrastrarlo: al alejarse el
        // jugador la camara lo sigue y el jefe queda fuera de la vista (y del
        // alcance). Se lo mantiene dentro del encuadre a mano.
        KeepInsideCameraView();

        if (isAttacking && isLeapAttack)
        {
            float progress = Mathf.Clamp01(attackTimer / attackDuration);
            Vector2 position = new Vector2(
                attackStartX + facingDirection * attackTravelDistance * progress,
                groundY + Mathf.Sin(progress * Mathf.PI) * leapHeight);
            body.position = position;
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (isAttacking || hitTimer > 0f ||
            player == null || playerHealth == null || playerHealth.IsDead)
        {
            StopHorizontalMovement();
            return;
        }

        float difference = player.position.x - transform.position.x;
        if (Mathf.Abs(difference) > 0.05f)
        {
            FaceDirection(difference);
        }

        if (Mathf.Abs(difference) <= meleeRange)
        {
            StopHorizontalMovement();
            return;
        }

        body.linearVelocity = new Vector2(facingDirection * moveSpeed, 0f);
    }

    private void Update()
    {
        if (isAppearing)
        {
            UpdateAppearanceAnimation();
            return;
        }

        if (!isAppeared)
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

        if (hitTimer > 0f)
        {
            UpdateHitAnimation();
            return;
        }

        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            SetFrame(idleFrames, 0);
            return;
        }

        float horizontalDistance = player.position.x - transform.position.x;
        float distance = Mathf.Abs(horizontalDistance);
        float verticalDistance = Mathf.Abs(player.position.y - groundY);

        if (distance <= meleeRange && verticalDistance <= verticalAttackRange &&
            Time.time >= nextAttackTime)
        {
            BeginAttack(horizontalDistance, false);
            return;
        }

        if (distance > meleeRange && distance <= leapRange &&
            verticalDistance <= verticalAttackRange && Time.time >= nextAttackTime)
        {
            BeginAttack(horizontalDistance, true);
            return;
        }

        if (Mathf.Abs(body.linearVelocity.x) > 0.1f)
        {
            int frame = Mathf.FloorToInt(Time.time * animationFramesPerSecond) % walkFrames.Length;
            SetFrame(walkFrames, frame);
        }
        else
        {
            int frame = Mathf.FloorToInt(Time.time * (animationFramesPerSecond * 0.6f)) % idleFrames.Length;
            SetFrame(idleFrames, frame);
        }
    }

    private void UpdateAppearanceAnimation()
    {
        appearanceTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(
            appearanceTimer / Mathf.Max(0.01f, appearanceAnimationDuration));
        float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);

        transform.position = Vector3.Lerp(
            appearanceStartPosition,
            appearanceBasePosition,
            easedProgress);
        transform.localScale = Vector3.Lerp(fullScale * 0.1f, fullScale, easedProgress);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(
                appearanceColor.r,
                appearanceColor.g,
                appearanceColor.b,
                progress);
        }

        if (progress < 1f)
        {
            return;
        }

        transform.position = appearanceBasePosition;
        transform.localScale = fullScale;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = appearanceColor;
        }

        if (body != null)
        {
            body.position = new Vector2(appearanceBasePosition.x, groundY);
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

        isAppearing = false;
        isAppeared = true;
        nextAttackTime = Time.time + 0.5f;
    }

    private void BeginAttack(float horizontalDistance, bool leap)
    {
        isAttacking = true;
        isLeapAttack = leap;
        damageApplied = false;
        attackTimer = 0f;
        attackStartX = transform.position.x;
        attackDuration = attackFrames.Length / animationFramesPerSecond;
        attackTravelDistance = leap
            ? Mathf.Clamp(Mathf.Abs(horizontalDistance) - meleeRange * 0.65f, 1.5f, leapDistance)
            : 0f;
        FaceDirection(horizontalDistance);
        StopHorizontalMovement();
        GameAudio.PlaySfx(GameAudio.Boss2Attack, 0.9f);
    }

    private void UpdateAttackAnimation()
    {
        attackTimer += Time.deltaTime;
        int frame = Mathf.FloorToInt(attackTimer * animationFramesPerSecond);
        SetFrame(attackFrames, Mathf.Min(frame, attackFrames.Length - 1));

        if (!damageApplied && frame >= 7)
        {
            damageApplied = true;
            ApplyAttackDamage();
        }

        if (attackTimer >= attackDuration)
        {
            if (isLeapAttack && body != null)
            {
                body.position = new Vector2(body.position.x, groundY);
            }

            isAttacking = false;
            nextAttackTime = Time.time + (isLeapAttack ? 1.1f : 0.7f);
        }
    }

    private void ApplyAttackDamage()
    {
        if (playerHealth == null || playerHealth.IsDead || player == null)
        {
            return;
        }

        Vector2 difference = player.position - transform.position;
        if (difference.x * facingDirection < -0.55f)
        {
            return;
        }

        float playerGroundDistance = Mathf.Abs(player.position.y - groundY);
        float horizontalReach = isLeapAttack ? meleeRange + 0.8f : meleeRange + 0.55f;
        if (Mathf.Abs(difference.x) > horizontalReach ||
            playerGroundDistance > verticalAttackRange)
        {
            return;
        }

        int damage = isLeapAttack ? leapDamage : meleeDamage;
        Vector2 knockback = new Vector2(
            facingDirection * (isLeapAttack ? 5.5f : 3.8f),
            isLeapAttack ? 4.6f : 2.4f);
        playerHealth.ApplyDamage(damage, knockback, isLeapAttack ? 0.6f : 0.2f);
    }

    private void OnDamaged(int damage)
    {
        if (isDead || hitFrames.Length == 0)
        {
            return;
        }

        GameAudio.PlaySfx(GameAudio.Boss2Damage, 0.75f);
        isAttacking = false;
        hitTimer = hitFrames.Length / animationFramesPerSecond;
        if (body != null)
        {
            body.position = new Vector2(body.position.x, groundY);
        }

        StopHorizontalMovement();
    }

    private void UpdateHitAnimation()
    {
        hitTimer -= Time.deltaTime;
        float elapsed = hitFrames.Length / animationFramesPerSecond - hitTimer;
        int frame = Mathf.FloorToInt(elapsed * animationFramesPerSecond);
        SetFrame(hitFrames, Mathf.Clamp(frame, 0, hitFrames.Length - 1));
    }

    private void OnDied()
    {
        isDead = true;
        isAppearing = false;
        isAppeared = true;
        isAttacking = false;
        hitTimer = 0f;
        deathTimer = 0f;
        StopHorizontalMovement();
        GameAudio.PlaySfx(GameAudio.Boss2Death, 0.9f);

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (body != null)
        {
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
        int frame = Mathf.FloorToInt(deathTimer / DeathAnimationDuration * deathFrames.Length);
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
        spriteRenderer.flipX = facingDirection > 0;
    }

    private void KeepInsideCameraView()
    {
        if (body == null)
        {
            return;
        }

        Camera viewCamera = Camera.main;
        if (viewCamera == null || !viewCamera.orthographic)
        {
            return;
        }

        // Se conserva la Y actual para no arruinar el arco del salto; solo se
        // corrige la horizontal cuando el jefe queda fuera del encuadre.
        float halfWidth = viewCamera.orthographicSize * viewCamera.aspect;
        float margin = Mathf.Min(1f, halfWidth * 0.25f);
        float cameraX = viewCamera.transform.position.x;
        float clampedX = Mathf.Clamp(
            body.position.x,
            cameraX - halfWidth + margin,
            cameraX + halfWidth - margin);

        if (!Mathf.Approximately(clampedX, body.position.x))
        {
            body.position = new Vector2(clampedX, body.position.y);
        }
    }

    private void StopHorizontalMovement()
    {
        if (body != null)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }
    }

    private Sprite[] LoadFrames(string animationName, string filePrefix, int frameCount)
    {
        Sprite[] frames = new Sprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            string path = "CombatAssets/FrostGuardian/" + animationName + "/" + filePrefix + (i + 1);
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogError("No se pudo cargar el fotograma del jefe: " + path);
                frames[i] = null;
                continue;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            float feetPivot = texture.isReadable ? FindOpaqueBottom(texture) : 18f / texture.height;
            frames[i] = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, feetPivot),
                64f);
        }

        return frames;
    }

    private float FindOpaqueBottom(Texture2D texture)
    {
        Color32[] pixels = texture.GetPixels32();
        int width = texture.width;
        int height = texture.height;

        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                if (pixels[row + x].a > 8)
                {
                    return (float)y / height;
                }
            }
        }

        return 0f;
    }

    private void SetFrame(Sprite[] frames, int frame)
    {
        if (spriteRenderer != null && frames != null &&
            frames.Length > 0 && frames[Mathf.Clamp(frame, 0, frames.Length - 1)] != null)
        {
            spriteRenderer.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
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