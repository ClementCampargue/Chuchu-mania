
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class SC_player : MonoBehaviour
{
    public Animator hud_;
    private bool enterFromTop;
    private bool enterFromBottom;
    public GameObject cosmic_mode;
    private Coroutine invincibilityCoroutine;
    private Coroutine hitCoroutine;
    private Coroutine dropThroughCoroutine;
    private Coroutine knockbackInvincibilityCoroutine;
    private SC_ladder echelle;
    public bool isOnLadder;
    private bool can_jump_ladder;
    public bool climb_delay = true;

    [Header("Power Up Stats")]
    public float PowermoveSpeed = 5f;
    public float BasePowermoveSpeed = 5f;
    public float PowerJump = 5f;
    public SC_juiciness juice;
    public BoxCollider2D collision;

    [Header("Movement")]
    public float moveSpeed = 5f;
    [HideInInspector] public float base_speed;
    public float jumpForce = 10f;
    public float maxJumpTime = 0.3f;

    [Header("Knockback Invincibility")]
    public float knockbackInvincibilityTime = 0.1f;
    private bool isKnockbackInvincible;

    [Header("Coyote Time")]
    public float coyoteTime = 0.1f;
    private float coyoteTimeCounter;

    [Header("Jump Input Buffer")]
    public float jumpBufferTime = 0.1f;
    [HideInInspector] public float jumpBufferCounter;

    private float jumpTimeCounter;
    public bool isJumping;
    private bool jumpHeld;

    public bool canJump = true;

    [Header("Climbing")]
    public float climbSpeed = 4f;

    [Range(0f, 1f)]
    public float climbAttachUpThreshold = 0.6f;

    [Range(0f, 1f)]
    public float climbAttachDiagonalLimit = 0.5f;

    public float climbReattachDelay = 0.2f;

    private float climbReattachTimer;
    public bool isClimbing;
    private bool canClimb;
    private SC_grillage grillage;

    [Header("Drop Through Platform")]
    public LayerMask platformLayer;
    public float dropThroughTime = 0.25f;
    public float dropThroughVelocity = 2f;
    private bool isDroppingThrough;

    [Header("Hit")]
    public float hitFreezeTime = 0.15f;
    public Vector2 hitKnockback = new Vector2(5f, 3f);


    [Header("Ground Check")]
    public Transform groundCheckBottom;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Ground Detection Fix")]
    [Range(0.1f, 1f)]
    public float groundCheckWidthMultiplier = 0.9f;

    public float groundCheckHeight = 0.12f;
    public float groundCheckYOffset = 0.03f;

    [Tooltip("Distance of the additional ground raycasts.")]
    public float groundRaycastDistance = 0.15f;

    [Range(0f, 0.5f)]
    public float groundRaycastSideInset = 0.05f;

    [Header("Fall")]
    public string fallAnimName = "Fall";
    public bool playLandSoundAfterFall = true;

    private bool wasGroundedBeforeCheck;
    private bool isFalling;
    private bool fallWasTriggeredByJump;
    private bool landingHandled;

    [Header("Damage Detection")]
    public Transform damageCheck;
    public float damageRadius = 0.5f;
    public LayerMask damageLayer;
    public LayerMask bounceLayer;

    public bool canTakeDamage = true;

    [Header("Stun")]
    public LayerMask stunLayer;
    public float stunDuration = 2f;
    public bool isStunned;

    [Header("Invincibility")]
    public float invincibilityTime = 1f;
    public List<SpriteRenderer> sprites;
    public SpriteRenderer spriteRenderer;
    public SpriteRenderer spriteRendererPower;
    public bool isInvincible;

    [Header("Transformation")]
    public GameObject normal;
    public GameObject transformed;
    public string transformAnimTrigger = "Transform";
    public string detransformAnimTrigger = "DeTransform";

    [Header("Components")]
    public Rigidbody2D rb;
    public Animator anim;
    public BoxCollider2D collider;

    [Header("Inputs")]
    public InputActionReference Jump;
    public InputActionReference Move;

    [Header("Screen Wrap")]
    private Vector2 limit;
    public Transform ghost;

    [Header("Systems")]
    public SC_icecream_eat_system eat_system;
    public static SC_player instance;

    public float base_gravity;
    public GameObject game_over_screen;
    public bool canMove = true;
    public bool burning;

    [Header("External Velocity")]
    public Vector2 externalVelocity;

    [Header("Knockback")]
    public Vector2 knockbackVelocity;

    [Header("Audio")]
    public SC_juiciness jump;
    public SC_juiciness damage_sfx;
    public SC_juiciness bounce_sfx;
    public SC_juiciness damage_lava_sfx; 
    public SC_juiciness stun;
    public SC_juiciness transformation;
    public SC_juiciness die;
    public SC_juiciness land;
    public SC_juiciness punch;
    public SC_juiciness start;

    public AudioSource grid;
    public AudioSource run;

    private Collider2D hit;
    private sc_health_system health;

    public Vector2 moveInput;
    public bool isGrounded;
    public bool wasGrounded;
    public bool isFrozen;

    // =========================================================
    // AWAKE / ENABLE / DISABLE
    // =========================================================
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError(
                $"Deux instances de SC_player détectées : " +
                $"{instance.gameObject.name} et {gameObject.name}",
                this
            );
            return;
        }

        instance = this;

        base_speed = moveSpeed;
        BasePowermoveSpeed = PowermoveSpeed;

        Debug.Log(
            $"SC_player.instance assignée : {instance.gameObject.name}",
            this
        );
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
    private void OnEnable()
    {
        if (Jump != null)
        {
            Jump.action.Enable();
            Jump.action.performed += OnJumpStarted;
            Jump.action.canceled += OnJumpReleased;
        }

        if (Move != null)
            Move.action.Enable();
        if(SC_scursorManager.instance != null)
        {
            SC_scursorManager.instance.disable_cursor();
        }
    }

    private void OnDisable()
    {
        if (Jump != null)
        {
            Jump.action.performed -= OnJumpStarted;
            Jump.action.canceled -= OnJumpReleased;
        }

    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        health = sc_health_system.instance;

        canTakeDamage = true;
        climb_delay = true;

        if (normal != null)
            normal.SetActive(true);

        if (transformed != null)
            transformed.SetActive(false);

        base_gravity = rb.gravityScale;

        isFalling = false;
        fallWasTriggeredByJump = false;
        wasGrounded = false;
        wasGroundedBeforeCheck = false;
        landingHandled = false;

    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (SC_level_master.instance != null)
            limit = SC_level_master.instance.limits;

        CheckStun();

        if (climbReattachTimer > 0f)
        {
            climbReattachTimer -= Time.deltaTime;
            climbReattachTimer = Mathf.Max(0f, climbReattachTimer);
        }

        if (isStunned)
        {
            moveInput = Vector2.zero;
            return;
        }

        // INPUT
        if (!isFrozen &&
            canMove &&
            !eat_system.isEating &&
            Time.timeScale != 0f)
        {
            Vector2 input = Move != null
                ? Move.action.ReadValue<Vector2>()
                : Vector2.zero;

            moveInput = new Vector2(
                Mathf.Abs(input.x) > 0.2f ? Mathf.Sign(input.x) : 0f,
                Mathf.Abs(input.y) > 0.2f ? Mathf.Sign(input.y) : 0f
            );

            if (!isClimbing &&
                !isDroppingThrough &&
                isGrounded &&
                input.y < -0.5f &&
                canClimb &&
                grillage != null)
            {
                StartDropThrough();
            }
            if (!isClimbing &&
                !isDroppingThrough &&
                canClimb &&
                climbReattachTimer <= 0f)
            {
                TryStartClimbing(input);
                TryStartLadder(input);
            }
        }
        else
        {
            moveInput = Vector2.zero;
        }

        // GROUND CHECK
        bool previousGrounded = wasGroundedBeforeCheck;

        bool detectedGround = CheckGroundReliable();

        // Ne pas détecter un atterrissage pendant une montée.
        bool movingTowardGround =
            (rb.gravityScale >= 0f && rb.linearVelocity.y <= 0.05f) ||
            (rb.gravityScale < 0f && rb.linearVelocity.y >= -0.05f);

        isGrounded =
            detectedGround &&
            !isClimbing &&
            !isDroppingThrough &&
            movingTowardGround;

        // COYOTE TIME
        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter = Mathf.Max(
                0f,
                coyoteTimeCounter - Time.deltaTime
            );
        }

        // LANDING
        // Une seule exécution par contact avec le sol.
        if (isGrounded && !previousGrounded && !landingHandled)
        {
            HandleLanding();
            landingHandled = true;
        }

        // Réarmer lorsque le joueur quitte le sol.
        if (!isGrounded)
        {
            landingHandled = false;
        }

        // JUMP BUFFER
        if (jumpBufferCounter > 0f)
        {
            jumpBufferCounter = Mathf.Max(
                0f,
                jumpBufferCounter - Time.deltaTime
            );
        }

        // SAUT EN ATTENTE
        if (jumpBufferCounter > 0f &&
            isGrounded &&
            !isClimbing &&
            !isJumping)
        {
            TryJump();
        }

        // FALL ANIMATION
        if (!isGrounded &&
            previousGrounded &&
            !isJumping &&
            !isClimbing &&
            !isDroppingThrough &&
            ((rb.gravityScale >= 0f && rb.linearVelocity.y < 0f) ||
             (rb.gravityScale < 0f && rb.linearVelocity.y > 0f)))
        {
            StartFallAnimation();
        }

        // ANIMATIONS AU SOL ET SUR LES GRILLES
        if (isClimbing)
        {
            StopFallAnimation();

            if (moveInput.sqrMagnitude > 0.01f)
            {
                if (grid != null && !grid.isPlaying)
                    grid.Play();

                anim.SetBool("Run", true);
            }
            else
            {
                if (grid != null)
                    grid.Stop();

                anim.SetBool("Run", false);
            }
        }
        else if (isGrounded)
        {
            StopFallAnimation();

            if (Mathf.Abs(moveInput.x) > 0.1f)
            {
                if (run != null && !run.isPlaying)
                    run.Play();

                anim.SetBool("Run", true);
            }
            else
            {
                if (run != null)
                    run.Stop();

                anim.SetBool("Run", false);
            }
        }
        else
        {
            if (run != null)
                run.Stop();

            anim.SetBool("Run", false);

            bool movingAgainstGravity =
                (rb.gravityScale >= 0f && rb.linearVelocity.y < 0f) ||
                (rb.gravityScale < 0f && rb.linearVelocity.y > 0f);

            if (!isJumping &&
                !isClimbing &&
                !isDroppingThrough &&
                movingAgainstGravity)
            {
                StartFallAnimation();
            }
        }

        // SAUT VARIABLE
        if (isJumping && jumpHeld)
        {
            if (jumpTimeCounter > 0f)
            {
                float jumpPower = eat_system.isPowerUpActive
                    ? PowerJump
                    : jumpForce;

                float direction = rb.gravityScale >= 0f ? 1f : -1f;

                rb.linearVelocity = new Vector2(
                    rb.linearVelocity.x,
                    jumpPower * direction
                );

                jumpTimeCounter -= Time.deltaTime;
            }
            else
            {
                isJumping = false;
            }
        }

        // DIRECTION DU PERSONNAGE
        float yScale = transform.localScale.y;

        if (moveInput.x > 0f)
            transform.localScale = new Vector3(1f, yScale, 1f);
        else if (moveInput.x < 0f)
            transform.localScale = new Vector3(-1f, yScale, 1f);

        wasGrounded = isGrounded;
        wasGroundedBeforeCheck = isGrounded;
    }

    // =========================================================
    // RELIABLE GROUND DETECTION
    // =========================================================

    private bool CheckGroundReliable()
    {
        if (collider == null || rb == null)
            return false;

        Bounds bounds = collider.bounds;

        // Direction de la gravité.
        // Gravité normale : -1
        // Gravité inversée : +1
        float gravityDirection = rb.gravityScale >= 0f ? -1f : 1f;

        float footY = gravityDirection < 0f
            ? bounds.min.y
            : bounds.max.y;

        float width = Mathf.Max(
            bounds.size.x * groundCheckWidthMultiplier,
            0.05f
        );

        float height = Mathf.Max(groundCheckHeight, 0.02f);

        float castDistance = Mathf.Max(
            groundRaycastDistance,
            groundCheckYOffset + height
        );

        Vector2 checkSize = new Vector2(width, height);

        Vector2 overlapCenter = new Vector2(
            bounds.center.x,
            footY + gravityDirection * groundCheckYOffset
        );

        // 1. Détection des sols classiques.
        // On exclut volontairement les plateformes traversables :
        // elles doivent être validées par un contact avec leur face.
        Collider2D[] overlaps = Physics2D.OverlapBoxAll(
            overlapCenter,
            checkSize,
            0f,
            groundLayer
        );

        foreach (Collider2D hit in overlaps)
        {
            if (hit == null || hit == collider || hit.isTrigger)
                continue;

            int hitMask = 1 << hit.gameObject.layer;

            bool isPlatform = (platformLayer.value & hitMask) != 0;

            if (!isPlatform)
                return true;
        }

        // 2. BoxCast sous les pieds.
        // Il permet de détecter les surfaces même au bord.
        Vector2 castOrigin = new Vector2(
            bounds.center.x,
            footY - gravityDirection * 0.01f
        );

        Vector2 castDirection = new Vector2(
            0f,
            gravityDirection
        );

        Vector2 castSize = new Vector2(
            width,
            0.04f
        );

        RaycastHit2D[] hits = Physics2D.BoxCastAll(
            castOrigin,
            castSize,
            0f,
            castDirection,
            castDistance,
            groundLayer
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (IsValidGroundHit(hit, footY, gravityDirection, castDistance))
                return true;
        }

        return false;
    }


    private bool IsValidGroundHit(
        RaycastHit2D hit,
        float footY,
        float gravityDirection,
        float castDistance)
    {
        Collider2D hitCollider = hit.collider;

        if (hitCollider == null ||
            hitCollider == collider ||
            hitCollider.isTrigger)
        {
            return false;
        }

        // La surface doit faire face au joueur.
        // Cela élimine les collisions latérales et les dessous.
        float normalDirection = hit.normal.y * -gravityDirection;

        if (normalDirection < 0.65f)
            return false;

        int hitMask = 1 << hitCollider.gameObject.layer;

        bool isPlatform = (platformLayer.value & hitMask) != 0;

        // Sol classique : la normale suffit.
        if (!isPlatform)
            return true;

        // Plateforme traversable :
        // on accepte uniquement sa face supérieure
        // (ou inférieure en gravité inversée).
        float platformSurfaceY = gravityDirection < 0f
            ? hitCollider.bounds.max.y
            : hitCollider.bounds.min.y;

        // Tolérance limitée pour éviter les faux contacts.
        float tolerance = 0.04f;

        if (gravityDirection < 0f)
        {
            // Gravité normale : les pieds doivent être au-dessus
            // de la face supérieure de la plateforme.
            if (footY < platformSurfaceY - tolerance)
                return false;
        }
        else
        {
            // Gravité inversée : la tête doit être sous
            // la face inférieure de la plateforme.
            if (footY > platformSurfaceY + tolerance)
                return false;
        }

        return true;
    }
    private bool IsValidGroundCollider(
    Collider2D hit,
    Bounds playerBounds,
    float gravityDirection)
    {
        if (hit == null || hit == collider)
            return false;

        if (hit.isTrigger)
            return false;

        // Les plateformes traversables nécessitent un contrôle particulier.
        int hitLayerMask = 1 << hit.gameObject.layer;
        bool isOneWayPlatform = (platformLayer.value & hitLayerMask) != 0;

        if (isOneWayPlatform)
        {
            // Gravité normale : le joueur doit être au-dessus
            // de la plateforme pour pouvoir atterrir dessus.
            if (gravityDirection < 0f)
            {
                if (playerBounds.center.y <= hit.bounds.center.y)
                    return false;
            }
            // Gravité inversée : le joueur doit être en dessous.
            else
            {
                if (playerBounds.center.y >= hit.bounds.center.y)
                    return false;
            }
        }

        return true;
    }
    private bool HasGroundRay(
        Vector2 origin,
        Vector2 direction,
        float distance)
    {
        RaycastHit2D rayHit = Physics2D.Raycast(
            origin,
            direction,
            distance,
            groundLayer
        );

        return rayHit.collider != null &&
               rayHit.collider != collider;
    }

    // =========================================================
    // DROP THROUGH PLATFORM
    // =========================================================

    private void StartDropThrough()
    {
        if (dropThroughCoroutine != null)
            StopCoroutine(dropThroughCoroutine);

        dropThroughCoroutine = StartCoroutine(DropThroughPlatforms());
    }

    private IEnumerator DropThroughPlatforms()
    {
        if (isDroppingThrough)
            yield break;

        isDroppingThrough = true;
        isGrounded = false;
        wasGroundedBeforeCheck = false;
        landingHandled = false;

        Collider2D[] playerColliders =
            GetComponentsInChildren<Collider2D>();

        Collider2D[] platforms = Physics2D.OverlapCircleAll(
            transform.position,
            1f,
            platformLayer
        );

        foreach (Collider2D playerCollider in playerColliders)
        {
            foreach (Collider2D platform in platforms)
            {
                if (playerCollider != null && platform != null)
                {
                    Physics2D.IgnoreCollision(
                        playerCollider,
                        platform,
                        true
                    );
                }
            }
        }

        float direction = rb.gravityScale >= 0f ? -1f : 1f;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            direction * Mathf.Abs(dropThroughVelocity)
        );

        yield return new WaitForSeconds(dropThroughTime);

        foreach (Collider2D playerCollider in playerColliders)
        {
            foreach (Collider2D platform in platforms)
            {
                if (playerCollider != null && platform != null)
                {
                    Physics2D.IgnoreCollision(
                        playerCollider,
                        platform,
                        false
                    );
                }
            }
        }

        isDroppingThrough = false;
        dropThroughCoroutine = null;
    }
    private void StopClimbingLadder()
    {
        if (!isOnLadder)
            return;

        isOnLadder = false;
        isClimbing = false;

        collision.isTrigger = false;

        rb.gravityScale = base_gravity;
        rb.linearVelocity = Vector2.zero;

        climbReattachTimer = climbReattachDelay;

        canClimb = false;
        echelle = null;

        anim.SetBool("Climb", false);
        anim.SetBool("Run", false);

        if (grid != null)
            grid.Stop();

        landingHandled = false;
        wasGroundedBeforeCheck = false;
    }
    // =========================================================
    // FIXED UPDATE
    // =========================================================

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f)
            return;
        // =========================================================
