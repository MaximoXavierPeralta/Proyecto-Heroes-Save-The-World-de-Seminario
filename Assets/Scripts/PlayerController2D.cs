using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public class PlayerController2D : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private BoxCollider2D bodyCollider;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private LayerMask groundLayers = 1;
    [SerializeField] private LayerMask damageableLayers = -1;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float runSpeed = 7f;
    [SerializeField] private float wizardSpeedMultiplier = 1.25f;
    [SerializeField] private float jumpSpeed = 4.6f;
    [SerializeField] private float wizardAttackRange = 6.25f;
    [SerializeField] private float wizardAttackVerticalRange = 3.5f;
    [SerializeField] private int wizardAttackDamage = 20;
    [SerializeField] private float idleFramesPerSecond = 7f;
    [SerializeField] private float walkFramesPerSecond = 12f;
    [SerializeField] private float runFramesPerSecond = 12f;
    [SerializeField] private float jumpFramesPerSecond = 10f;
    [SerializeField] private float attackFramesPerSecond = 12f;
    [SerializeField] private float hurtFramesPerSecond = 12f;
    [SerializeField] private float deathFramesPerSecond = 10f;
    [SerializeField] private int attackDamage = 30;
    [SerializeField] private Vector2 attackSize = new Vector2(3.2f, 1.8f);
    [SerializeField] private float attackOffset = 1.9f;
    [SerializeField] private float attackHeightOffset = 0.8f;

    private Sprite[] idleFrames = new Sprite[0];
    private Sprite[] walkFrames = new Sprite[0];
    private Sprite[] runFrames = new Sprite[0];
    private Sprite[] jumpStartFrames = new Sprite[0];
    private Sprite[] jumpTransitionFrames = new Sprite[0];
    private Sprite[] jumpFallFrames = new Sprite[0];
    private Sprite[] hurtFrames = new Sprite[0];
    private Sprite[] deathFrames = new Sprite[0];
    private Sprite[] attack01Frames = new Sprite[0];
    private Sprite[] attack02Frames = new Sprite[0];
    private Sprite[] attack03Frames = new Sprite[0];
    private float horizontalInput;
    private bool jumpRequested;
    private bool isAttacking;
    private bool attackDamageApplied;
    private bool isDead;
    private bool isRunning;
    private bool isWizard;
    private bool animationsInitialized;
    private float attackTimer;
    private float jumpAnimationTimer;
    private float hurtTimer;
    private float deathTimer;
    private float stunnedUntil;
    private int facingDirection = 1;
    private int nextAttackIndex;
    private Sprite[] currentAttackFrames;
    private bool wizardAttackSoundToggle;

    public float DeathAnimationDuration
    {
        get { return deathFrames.Length / Mathf.Max(1f, deathFramesPerSecond); }
    }

    public int MaxHealth
    {
        get { return isWizard ? 150 : 200; }
    }

    public string CharacterDisplayName
    {
        get { return isWizard ? "MAGO" : "CABALLERO"; }
    }

    public string CharacterObjectName
    {
        get { return isWizard ? "Mago" : "Caballero"; }
    }

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }

        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (body == null || bodyCollider == null || spriteRenderer == null)
        {
            Debug.LogError("PlayerController2D necesita Rigidbody2D, BoxCollider2D y SpriteRenderer.", this);
            enabled = false;
            return;
        }

        body.freezeRotation = true;
    }

    private void Start()
    {
        if (!GameProgression.HasSelectedCharacter)
        {
            enabled = false;
            if (Application.CanStreamedLevelBeLoaded("Menu"))
            {
                SceneManager.LoadScene("Menu");
            }
            else
            {
                Debug.LogError("No se puede iniciar el nivel: el personaje no está seleccionado y falta la escena Menu en Build Settings.", this);
            }

            return;
        }

        if (!InitializeCharacterAnimations())
        {
            enabled = false;
        }
    }

    public bool InitializeCharacterAnimations()
    {
        if (animationsInitialized && AreFramesValid(idleFrames) && spriteRenderer.sprite != null)
        {
            spriteRenderer.enabled = true;
            return true;
        }

        animationsInitialized = false;
        isWizard = GameProgression.IsWizardSelected;
        spriteRenderer.enabled = true;
        if (spriteRenderer.color.a <= 0.01f)
        {
            spriteRenderer.color = Color.white;
        }
        spriteRenderer.sprite = null;

        if (isWizard)
        {
            idleFrames = LoadWizardFrames("Idle", 6);
            walkFrames = LoadWizardFrames("Run", 8);
            runFrames = walkFrames;
            jumpStartFrames = LoadWizardFrames("Jump", 2);
            jumpTransitionFrames = jumpStartFrames;
            jumpFallFrames = LoadWizardFrames("Fall", 2);
            hurtFrames = LoadWizardFrames("Hit", 4);
            deathFrames = LoadWizardFrames("Death", 7);
            attack01Frames = LoadWizardFrames("Attack_1", 8);
            attack02Frames = LoadWizardFrames("Attack_2", 8);
            attack03Frames = attack01Frames;
        }
        else
        {
            idleFrames = LoadKnightFrames("Idle", 14);
            walkFrames = LoadKnightFrames("Walk", 8);
            runFrames = LoadKnightFrames("Run", 8);
            jumpStartFrames = LoadKnightFrames("Jump_Start", 3);
            jumpTransitionFrames = LoadKnightFrames("Jump_Transition", 3);
            jumpFallFrames = LoadKnightFrames("Jump_Fall", 3);
            hurtFrames = LoadKnightFrames("Hurt", 8);
            deathFrames = LoadKnightFrames("Death", 15);
            attack01Frames = LoadKnightFrames("Attack_1", 8);
            attack02Frames = LoadKnightFrames("Attack_2", 9);
            attack03Frames = LoadKnightFrames("Attack_3", 11);
        }

        if (idleFrames.Length > 0)
        {
            spriteRenderer.sprite = idleFrames[0];
        }

        if (!AreFramesValid(idleFrames) || !AreFramesValid(walkFrames) || !AreFramesValid(runFrames) ||
            !AreFramesValid(jumpStartFrames) || !AreFramesValid(jumpTransitionFrames) ||
            !AreFramesValid(jumpFallFrames) || !AreFramesValid(hurtFrames) || !AreFramesValid(deathFrames) ||
            !AreFramesValid(attack01Frames) || !AreFramesValid(attack02Frames) || !AreFramesValid(attack03Frames))
        {
            Debug.LogError("No se pudieron cargar todas las animaciones del personaje seleccionado.", this);
            return false;
        }

        animationsInitialized = true;
        return true;
    }

    private void Update()
    {
        if (isDead)
        {
            UpdateDeathAnimation();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        horizontalInput = 0f;
        isRunning = keyboard != null &&
            (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);

        if (keyboard != null && Time.time >= stunnedUntil)
        {
            if (keyboard.aKey.isPressed)
            {
                horizontalInput -= 1f;
            }

            if (keyboard.dKey.isPressed)
            {
                horizontalInput += 1f;
            }

            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            {
                jumpRequested = true;
            }

        }

        if (horizontalInput != 0f)
        {
            facingDirection = horizontalInput < 0f ? -1 : 1;
            spriteRenderer.flipX = facingDirection < 0;
        }

        if (Time.time < stunnedUntil)
        {
            jumpRequested = false;
            UpdateAnimation();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
            !isAttacking && hurtTimer <= 0f)
        {
            BeginAttack();
        }

        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        if (body == null)
        {
            return;
        }

        if (isDead)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (Time.time < stunnedUntil)
        {
            jumpRequested = false;
            return;
        }

        float speed = isRunning ? runSpeed : moveSpeed;
        if (isWizard)
        {
            speed *= wizardSpeedMultiplier;
        }

        body.linearVelocity = new Vector2(horizontalInput * speed, body.linearVelocity.y);

        if (jumpRequested)
        {
            if (body.IsTouchingLayers(groundLayers))
            {
                body.linearVelocity = new Vector2(body.linearVelocity.x, jumpSpeed);
                jumpAnimationTimer = 0f;
                GameAudio.PlaySfx(GameAudio.Jump, 0.7f);
            }
            jumpRequested = false;
        }
    }

    public void ApplyHitReaction(Vector2 knockback, float stunDuration)
    {
        if (isDead)
        {
            return;
        }

        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + Mathf.Max(0f, stunDuration));
        jumpRequested = false;
        body.linearVelocity = knockback;
    }

    public void PlayHurtAnimation()
    {
        if (isDead || hurtFrames.Length == 0)
        {
            return;
        }

        isAttacking = false;
        hurtTimer = hurtFrames.Length / Mathf.Max(1f, hurtFramesPerSecond);
    }

    public void PlayDeathAnimation()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        isAttacking = false;
        jumpRequested = false;
        deathTimer = 0f;
        horizontalInput = 0f;
        body.linearVelocity = Vector2.zero;
        GameAudio.StopFootsteps();
        if (deathFrames.Length > 0)
        {
            spriteRenderer.sprite = deathFrames[0];
        }
    }

    private Sprite[] LoadKnightFrames(string fileName, int expectedCount)
    {
        Sprite[] frames = CombatAssetLoader.LoadTrimmedHorizontalStrip(
            "CombatAssets/Knight/" + fileName,
            112,
            96,
            160f);
        if (frames.Length != expectedCount)
        {
            Debug.LogError(
                "La animacion " + fileName + " del Caballero debe tener " +
                expectedCount + " fotogramas, pero tiene " + frames.Length + ".",
                this);
        }

        return frames;
    }

    private Sprite[] LoadWizardFrames(string fileName, int expectedCount)
    {
        Sprite[] frames = CombatAssetLoader.LoadTrimmedHorizontalStrip(
            "CombatAssets/Wizard/" + fileName,
            231,
            190,
            360f);
        if (frames.Length != expectedCount)
        {
            Debug.LogError(
                "La animacion " + fileName + " del Mago debe tener " +
                expectedCount + " fotogramas, pero tiene " + frames.Length + ".",
                this);
        }

        return frames;
    }

    private void BeginAttack()
    {
        FaceBossBeforeAttack();
        currentAttackFrames = GetNextAttackFrames();
        if (currentAttackFrames == null || currentAttackFrames.Length == 0)
        {
            Debug.LogError("No se pudieron cargar los ataques del personaje.", this);
            return;
        }

        isAttacking = true;
        attackDamageApplied = false;
        attackTimer = 0f;
        PlayAttackSound();
    }

    private void PlayAttackSound()
    {
        if (isWizard)
        {
            GameAudio.PlaySfx(
                wizardAttackSoundToggle ? GameAudio.WizardAttack2 : GameAudio.WizardAttack1,
                0.75f);
            wizardAttackSoundToggle = !wizardAttackSoundToggle;
        }
        else
        {
            GameAudio.PlaySfx(GameAudio.SwordSwing, 0.75f);
        }
    }

    private void FaceBossBeforeAttack()
    {
        Transform bossTransform;
        CombatHealth2D bossHealth;
        bool bossAppeared;
        if (!TryFindBoss(out bossTransform, out bossHealth, out bossAppeared) || !bossAppeared)
        {
            return;
        }

        float difference = bossTransform.position.x - transform.position.x;
        if (Mathf.Abs(difference) < 0.001f)
        {
            return;
        }

        facingDirection = difference < 0f ? -1 : 1;
        spriteRenderer.flipX = facingDirection < 0;
    }

    private bool TryFindBoss(out Transform bossTransform, out CombatHealth2D bossHealth, out bool isAppeared)
    {
        DemonSlimeBoss2D demonBoss = FindFirstObjectByType<DemonSlimeBoss2D>();
        if (demonBoss != null)
        {
            bossTransform = demonBoss.transform;
            bossHealth = demonBoss.GetComponent<CombatHealth2D>();
            isAppeared = demonBoss.IsAppeared;
            return true;
        }

        FrostGuardianBoss2D frostBoss = FindFirstObjectByType<FrostGuardianBoss2D>();
        if (frostBoss != null)
        {
            bossTransform = frostBoss.transform;
            bossHealth = frostBoss.GetComponent<CombatHealth2D>();
            isAppeared = frostBoss.IsAppeared;
            return true;
        }

        CthulhuBoss2D cthulhuBoss = FindFirstObjectByType<CthulhuBoss2D>();
        if (cthulhuBoss != null && cthulhuBoss.IsAppeared)
        {
            bossTransform = cthulhuBoss.transform;
            bossHealth = cthulhuBoss.GetComponent<CombatHealth2D>();
            isAppeared = true;
            return true;
        }

        FlyingDemonEnemy2D[] flyingDemons = FindObjectsByType<FlyingDemonEnemy2D>(FindObjectsSortMode.None);
        FlyingDemonEnemy2D nearestDemon = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < flyingDemons.Length; i++)
        {
            FlyingDemonEnemy2D demon = flyingDemons[i];
            if (demon == null || demon.IsDead)
            {
                continue;
            }

            float dist = Mathf.Abs(demon.transform.position.x - transform.position.x);
            if (dist < bestDistance)
            {
                bestDistance = dist;
                nearestDemon = demon;
            }
        }

        if (nearestDemon != null)
        {
            bossTransform = nearestDemon.transform;
            bossHealth = nearestDemon.GetComponent<CombatHealth2D>();
            isAppeared = true;
            return true;
        }

        if (cthulhuBoss != null)
        {
            bossTransform = cthulhuBoss.transform;
            bossHealth = cthulhuBoss.GetComponent<CombatHealth2D>();
            isAppeared = cthulhuBoss.IsAppeared;
            return true;
        }

        bossTransform = null;
        bossHealth = null;
        isAppeared = false;
        return false;
    }

    private Sprite[] GetNextAttackFrames()
    {
        Sprite[] frames;
        switch (nextAttackIndex)
        {
            case 0:
                frames = attack01Frames;
                break;
            case 1:
                frames = attack02Frames;
                break;
            default:
                frames = attack03Frames;
                break;
        }

        nextAttackIndex = (nextAttackIndex + 1) % 3;
        return frames;
    }

    private void ApplyAttackDamage()
    {
        Transform bossTransform;
        CombatHealth2D bossHealth;
        bool bossAppeared;
        bool hasBoss = TryFindBoss(out bossTransform, out bossHealth, out bossAppeared);
        if (hasBoss && !bossAppeared)
        {
            return;
        }

        if (isWizard)
        {
            ApplyWizardAttackDamage(bossTransform, bossHealth, hasBoss && bossAppeared);
            return;
        }

        Vector2 center = (Vector2)transform.position +
            new Vector2(facingDirection * attackOffset, attackHeightOffset);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, attackSize, 0f, damageableLayers);
        bool bossDamaged = false;

        foreach (Collider2D hit in hits)
        {
            if (hit.attachedRigidbody == body)
            {
                continue;
            }

            CombatHealth2D targetHealth = hit.GetComponentInParent<CombatHealth2D>();
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(attackDamage);
                if (targetHealth == bossHealth)
                {
                    bossDamaged = true;
                }
                continue;
            }

            IDamageable2D damageable = hit.GetComponentInParent<IDamageable2D>();
            if (damageable != null)
            {
                damageable.TakeDamage(attackDamage);
            }
        }

        if (!bossDamaged && hasBoss && bossHealth != null && !bossHealth.IsDead)
        {
            Collider2D bossCollider = bossTransform.GetComponent<Collider2D>();
            Bounds targetBounds = bossCollider != null
                ? bossCollider.bounds
                : new Bounds(bossTransform.position, Vector3.one);
            Bounds attackBounds = new Bounds(center, attackSize);
            if (attackBounds.Intersects(targetBounds))
            {
                bossHealth.TakeDamage(attackDamage);
            }
        }
    }

    private void ApplyWizardAttackDamage(Transform bossTransform, CombatHealth2D bossHealth, bool bossAppeared)
    {
        if (!bossAppeared || bossTransform == null || bossHealth == null || bossHealth.IsDead)
        {
            return;
        }

        float horizontalDistance = bossTransform.position.x - transform.position.x;
        float verticalDistance = Mathf.Abs(bossTransform.position.y - transform.position.y);
        if (Mathf.Abs(horizontalDistance) > wizardAttackRange ||
            horizontalDistance * facingDirection < 0f ||
            verticalDistance > wizardAttackVerticalRange)
        {
            return;
        }

        bossHealth.TakeDamage(wizardAttackDamage);
    }

    private void UpdateAnimation()
    {
        if (isAttacking)
        {
            attackTimer += Time.deltaTime;
            int frame = Mathf.FloorToInt(attackTimer * attackFramesPerSecond);
            if (frame < currentAttackFrames.Length)
            {
                int impactFrame = isWizard ? 4 : 2;
                if (!attackDamageApplied && frame >= impactFrame)
                {
                    attackDamageApplied = true;
                    if (!isWizard)
                    {
                        GameAudio.PlaySfx(GameAudio.SwordImpact, 0.8f);
                    }

                    ApplyAttackDamage();
                }

                SetFrame(currentAttackFrames, frame);
                GameAudio.StopFootsteps();
                return;
            }

            isAttacking = false;
        }

        if (hurtTimer > 0f)
        {
            hurtTimer -= Time.deltaTime;
            int frame = hurtFrames.Length - Mathf.CeilToInt(
                Mathf.Max(0f, hurtTimer) * hurtFramesPerSecond);
            SetFrame(hurtFrames, frame);
            GameAudio.StopFootsteps();
            return;
        }

        bool grounded = body.IsTouchingLayers(groundLayers);
        if (!grounded)
        {
            jumpAnimationTimer += Time.deltaTime;
            Sprite[] jumpFrames;
            if (body.linearVelocity.y <= 0.1f)
            {
                jumpFrames = jumpFallFrames;
            }
            else if (jumpAnimationTimer < jumpStartFrames.Length / jumpFramesPerSecond)
            {
                jumpFrames = jumpStartFrames;
            }
            else
            {
                jumpFrames = jumpTransitionFrames;
            }

            float animationTime = jumpFrames == jumpTransitionFrames
                ? jumpAnimationTimer - jumpStartFrames.Length / jumpFramesPerSecond
                : jumpAnimationTimer;
            int jumpFrame = Mathf.FloorToInt(animationTime * jumpFramesPerSecond);
            SetFrame(jumpFrames, jumpFrame);
            GameAudio.StopFootsteps();
            return;
        }

        jumpAnimationTimer = 0f;
        bool walking = Mathf.Abs(body.linearVelocity.x) > 0.1f;
        UpdateFootsteps(walking);
        Sprite[] frames = !walking
            ? idleFrames
            : isRunning ? runFrames : walkFrames;
        float frameRate = !walking
            ? idleFramesPerSecond
            : isRunning ? runFramesPerSecond : walkFramesPerSecond;
        SetFrame(frames, Mathf.FloorToInt(Time.time * frameRate) % frames.Length);
    }

    private void UpdateFootsteps(bool walking)
    {
        if (!walking)
        {
            GameAudio.StopFootsteps();
            return;
        }

        GameAudio.PlayFootsteps(
            GameAudio.FootstepPathForScene(SceneManager.GetActiveScene().name),
            isRunning ? 0.55f : 0.45f);
    }

    private void UpdateDeathAnimation()
    {
        if (deathFrames.Length == 0)
        {
            return;
        }

        deathTimer += Time.deltaTime;
        int frame = Mathf.FloorToInt(deathTimer * deathFramesPerSecond);
        SetFrame(deathFrames, Mathf.Min(frame, deathFrames.Length - 1));
    }

    private static bool AreFramesValid(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] == null)
            {
                return false;
            }
        }

        return true;
    }

    private void SetFrame(Sprite[] frames, int frame)
    {
        if (frames != null && frames.Length > 0 && frames[Mathf.Clamp(frame, 0, frames.Length - 1)] != null)
        {
            spriteRenderer.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        }
    }
}
