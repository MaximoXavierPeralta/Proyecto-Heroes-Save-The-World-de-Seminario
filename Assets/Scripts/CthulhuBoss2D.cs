using UnityEngine;

public class CthulhuBoss2D : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 0.64925f;
    [SerializeField] private float meleeRange = 2.4f;
    [SerializeField] private float whipRange = 3.6f;
    [SerializeField] private float swoopRange = 7.2f;
    [SerializeField] private float swoopDistance = 5.4f;
    [SerializeField] private float swoopHeight = 2.5f;
    [SerializeField] private float verticalAttackRange = 2.4f;
    [SerializeField] private float animationFramesPerSecond = 12f;
    [SerializeField] private float appearanceAnimationDuration = 2.2f;
    [SerializeField] private float appearanceLift = 3.5f;
    [SerializeField] private float deathAnimationDuration = 2.6f;
    [SerializeField] private int slashDamage = 30;
    [SerializeField] private int whipDamage = 36;
    [SerializeField] private int swoopDamage = 44;
    [SerializeField] private int hitsToStun = 5;
    [SerializeField] private float stunDuration = 3f;

    private enum AttackKind
    {
        Slash,
        Whip,
        Swoop
    }

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private CombatHealth2D health;
    private Transform player;
    private CombatHealth2D playerHealth;
    private Sprite[] idleFrames;
    private Sprite[] walkFrames;
    private Sprite[] flyFrames;
    private Sprite[] atk1Frames;
    private Sprite[] atk2Frames;
    private Sprite[] hurtFrames;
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
    private int closeAttackToggle;
    private AttackKind currentAttackKind;
    private bool isAppeared;
    private bool isAppearing;
    private bool isAttacking;
    private bool damageApplied;
    private bool isDead;
    private Vector3 fullScale;
    private int playerHitCount;
    private float stunTimer;
    private RigidbodyConstraints2D baseConstraints;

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
            baseConstraints = body.constraints;

            // El jefe se reposiciona directamente (body.position) durante la
            // aparicion, el swoop y el aturdimiento. Con la interpolacion activa
            // esas escrituras desincronizan el render y el jefe desaparece; por
            // eso se fuerza la interpolacion a None.
            body.interpolation = RigidbodyInterpolation2D.None;
        }

        idleFrames = LoadFrames("idle", "idle_", 15);
        walkFrames = LoadFrames("walk", "walk_", 12);
        flyFrames = LoadFrames("fly", "fly_", 6);
        atk1Frames = LoadFrames("1atk", "1atk_", 7);
        atk2Frames = LoadFrames("2atk", "2atk_", 9);
        hurtFrames = LoadFrames("hurt", "hurt_", 5);
        deathFrames = LoadFrames("death", "death_", 11);

        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        if (spriteRenderer != null && idleFrames.Length > 0)
        {
            spriteRenderer.sprite = idleFrames[0];
        }

        fullScale = transform.localScale;
        appearanceColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
    }

    public void Initialize(
        Transform target,
        CombatHealth2D targetHealth,
        float floorHeight,
        bool waitForPhaseTwo)
    {
        player = target;
        playerHealth = targetHealth;
        groundY = floorHeight;
        isAppeared = false;
        isAppearing = false;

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

        if (!waitForPhaseTwo)
        {
            BeginPhaseTwoAppearance();
        }
    }

    public void BeginPhaseTwoAppearance()
    {
        if (isDead || isAppearing || isAppeared)
        {
            return;
        }

        if (player != null)
        {
            FaceDirection(player.position.x - transform.position.x);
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

        float spawnX = transform.position.x;
        Camera appearanceCamera = Camera.main;
        if (player != null)
        {
            spawnX = player.position.x;
        }
        else if (appearanceCamera != null)
        {
            spawnX = appearanceCamera.transform.position.x;
        }

        float skyLift = appearanceLift;
        if (appearanceCamera != null && appearanceCamera.orthographic)
        {
            skyLift = appearanceCamera.orthographicSize * 2f + appearanceLift;
        }

        appearanceTimer = 0f;
        appearanceBasePosition = new Vector3(spawnX, groundY, transform.position.z);
        appearanceStartPosition = appearanceBasePosition + Vector3.up * skyLift;
        transform.position = appearanceStartPosition;
        transform.localScale = fullScale * 0.25f;
        isAppearing = true;
        GameAudio.PlayMusic(GameAudio.MusicBossNivel3);
        GameAudio.PlaySfx(GameAudio.Boss3Walk, 0.85f);
    }

    private void FixedUpdate()
    {
        if (body == null || !isAppeared || isDead)
        {
            return;
        }

        // Durante el aturdimiento el jefe queda inmovil. Las constraints
        // fijadas en TriggerStun impiden que la fisica lo desplace, pero eso
        // tambien hace que las paredes de camara (Arena Boundary), que se
        // mueven con el jugador, lo dejen atras al alejarse: el jefe "desaparece"
        // de la vista y del alcance. Por eso ademas se lo mantiene dentro del
        // encuadre de la camara mientras dura el aturdimiento.
        if (stunTimer > 0f)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            KeepInsideCameraView();
            return;
        }

        if (isAttacking && currentAttackKind == AttackKind.Swoop)
        {
            float progress = Mathf.Clamp01(attackTimer / Mathf.Max(0.01f, attackDuration));
            Vector2 position = new Vector2(
                attackStartX + facingDirection * attackTravelDistance * progress,
                groundY + Mathf.Sin(progress * Mathf.PI) * swoopHeight);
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

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
            {
                EndStun();
            }

            UpdateStunAnimation();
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

        if (Time.time >= nextAttackTime && verticalDistance <= verticalAttackRange)
        {
            if (distance <= meleeRange)
            {
                AttackKind kind = (closeAttackToggle++ % 2 == 0) ? AttackKind.Slash : AttackKind.Whip;
                BeginAttack(horizontalDistance, kind);
                return;
            }

            if (distance <= whipRange)
            {
                BeginAttack(horizontalDistance, AttackKind.Whip);
                return;
            }

            if (distance <= swoopRange)
            {
                BeginAttack(horizontalDistance, AttackKind.Swoop);
                return;
            }
        }

        if (Mathf.Abs(body.linearVelocity.x) > 0.1f)
        {
            int frame = Mathf.FloorToInt(Time.time * animationFramesPerSecond) % walkFrames.Length;
            SetFrame(walkFrames, frame);
        }
        else
        {
            int frame = Mathf.FloorToInt(Time.time * (animationFramesPerSecond * 0.7f)) % idleFrames.Length;
            SetFrame(idleFrames, frame);
        }
    }

    private void UpdateAppearanceAnimation()
    {
        appearanceTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(appearanceTimer / Mathf.Max(0.01f, appearanceAnimationDuration));
        float eased = 1f - Mathf.Pow(1f - progress, 3f);

        transform.position = Vector3.Lerp(appearanceStartPosition, appearanceBasePosition, eased);
        transform.localScale = Vector3.Lerp(fullScale * 0.25f, fullScale, eased);

        if (flyFrames.Length > 0)
        {
            int flyFrame = Mathf.FloorToInt(appearanceTimer * animationFramesPerSecond) % flyFrames.Length;
            SetFrame(flyFrames, flyFrame);
        }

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
        nextAttackTime = Time.time + 0.55f;
    }

    private void BeginAttack(float horizontalDistance, AttackKind kind)
    {
        isAttacking = true;
        currentAttackKind = kind;
        damageApplied = false;
        attackTimer = 0f;
        attackStartX = transform.position.x;

        Sprite[] frames = GetAttackFrames(kind);
        attackDuration = Mathf.Max(0.35f, frames.Length / animationFramesPerSecond);
        if (kind == AttackKind.Swoop)
        {
            attackDuration = Mathf.Max(attackDuration, 0.72f);
            attackTravelDistance = Mathf.Clamp(Mathf.Abs(horizontalDistance) - meleeRange * 0.4f, 2f, swoopDistance);
        }
        else
        {
            attackTravelDistance = 0f;
        }

        FaceDirection(horizontalDistance);
        StopHorizontalMovement();
        GameAudio.PlaySfx(GameAudio.Boss3Attack, 0.9f);
    }

    private Sprite[] GetAttackFrames(AttackKind kind)
    {
        switch (kind)
        {
            case AttackKind.Whip:
                return atk2Frames;
            case AttackKind.Swoop:
                return flyFrames;
            default:
                return atk1Frames;
        }
    }

    private void UpdateAttackAnimation()
    {
        attackTimer += Time.deltaTime;
        Sprite[] frames = GetAttackFrames(currentAttackKind);
        int frame = Mathf.FloorToInt(attackTimer * animationFramesPerSecond);
        int displayFrame = currentAttackKind == AttackKind.Swoop
            ? frame % Mathf.Max(1, frames.Length)
            : Mathf.Min(frame, frames.Length - 1);
        SetFrame(frames, displayFrame);

        int impactFrame = currentAttackKind == AttackKind.Whip
            ? 5
            : currentAttackKind == AttackKind.Swoop ? 4 : 3;

        if (!damageApplied && frame >= impactFrame)
        {
            damageApplied = true;
            ApplyAttackDamage();
        }

        if (attackTimer >= attackDuration)
        {
            if (currentAttackKind == AttackKind.Swoop && body != null)
            {
                body.position = new Vector2(body.position.x, groundY);
            }

            isAttacking = false;
            nextAttackTime = Time.time + (currentAttackKind == AttackKind.Swoop ? 0.95f : 0.65f);
        }
    }

    private void ApplyAttackDamage()
    {
        if (playerHealth == null || playerHealth.IsDead || player == null)
        {
            return;
        }

        float dx = player.position.x - transform.position.x;
        if (dx * facingDirection < -0.75f)
        {
            return;
        }

        float reach = currentAttackKind == AttackKind.Whip
            ? whipRange + 0.55f
            : currentAttackKind == AttackKind.Swoop
                ? meleeRange + 0.85f
                : meleeRange + 0.65f;
        float playerGroundDistance = Mathf.Abs(player.position.y - groundY);
        if (Mathf.Abs(dx) > reach || playerGroundDistance > verticalAttackRange)
        {
            return;
        }

        int damage = currentAttackKind == AttackKind.Whip
            ? whipDamage
            : currentAttackKind == AttackKind.Swoop ? swoopDamage : slashDamage;
        Vector2 knockback = new Vector2(
            facingDirection * (currentAttackKind == AttackKind.Swoop ? 5.6f : 4.2f),
            currentAttackKind == AttackKind.Swoop ? 4.4f : 2.6f);
        playerHealth.ApplyDamage(damage, knockback, currentAttackKind == AttackKind.Swoop ? 0.5f : 0.22f);
    }

    private void OnDamaged(int damage)
    {
        if (isDead)
        {
            return;
        }

        // Cada golpe efectivo del jugador cuenta; cada "hitsToStun" lo aturde.
        // No se cuentan golpes durante el aturdimiento para que dure siempre
        // los 3 segundos completos sin refrescarse.
        if (isAppeared && stunTimer <= 0f)
        {
            playerHitCount++;
            if (playerHitCount >= Mathf.Max(1, hitsToStun))
            {
                playerHitCount = 0;
                TriggerStun();
                return;
            }
        }

        if (stunTimer > 0f || hurtFrames.Length == 0 ||
            (currentAttackKind == AttackKind.Swoop && isAttacking))
        {
            return;
        }

        if (!isAttacking)
        {
            hitTimer = hurtFrames.Length / animationFramesPerSecond;
            StopHorizontalMovement();
        }
    }

    private void TriggerStun()
    {
        if (isDead || !isAppeared)
        {
            return;
        }

        stunTimer = Mathf.Max(0.1f, stunDuration);
        isAttacking = false;
        damageApplied = true;
        hitTimer = 0f;
        StopHorizontalMovement();

        if (body != null)
        {
            // Se congelan las constraints para que la fisica no pueda moverlo
            // (empujones, colisiones o el interpolado). Se restauran al salir.
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = new Vector2(body.position.x, groundY);
            body.constraints = RigidbodyConstraints2D.FreezeAll;
        }
    }

    private void EndStun()
    {
        if (body != null)
        {
            body.constraints = baseConstraints;
        }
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

        // Mientras el jefe esta aturdido las constraints fijadas en TriggerStun
        // impiden que las paredes de camara (Arena Boundary) lo arrastren. Si el
        // jugador se aleja, la camara lo sigue y el jefe quedaria fuera de la
        // vista (y del alcance de los golpes). Por eso se lo mantiene dentro del
        // encuadre a mano, viajando con la camara hasta que termine el stun.
        float halfWidth = viewCamera.orthographicSize * viewCamera.aspect;
        float margin = Mathf.Min(1f, halfWidth * 0.25f);
        float cameraX = viewCamera.transform.position.x;
        float clampedX = Mathf.Clamp(
            body.position.x,
            cameraX - halfWidth + margin,
            cameraX + halfWidth - margin);
        body.position = new Vector2(clampedX, groundY);
    }

    private void UpdateStunAnimation()
    {
        if (hurtFrames.Length > 0)
        {
            int frame = Mathf.FloorToInt((stunDuration - stunTimer) * animationFramesPerSecond);
            SetFrame(hurtFrames, Mathf.Clamp(frame, 0, hurtFrames.Length - 1));
        }
        else if (idleFrames.Length > 0)
        {
            SetFrame(idleFrames, 0);
        }
    }

    private void UpdateHitAnimation()
    {
        hitTimer -= Time.deltaTime;
        float elapsed = hurtFrames.Length / animationFramesPerSecond - hitTimer;
        int frame = Mathf.FloorToInt(elapsed * animationFramesPerSecond);
        SetFrame(hurtFrames, Mathf.Clamp(frame, 0, hurtFrames.Length - 1));
    }

    private void OnDied()
    {
        isDead = true;
        isAppearing = false;
        isAppeared = true;
        isAttacking = false;
        hitTimer = 0f;
        stunTimer = 0f;
        playerHitCount = 0;
        deathTimer = 0f;
        StopHorizontalMovement();
        GameAudio.PlaySfx(GameAudio.Boss3Death, 0.9f);

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (body != null)
        {
            body.constraints = baseConstraints;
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
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingDirection < 0;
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
            string path = "CombatAssets/Cthulhu/" + animationName + "/" + filePrefix + (i + 1);
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogError("No se pudo cargar el fotograma de Cthulhu: " + path);
                frames[i] = null;
                continue;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            float feetPivot = texture.isReadable ? FindOpaqueBottom(texture) : 16f / texture.height;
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