// LADDER MOVEMENT
// =========================================================

if (isClimbing && isOnLadder)
{
    if (echelle == null)
    {
        StopClimbingLadder();
        return;
    }

    Vector2 input = Move != null
        ? Move.action.ReadValue<Vector2>()
        : Vector2.zero;

    float vertical = 0f;

    if (input.y > 0.1f)
        vertical = 1f;
    else if (input.y < -0.1f)
        vertical = -1f;

    float nextY = rb.position.y +
        vertical * climbSpeed * Time.fixedDeltaTime;

// ARRIVÉ EN HAUT
if (vertical > 0f && nextY >= echelle.TopY +0.2f)
{
    rb.position = new Vector2(
        echelle.CenterX,
        echelle.TopY2 
    );

    StopClimbingLadder();
    return;
}

    // ARRIVÉ EN BAS
    if (nextY <= echelle.BottomY2)
    {
        rb.position = new Vector2(
            echelle.CenterX,
            echelle.BottomY2
        );

        StopClimbingLadder();
        return;
    }

    // DÉPLACEMENT VERTICAL UNIQUEMENT
    rb.linearVelocity = new Vector2(0f, vertical * climbSpeed);

    rb.position = new Vector2(
        echelle.CenterX,
        nextY
    );

    return;
}
        if (isClimbing)
        {
            if (grillage == null)
            {
                StopClimbing();
                return;
            }

            Vector2 climbInput = Move != null
                ? Move.action.ReadValue<Vector2>()
                : Vector2.zero;

            if (climbInput.magnitude < 0.1f)
                climbInput = Vector2.zero;
            else
                climbInput.Normalize();

            Vector2 climbVelocity;

            climbVelocity = climbInput * climbSpeed;


            Vector2 nextPosition = rb.position +
                climbVelocity * Time.fixedDeltaTime;

            nextPosition = grillage.ClampPosition(nextPosition);


            rb.linearVelocity = climbVelocity;
            rb.position = nextPosition;
            return;
        }

        float playerHorizontalVelocity = 0f;

        if (!isFrozen && canMove && !eat_system.isEating)
        {
            playerHorizontalVelocity = moveInput.x *
                (eat_system.isPowerUpActive
                    ? PowermoveSpeed
                    : moveSpeed);
        }

        float knockbackX = knockbackVelocity.x;
        float verticalVelocity = rb.linearVelocity.y;

        if (knockbackVelocity.y != 0f)
        {
            verticalVelocity = knockbackVelocity.y;
            knockbackVelocity.y = 0f;
        }

        float finalX = playerHorizontalVelocity +
            externalVelocity.x +
            knockbackX;

        float finalY = verticalVelocity + externalVelocity.y;

        rb.linearVelocity = new Vector2(finalX, finalY);

        knockbackVelocity.x = Mathf.Lerp(
            knockbackVelocity.x,
            0f,
            0.15f
        );
    }

    // =========================================================
    // EXTERNAL VELOCITY
    // =========================================================

    public void SetGroundVelocity(Vector2 velocity)
    {
        externalVelocity = velocity;
    }

    public void ClearGroundVelocity()
    {
        externalVelocity = Vector2.zero;
    }

    // =========================================================
    // JUMP
    // =========================================================

    public void TryJump()
    {
        if (Time.timeScale == 0f)
            return;

        if (!canJump || isStunned || isFrozen || !canMove)
            return;

        if (eat_system.isEating)
            return;
        // SORTIE DE L'ECHELLE SANS SAUT
        if (isOnLadder)
        {
            if (echelle.can_jump)
            {
                StopClimbingLadder();
                PerformJump();
            }
            StopClimbingLadder();

            return;
        }
        // SAUT DEPUIS UNE GRILLE
        if (isClimbing)
        {
            if (grillage == null)
                return;

            StopClimbingJump();
            PerformJump();


            return;
        }

        // SAUT AERIEN EN MODE INVINCIBLE
        if (isInvincible)
        {
            PerformJump();
            return;
        }

        // SAUT NORMAL
        if (rb.linearVelocity.y < 0.5f)
        {
            bool canPerformJump =
                isGrounded ||
                coyoteTimeCounter > 0f ||
                eat_system.isPowerUpActive;

            if (!canPerformJump)
                return;

            PerformJump();
        }
    }

    private void PerformJump()
    {
        StopFallAnimation();

        jumpTimeCounter = maxJumpTime;
        isJumping = jumpHeld;

        float jumpPower = eat_system.isPowerUpActive
            ? PowerJump
            : jumpForce;

        float direction = rb.gravityScale >= 0f ? 1f : -1f;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpPower * direction
        );

        // Réarmer le prochain atterrissage.
        landingHandled = false;

        anim.ResetTrigger("Fall");
        anim.ResetTrigger("Land");
        anim.SetBool("Run", false);
        anim.SetTrigger("Jump");

        if (run != null)
            run.Stop();

        if (grid != null)
            grid.Stop();

        if (jump != null)
            jump.PlayJuice();

        jumpBufferCounter = 0f;
        coyoteTimeCounter = 0f;

        isGrounded = false;
        wasGroundedBeforeCheck = false;
        wasGrounded = false;
    }

    private void OnJumpStarted(InputAction.CallbackContext context)
    {
        if (Time.timeScale == 0f)
            return;

        if (!canJump || isStunned || isFrozen ||
            !canMove || eat_system.isEating)
            return;

        jumpHeld = true;
        jumpBufferCounter = jumpBufferTime;

        if (isInvincible)
        {
            TryJump();
            return;
        }

        if (isGrounded || coyoteTimeCounter > 0f || isClimbing)
            TryJump();
    }

    private void OnJumpReleased(InputAction.CallbackContext context)
    {
        jumpHeld = false;
        isJumping = false;
        jumpTimeCounter = 0f;
    }

    // =========================================================
    // FALL / LANDING
    // =========================================================

    private void StartFallAnimation()
    {
        if (isFalling)
            return;

        isFalling = true;
        fallWasTriggeredByJump = isJumping;

        if (run != null)
            run.Stop();

        if (grid != null)
            grid.Stop();

        anim.SetBool("Run", false);
        anim.ResetTrigger("Land");
        anim.SetTrigger("Fall");
    }

    private void StopFallAnimation()
    {
        isFalling = false;
        fallWasTriggeredByJump = false;

        anim.ResetTrigger("Fall");
    }

    private void HandleLanding()
    {
        isJumping = false;
        jumpHeld = false;
        jumpTimeCounter = 0f;
        jumpBufferCounter = 0f;

        isFalling = false;
        fallWasTriggeredByJump = false;

        PowermoveSpeed = BasePowermoveSpeed;
        canClimb = true;

        anim.ResetTrigger("Jump");
        anim.ResetTrigger("Fall");
        anim.SetBool("Run", false);

        if (run != null)
            run.Stop();

        if (grid != null)
            grid.Stop();

        moveSpeed = base_speed;
        burning = false;

        anim.ResetTrigger("Land");
        anim.SetTrigger("Land");

        if (playLandSoundAfterFall && land != null)
            land.PlayJuice();
    }

    public bool IsAnimationPlaying(string animationName)
    {
        AnimatorStateInfo stateInfo =
            anim.GetCurrentAnimatorStateInfo(0);

        return stateInfo.IsName(animationName);
    }

    // =========================================================
    // STUN
    // =========================================================

    private void CheckStun()
    {
        if (isStunned || isInvincible || eat_system.isPowerUpActive)
            return;

        Collider2D detectedHit = Physics2D.OverlapCircle(
            damageCheck.position,
            damageRadius,
            stunLayer
        );

        if (detectedHit != null)
            StartCoroutine(StunCoroutine());
    }

    public void Stun()
    {
        if (eat_system.isPowerUpActive || isInvincible)
            return;

        StartCoroutine(StunCoroutine());
    }

    public void stun_player()
    {
        if (isStunned || isInvincible || eat_system.isPowerUpActive)
            return;

        StartCoroutine(StunCoroutine());
    }

    private IEnumerator StunCoroutine()
    {
        if (isStunned)
            yield break;

        if (juice != null)
            juice.PlayJuice();

        isStunned = true;
        anim.SetBool("Stun", true);
        rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(stunDuration);

        anim.SetBool("Stun", false);
        isStunned = false;
    }

    // =========================================================
    // LOW HEALTH
    // =========================================================


    // =========================================================
    // DAMAGE
    // =========================================================

    public void TakeDamage(
        int damage,
        Vector2 ejection_power,
        Vector3 sourcePosition)
    {
        SC_icecream_eat_system.instance.CancelEat();

        if (damage == 0 && isKnockbackInvincible)
            return;

        if (!canTakeDamage || isInvincible || burning)
            return;

        if (isFrozen || eat_system.isPowerUpActive)
            return;

        Invoke(nameof(delay_hit), hitFreezeTime);

        anim.SetBool("Stun", false);
        anim.SetBool("Hit", true);

        if (isClimbing)
            StopClimbingJump();

        if (damage == 0)
        {
            if (bounce_sfx != null)
                bounce_sfx.PlayJuice();

            if (knockbackInvincibilityCoroutine != null)
                StopCoroutine(knockbackInvincibilityCoroutine);

            knockbackInvincibilityCoroutine =
                StartCoroutine(KnockbackInvincibility());

            if (hitCoroutine != null)
                StopCoroutine(hitCoroutine);

            hitCoroutine = StartCoroutine(
                BounceWithKnockback(sourcePosition, ejection_power)
            );
        }
        else
        {
            health.take_damage(damage);
            eat_system.take_damage();

            if (damage_sfx != null)
                damage_sfx.PlayJuice();

            if (health.current_health > 0)
            {
                if (hitCoroutine != null)
                    StopCoroutine(hitCoroutine);

                hitCoroutine = StartCoroutine(
                    HitFreezeWithKnockback(sourcePosition, ejection_power)
                );

                StartInvincibility(invincibilityTime);
            }
            else
            {
                Die();
            }
        }

        isStunned = false;
    }

    private void delay_hit()
    {
        anim.SetBool("Hit", false);
    }

    // =========================================================
    // BOUNCE / KNOCKBACK INVINCIBILITY
    // =========================================================

    private IEnumerator BounceWithKnockback(
        Vector3 sourcePosition,
        Vector2 power)
    {
        Vector2 direction =
            (transform.position - sourcePosition).normalized;

        knockbackVelocity = new Vector2(
            direction.x * hitKnockback.x * power.x,
            hitKnockback.y * transform.localScale.y * power.y
        );

        yield return new WaitForSeconds(0.1f);
    }

    private IEnumerator KnockbackInvincibility()
    {
        isKnockbackInvincible = true;

        yield return new WaitForSeconds(knockbackInvincibilityTime);

        isKnockbackInvincible = false;
        knockbackInvincibilityCoroutine = null;
    }

    // =========================================================
    // HIT FREEZE
    // =========================================================

    private IEnumerator HitFreezeWithKnockback(
        Vector3 sourcePosition,
        Vector2 power)
    {
        isFrozen = true;
        canTakeDamage = false;

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        yield return new WaitForSecondsRealtime(hitFreezeTime);

        rb.bodyType = RigidbodyType2D.Dynamic;
        isFrozen = false;

        Vector2 direction =
            (transform.position - sourcePosition).normalized;

        knockbackVelocity = new Vector2(
            direction.x * hitKnockback.x * power.x,
            hitKnockback.y * transform.localScale.y * power.y
        );

        yield return new WaitForSeconds(0.1f);

        if (!isInvincible)
            canTakeDamage = true;

        hitCoroutine = null;
    }

    // =========================================================
    // LAVA
    // =========================================================

    public void LavaHit(
        Vector2 launchVelocity,
        float controlMultiplier,
        float controlTime)
    {
        burning = true;

        moveSpeed = base_speed;
        PowermoveSpeed = BasePowermoveSpeed;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = launchVelocity;

        StartCoroutine(
            LavaControlLock(controlMultiplier, controlTime)
        );

        anim.SetBool("Hit", true);
        Invoke(nameof(delay), 0.15f);

        if (isInvincible || !canTakeDamage)
            return;

        if (eat_system.isPowerUpActive)
            return;

        if (health.current_health == 0)
            return;

        anim.SetBool("Stun", false);

        isStunned = false;
        isFrozen = false;

        eat_system.take_damage();
        health.take_damage(1);

        if (health.current_health > 0)
        {
            if (hitCoroutine != null)
                StopCoroutine(hitCoroutine);

            StartInvincibility(invincibilityTime);
        }
        else
        {
            Die();
        }

        if (damage_lava_sfx != null)
            damage_lava_sfx.PlayJuice();
    }

    private IEnumerator LavaControlLock(float multiplier, float time)
    {
        moveSpeed *= multiplier;
        PowermoveSpeed *= multiplier;

        yield return new WaitForSeconds(time);

        yield return new WaitUntil(() =>
            (IsAnimationPlaying("jump_idle") &&
             isGrounded &&
             Mathf.Abs(rb.linearVelocity.y) < 0.01f &&
             rb.gravityScale > 0f) ||
            isClimbing
        );

        moveSpeed = base_speed;
        PowermoveSpeed = BasePowermoveSpeed;
        burning = false;
    }

    // =========================================================
    // INVINCIBILITY
    // =========================================================

    public void TriggerInvincibility(float duration)
    {
        StartInvincibility(duration);
        Invoke(nameof(delay_safe), duration + 0.1f);
    }

    public void StartInvincibility(float duration)
    {
        if (invincibilityCoroutine != null)
            StopCoroutine(invincibilityCoroutine);

        invincibilityCoroutine =
            StartCoroutine(InvincibilityRoutine(duration));

        Invoke(nameof(delay), 0.15f);
    }

    private void delay()
    {
        anim.SetBool("Hit", false);
    }

    private IEnumerator InvincibilityRoutine(float duration)
    {
        isInvincible = true;
        canTakeDamage = false;

        float elapsed = 0f;
        bool visible = true;

        while (elapsed < duration)
        {
            visible = !visible;
            foreach (SpriteRenderer spr in sprites)
            {
                spriteRenderer.enabled = visible;
            }
            if (spriteRenderer != null)
                spriteRenderer.enabled = visible;

            yield return new WaitForSecondsRealtime(0.1f);
            elapsed += 0.1f;
        }
        foreach (SpriteRenderer spr in sprites)
        {
            spriteRenderer.enabled = true;
        }
        if (spriteRenderer != null)
            spriteRenderer.enabled = true;

        isInvincible = false;
        canTakeDamage = true;

        invincibilityCoroutine = null;
    }

    private void delay_safe()
    {
        foreach (SpriteRenderer spr in sprites)
        {
            spriteRenderer.enabled = true;
        }
        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
    }

    // =========================================================
    // POWERUP
    // =========================================================


    public void powerup()
    {
        SC_music_manager.instance.pause_music();
        anim.ResetTrigger("Punch");
        anim.SetBool("Eat", false);
        isInvincible = true;
        if (SceneManager.GetActiveScene().name != "TUTO")
        {
            isFrozen = true;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        else
        {
            SC_music_manager.instance.update_music(eat_system.music);
        }
        rb.linearVelocity = Vector2.zero;


        anim.SetTrigger(transformAnimTrigger);

        float originalTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        if(SceneManager.GetActiveScene().name != "TUTO")
        {
            SC_time_manager.instance.Pause();
        }

        normal.SetActive(false);
        transformed.SetActive(true);
    }

    public void powerup_end()
    {
        hud_.SetBool("cosmic", true);
        SC_time_manager.instance.Resume();
        rb.bodyType = RigidbodyType2D.Dynamic;
        isFrozen = false;
        cosmic_mode.SetActive(true);
        SC_phases.instance.cosmic();
        if (transformation != null)
            transformation.PlayJuice();
        SC_music_manager.instance.update_music(eat_system.music);

    }

    public void end_powerup()
    {
        cosmic_mode.SetActive(false);
        hud_.SetBool("cosmic", false);

        normal.SetActive(true);
        transformed.SetActive(false);
    }

    // =========================================================
    // CLIMB TRIGGERS
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ladder"))
        {
            echelle = other.GetComponent<SC_ladder>();
            canClimb = echelle != null;
        }

        // Conserve ici ton ancienne détection Climb.
        if (!other.CompareTag("Climb"))
            return;

        grillage = other.GetComponent<SC_grillage>();

        if (isDroppingThrough && grillage != null)
            StartClimbing();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Ladder"))
        {
            SC_ladder detectedLadder =
                other.GetComponent<SC_ladder>();

            if (detectedLadder != null)
            {
                echelle = detectedLadder;
                canClimb = true;
            }
        }

        if (!other.CompareTag("Climb"))
            return;

        canClimb = true;

        if (grillage == null)
            grillage = other.GetComponent<SC_grillage>();

        if (isDroppingThrough && grillage != null)
            StartClimbing();
    }
    public float ladderTopEntryDistance = 0.8f;
    private void TryStartLadder(Vector2 input)
    {
        if (isClimbing ||
            isOnLadder ||
            echelle == null ||
            !canClimb ||
            !climb_delay ||
            climbReattachTimer > 0f)
            return;

        // Entrée classique : le joueur appuie vers le haut.
        enterFromBottom = input.y >= climbAttachUpThreshold;


        enterFromTop = input.y <= -climbAttachUpThreshold ;

        if (enterFromBottom  && rb.position.y < echelle .TopY-0.5f|| enterFromTop && rb.position.y > echelle.BottomY + 0.5f)
        {
            StartClimbingLadder();
        }
    }
    private void StartClimbingLadder()
    {
        if (echelle == null)
            return;

        isOnLadder = true;
        isClimbing = true;

        collision.isTrigger = true;

        StopFallAnimation();
        landingHandled = false;

        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        if (enterFromBottom && rb.position.y < echelle.BottomY)
        {
             rb.position = echelle.topPoint.position;
        }
        else if (enterFromTop && rb.position.y > echelle.TopY)
        {
            rb.position = echelle.topPoint.position;
        }
        else 
        {
            rb.position = new Vector2(echelle.CenterX, rb.position.y);
        }

        anim.SetBool("Climb", true);
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Ladder"))
        {
            if (isOnLadder)
                StopClimbingLadder();

            echelle = null;
            canClimb = false;
        }

        if (!other.CompareTag("Climb"))
            return;

        canClimb = false;
        grillage = null;
    }

    // =========================================================
    // TRY START CLIMBING
    // =========================================================

    private void TryStartClimbing(Vector2 input)
    {
        if (!canClimb || !climb_delay ||
            isClimbing || grillage == null ||
            climbReattachTimer > 0f)
            return;

        if (!grillage.canAttachInAir && !isGrounded)
            return;

        if (grillage.topClimbLimit != null &&
            grillage.topClimbLimit.position.y < transform.position.y)
            return;

        if (input.y < climbAttachUpThreshold)
            return;

        if (Mathf.Abs(input.x) >
            input.y * climbAttachDiagonalLimit)
            return;

        StartClimbing();
    }

    // =========================================================
    // START CLIMBING
    // =========================================================

    private void StartClimbing()
    {
        if (!canClimb || !climb_delay ||
            grillage == null || climbReattachTimer > 0f)
            return;

        collision.isTrigger = true;

        StopFallAnimation();
        isClimbing = true;
        landingHandled = false;


        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        anim.SetBool("Climb", true);

        isDroppingThrough = false;

        if (dropThroughCoroutine != null)
        {
            StopCoroutine(dropThroughCoroutine);
            dropThroughCoroutine = null;
        }
    }

    // =========================================================
    // STOP CLIMBING
    // =========================================================

    private void StopClimbing()
    {
        collision.isTrigger = false;

        Invoke(nameof(delay_climb), 0.5f);
        climb_delay = false;

        isClimbing = false;
        rb.gravityScale = base_gravity;

        grillage = null;
        canClimb = false;
        rb.linearVelocity = Vector2.zero;

        if (grid != null)
            grid.Stop();

        anim.SetBool("Climb", false);
        landingHandled = false;
        wasGroundedBeforeCheck = false;
    }

    private void StopClimbingJump()
    {
        CancelInvoke(nameof(delay_climb));

        climb_delay = true;

        grillage = null;
        canClimb = false;
        isClimbing = false;
        collision.isTrigger = false;

        climbReattachTimer = climbReattachDelay;

        rb.gravityScale = base_gravity;
        rb.linearVelocity = Vector2.zero;

        if (grid != null)
            grid.Stop();

        anim.SetBool("Climb", false);

        landingHandled = false;
        wasGroundedBeforeCheck = false;
    }

    private void delay_climb()
    {
        climb_delay = true;
        grillage = null;
    }

    // =========================================================
    // FACE TARGET
    // =========================================================

    public void FaceTarget(Transform target)
    {
        if (target == null)
            return;

        float direction = target.position.x - transform.position.x;

        if (direction > 0f)
        {
            transform.localScale = new Vector3(
                Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
        }
        else if (direction < 0f)
        {
            transform.localScale = new Vector3(
                -Mathf.Abs(transform.localScale.x),
                transform.localScale.y,
                transform.localScale.z
            );
        }
    }

    // =========================================================
    // DIE
    // =========================================================

    public void Die()
    {
        canMove = false;
        eat_system.destroy_all_cream();

        if (hitCoroutine != null)
            StopCoroutine(hitCoroutine);

        if (dropThroughCoroutine != null)
            StopCoroutine(dropThroughCoroutine);

        rb.linearVelocity = Vector2.zero;

        GetComponent<SortingGroup>().sortingLayerName = "UI";

        rb.constraints = RigidbodyConstraints2D.FreezeAll;
        rb.gravityScale = 0f;

        isFrozen = true;

        if (PlayerPrefs.GetInt("currentlevel") == 1)
        {
            SC_SaveManager.instance.AddAchievementProgress(
                AchievementType.Loose_level1, 1
            );
        }

        anim.SetBool("Die", true);
        anim.SetBool("Eat", false);

        eat_system.eating_sfx.Stop();
        game_over_screen.SetActive(true);

        SC_music_manager.instance.stop_music();

        collider.enabled = false;

        if (die != null)
            die.PlayJuice();

        knockbackVelocity = Vector2.zero;
        externalVelocity = Vector2.zero;
        if(SceneManager.GetActiveScene().name != "TUTO")
        {
            SC_time_manager.instance.Pause();
        }
    }

    // =========================================================
    // REVIVE
    // =========================================================

    public void Revive()
    {
        GetComponent<SC_balloon_player>().Exit();
        isKnockbackInvincible = false;
        knockbackInvincibilityCoroutine = null;
        collider.isTrigger = false;
        Time.timeScale = 1f;

        normal.SetActive(true);
        transformed.SetActive(false);

        StopAllCoroutines();

        invincibilityCoroutine = null;
        hitCoroutine = null;
        dropThroughCoroutine = null;

        CancelInvoke();

        isFrozen = false;
        isStunned = false;
        isInvincible = false;
        burning = false;
        canTakeDamage = true;
        hud_.SetBool("cosmic", false);
        moveSpeed = base_speed;
        PowermoveSpeed = BasePowermoveSpeed;
        cosmic_mode.SetActive(false);

            canClimb = false;
        isClimbing = false;
        grillage = null;

        climbReattachTimer = 0f;
        isDroppingThrough = false;

        externalVelocity = Vector2.zero;
        knockbackVelocity = Vector2.zero;

        rb.gravityScale = base_gravity;

        GetComponent<SortingGroup>().sortingLayerName = "Default";

        coyoteTimeCounter = 0f;
        jumpBufferCounter = 0f;
        jumpTimeCounter = 0f;
        isJumping = false;
        jumpHeld = false;

        isFalling = false;
        fallWasTriggeredByJump = false;
        wasGrounded = false;
        wasGroundedBeforeCheck = false;
        isGrounded = false;
        landingHandled = false;

        if (health != null)
            health.revive();

        collider.enabled = true;
        spriteRenderer.enabled = true;
        foreach (SpriteRenderer spr in sprites)
        {
            spriteRenderer.enabled = true;
        }
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = Vector2.zero;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.angularVelocity = 0f;

        eat_system.ResetSystem();

        anim.SetBool("Die", false);
        anim.SetBool("Climb", false);
        anim.SetBool("Hit", false);
        anim.SetBool("Stun", false);
        anim.SetBool("Run", false);

        anim.ResetTrigger("Jump");
        anim.ResetTrigger("Fall");
        anim.ResetTrigger("Land");

        anim.SetTrigger("Start");

        transform.localScale = Vector3.one;
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (damageCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(damageCheck.position, damageRadius);
        }

        if (groundCheckBottom != null)
        {
            Gizmos.color = Color.green;

            float width = groundCheckRadius * 2f;
            float bottomY = groundCheckBottom.position.y;
            float centerX = groundCheckBottom.position.x;

            if (collider != null)
            {
                Bounds bounds = collider.bounds;

                width = bounds.size.x * groundCheckWidthMultiplier;
                centerX = bounds.center.x;

                bottomY = rb != null && rb.gravityScale < 0f
                    ? bounds.max.y
                    : bounds.min.y;
            }

            float direction = rb != null && rb.gravityScale < 0f
                ? 1f
                : -1f;

            Vector3 center = new Vector3(
                centerX,
                bottomY + direction * groundCheckYOffset,
                groundCheckBottom.position.z
            );

            Gizmos.DrawWireCube(
                center,
                new Vector3(
                    width,
                    groundCheckHeight,
                    0.01f
                )
            );

            float halfWidth = width * 0.5f;
            float inset = Mathf.Min(
                groundRaycastSideInset,
                halfWidth * 0.5f
            );

            Vector3 leftOrigin = new Vector3(
                centerX - halfWidth + inset,
                bottomY,
                groundCheckBottom.position.z
            );

            Vector3 rightOrigin = new Vector3(
                centerX + halfWidth - inset,
                bottomY,
                groundCheckBottom.position.z
            );

            Vector3 rayDirection = direction > 0f
                ? Vector3.up
                : Vector3.down;

            Gizmos.DrawLine(
                leftOrigin,
                leftOrigin + rayDirection * groundRaycastDistance
            );

            Gizmos.DrawLine(
                rightOrigin,
                rightOrigin + rayDirection * groundRaycastDistance
            );
        }
    }

    // =========================================================
    // SCREEN WRAP
    // =========================================================

    private void LateUpdate()
    {
        if (ghost == null)
            return;

        float x = transform.position.x;

        if (x > limit.y - 0.2f)
        {
            ghost.gameObject.SetActive(true);
            ghost.localScale = transform.localScale;

            float distance = limit.y - x;
            float ghostX = limit.x - distance;

            ghost.position = new Vector3(
                ghostX,
                transform.position.y,
                transform.position.z
            );
        }
        else if (x < limit.x + 0.2f)
        {
            ghost.gameObject.SetActive(true);
            ghost.localScale = transform.localScale;

            float distance = x - limit.x;
            float ghostX = limit.y + distance;

            ghost.position = new Vector3(
                ghostX,
                transform.position.y,
                transform.position.z
            );
        }
        else
        {
            ghost.gameObject.SetActive(false);
        }

        if (x > limit.y)
        {
            transform.position = new Vector3(
                limit.x,
                transform.position.y,
                transform.position.z
            );

            if (rb.linearVelocity.x > 0f)
            {
                rb.linearVelocity = new Vector2(
                    -Mathf.Abs(rb.linearVelocity.x),
                    rb.linearVelocity.y
                );
            }
        }
        else if (x < limit.x)
        {
            transform.position = new Vector3(
                limit.y,
                transform.position.y,
                transform.position.z
            );

            if (rb.linearVelocity.x < 0f)
            {
                rb.linearVelocity = new Vector2(
                    Mathf.Abs(rb.linearVelocity.x),
                    rb.linearVelocity.y
                );
            }
        }
    }
}
