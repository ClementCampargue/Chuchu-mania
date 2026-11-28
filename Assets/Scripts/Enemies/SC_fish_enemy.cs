
using System.Collections.Generic;
using UnityEngine;

public class SC_fish_enemy : MonoBehaviour
{
    // Réservation partagée des Starbits.
    private static readonly Dictionary<SC_starbit, SC_fish_enemy> starbitReservations =
        new Dictionary<SC_starbit, SC_fish_enemy>();

    private enum State
    {
        Swimming,
        WaitingBeforeJump,
        JumpingUp,
        WaitingAtTop,
        Falling,
        WaitingAfterJump,
        ChasingChuchu,
        WaitingBeforeChuchuJump,
        JumpingAtChuchu,
        WaitingAtChuchuTop
    }

    public Animator anim_aim;
    public SC_aim_system aim;
    public List<Animator> anims;

    public SC_water_physic water;
    public bool big;

    private bool caughtStarbit;

    [Header("Comportement")]
    [SerializeField] private bool once = false;
    [SerializeField] private int starbits_before_leave = 1;

    private int currentstarbit = 0;

    [Header("Patrouille")]
    [SerializeField] private Transform leftPoint;
    [SerializeField] private Transform rightPoint;

    [SerializeField] private float swimSpeed = 2f;
    [SerializeField] private float horizontalTolerance = 0.05f;

    [Header("Recherche Starbit")]
    [SerializeField] private float searchInterval = 0.25f;
    [SerializeField] private float maxStarbitDistance = 15f;

    [Header("Saut Starbit")]
    [SerializeField] private float jumpSpeed = 5f;
    [SerializeField] private float minJumpDuration = 0.25f;
    [SerializeField] private float maxJumpDuration = 1.5f;
    [SerializeField] private float apexDelay = 0.15f;

    [Header("Retour")]
    [SerializeField] private float fallDuration = 0.5f;
    [SerializeField] private float postJumpDelay = 0.5f;

    [Header("Starbit")]
    [SerializeField] private float eatDistance = 0.35f;

    [Header("Traque du joueur")]
    [SerializeField] private int chuchuJumpsBeforeStop = 3;
    [SerializeField] private float chaseSpeed = 2f;
    [SerializeField] private float chuchuCatchDistance = 0.5f;

    [Header("Saut sur le joueur")]
    [SerializeField] private float chuchuJumpSpeed = 5f;
    [SerializeField] private float minChuchuJumpDuration = 0.25f;
    [SerializeField] private float maxChuchuJumpDuration = 1.5f;
    [SerializeField] private float chuchuApexDelay = 0.15f;

    [Header("Sortie de l'écran")]
    [SerializeField] private float leaveScreenDistance = 30f;

    private State state = State.Swimming;

    private SC_starbit targetStarbit;

    private float searchTimer;
    private float jumpTimer;
    private float apexTimer;
    private float fallTimer;
    private float postJumpTimer;

    private int chuchuJumpCount = 0;

    private float chuchuJumpTimer;
    private float chuchuApexTimer;

    private float originalSwimHeight;

    private float jumpX;
    private float jumpTargetHeight;

    private float chuchuJumpX;
    private float chuchuJumpTargetHeight;

    private float currentJumpDuration;
    private float currentChuchuJumpDuration;

    private int swimDirection = 1;

    private bool isFacingRight = true;
    private bool isChasingChuchu = false;
    private bool shouldChaseChuchuAfterJump = false;

    private bool hasChosenStarbit = false;
    private bool sequenceFinished = false;

    private bool canmove = true;
    private bool leavingScreen = false;

    private Vector3 leaveStartPosition;

    private Vector2 lastStarbitPosition;

    public SC_juiciness jump;
    public SC_juiciness angry;

    // =========================================================
    // INITIALISATION
    // =========================================================

    private void Start()
    {
        water = SC_water_physic.instance;

        originalSwimHeight = transform.position.y;

        searchTimer = 0f;

        GameObject left = GameObject.Find("Fish_L");
        GameObject right = GameObject.Find("Fish_R");

        if (left != null)
            leftPoint = left.transform;

        if (right != null)
            rightPoint = right.transform;

        InitializeSwimDirection();
    }

    private void Update()
    {
        if (leavingScreen)
        {
            UpdateLeavingScreen();
            return;
        }

        switch (state)
        {
            case State.Swimming:
                UpdateSwimming();
                break;

            case State.WaitingBeforeJump:
                UpdateWaitingBeforeJump();
                break;

            case State.JumpingUp:
                UpdateJumpingUp();
                break;

            case State.WaitingAtTop:
                UpdateWaitingAtTop();
                break;

            case State.Falling:
                UpdateFalling();
                break;

            case State.WaitingAfterJump:
                UpdateWaitingAfterJump();
                break;

            case State.ChasingChuchu:
                UpdateChasingChuchu();
                break;

            case State.WaitingBeforeChuchuJump:
                UpdateWaitingBeforeChuchuJump();
                break;

            case State.JumpingAtChuchu:
                UpdateJumpingAtChuchu();
                break;

            case State.WaitingAtChuchuTop:
                UpdateWaitingAtChuchuTop();
                break;
        }
    }

    // =========================================================
    // ANIMATIONS
    // =========================================================

    private void TriggerAnimation(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName) || anims == null)
            return;

        foreach (Animator animator in anims)
        {
            if (animator != null)
                animator.SetTrigger(triggerName);
        }
    }

    private void BoolAnimation(string triggerName, bool value)
    {
        if (string.IsNullOrEmpty(triggerName) || anims == null)
            return;

        foreach (Animator animator in anims)
        {
            if (animator != null)
                animator.SetBool(triggerName, value);
        }
    }

    private void SetNormalMode()
    {
        TriggerAnimation("change_state");
        BoolAnimation("angry", false);
    }

    private void SetAngryMode()
    {
        if (angry != null)
            angry.PlayJuice();

        PlayerPrefs.SetInt("angry_fish", 1);

        TriggerAnimation("change_state");
        BoolAnimation("angry", true);
    }

    // =========================================================
    // NAGE ET RECHERCHE STARBIT
    // =========================================================

    private void UpdateSwimming()
    {
        SwimBetweenPoints();

        if (once && sequenceFinished)
            return;

        if (!HasAnyStarbit())
        {
            ReleaseTargetStarbit();

            if (once)
            {
                sequenceFinished = true;
                LeaveScreen();
            }

            return;
        }

        if (targetStarbit == null)
            hasChosenStarbit = false;

        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f)
        {
            searchTimer = searchInterval;

            SC_starbit starbit = FindStarbit();

            if (starbit != null && TryReserveStarbit(starbit))
            {
                targetStarbit = starbit;
                hasChosenStarbit = true;

                lastStarbitPosition = starbit.transform.position;

                if (aim != null)
                    aim.targetPoint = lastStarbitPosition;
            }
        }

        if (targetStarbit != null)
        {
            if (!IsStarbitValid(targetStarbit))
            {
                ReleaseTargetStarbit();
                return;
            }

            CheckIfUnderTarget();
        }
    }

    private bool HasAnyStarbit()
    {
        SC_starbit[] starbits =
            FindObjectsByType<SC_starbit>(FindObjectsSortMode.None);

        foreach (SC_starbit starbit in starbits)
        {
            if (starbit != null && starbit.gameObject.activeInHierarchy)
                return true;
        }

        return false;
    }

    private void SwimBetweenPoints()
    {
        if (leftPoint == null || rightPoint == null)
            return;

        float leftX = leftPoint.position.x;
        float rightX = rightPoint.position.x;

        if (leftX > rightX)
        {
            float temp = leftX;
            leftX = rightX;
            rightX = temp;
        }

        float currentX = transform.position.x;

        if (swimDirection > 0 && currentX >= rightX)
        {
            transform.position = new Vector2(rightX, originalSwimHeight);
            swimDirection = -1;
        }
        else if (swimDirection < 0 && currentX <= leftX)
        {
            transform.position = new Vector2(leftX, originalSwimHeight);
            swimDirection = 1;
        }

        float movement = swimDirection * swimSpeed * Time.deltaTime;

        transform.position += Vector3.right * movement;

        currentX = transform.position.x;

        if (swimDirection > 0 && currentX > rightX)
        {
            transform.position = new Vector2(rightX, originalSwimHeight);
            swimDirection = -1;
        }
        else if (swimDirection < 0 && currentX < leftX)
        {
            transform.position = new Vector2(leftX, originalSwimHeight);
            swimDirection = 1;
        }

        UpdateFacingDirection();
    }

    // =========================================================
    // GESTION DES RESERVATIONS STARBIT
    // =========================================================

    private SC_starbit FindStarbit()
    {
        SC_starbit[] starbits =
            FindObjectsByType<SC_starbit>(FindObjectsSortMode.None);

        SC_starbit closest = null;
        float closestDistance = maxStarbitDistance;

        foreach (SC_starbit starbit in starbits)
        {
            if (!IsStarbitAvailable(starbit))
                continue;

            float distance = Vector2.Distance(
                transform.position,
                starbit.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = starbit;
            }
        }

        return closest;
    }

    private bool IsStarbitAvailable(SC_starbit starbit)
    {
        CleanStarbitReservations();

        if (starbit == null || !starbit.gameObject.activeInHierarchy)
            return false;

        if (starbitReservations.TryGetValue(starbit, out SC_fish_enemy owner))
            return owner == this;

        return true;
    }

    private bool IsStarbitValid(SC_starbit starbit)
    {
        if (starbit == null || !starbit.gameObject.activeInHierarchy)
            return false;

        if (!starbitReservations.TryGetValue(starbit, out SC_fish_enemy owner))
            return false;

        return owner == this;
    }

    private bool TryReserveStarbit(SC_starbit starbit)
    {
        CleanStarbitReservations();

        if (starbit == null || !starbit.gameObject.activeInHierarchy)
            return false;

        if (starbitReservations.TryGetValue(starbit, out SC_fish_enemy owner))
            return owner == this;

        starbitReservations.Add(starbit, this);
        return true;
    }

    private void ReleaseTargetStarbit()
    {
        if (targetStarbit != null &&
            starbitReservations.TryGetValue(targetStarbit, out SC_fish_enemy owner) &&
            owner == this)
        {
            starbitReservations.Remove(targetStarbit);
        }

        targetStarbit = null;
    }

    private static void CleanStarbitReservations()
    {
        List<SC_starbit> staleStarbits = new List<SC_starbit>();

        foreach (KeyValuePair<SC_starbit, SC_fish_enemy> reservation in starbitReservations)
        {
            if (reservation.Key == null || reservation.Value == null)
                staleStarbits.Add(reservation.Key);
        }

        foreach (SC_starbit starbit in staleStarbits)
            starbitReservations.Remove(starbit);
    }

    private void OnDestroy()
    {
        ReleaseTargetStarbit();
    }

    private void OnDisable()
    {
        ReleaseTargetStarbit();
    }

    // =========================================================
    // PREPARATION DU SAUT STARBIT
    // =========================================================

    private void CheckIfUnderTarget()
    {
        // Vérifie que le Starbit existe toujours.
        if (!IsStarbitValid(targetStarbit))
        {
            ReleaseTargetStarbit();
            return;
        }

        if (!IsStarbitValid(targetStarbit))
        {
            // Libère le Starbit réservé.
            ReleaseTargetStarbit();

            // Annule l'arrêt et la préparation du saut.
            state = State.Swimming;

            // Relance immédiatement la recherche.
            searchTimer = 0f;
            hasChosenStarbit = false;

            // Reprend l'animation de nage.
            TriggerAnimation("swim");

            return;
        }
        float targetX = targetStarbit.transform.position.x;
        float currentX = transform.position.x;

        float distanceX = targetX - currentX;

        if (Mathf.Abs(distanceX) <= horizontalTolerance)
        {
            // Nouvelle vérification juste avant l'arrêt.
            if (!IsStarbitValid(targetStarbit))
            {
                ReleaseTargetStarbit();
                return;
            }

            jumpX = currentX;

            transform.position = new Vector2(
                jumpX,
                originalSwimHeight
            );

            StartWaitingBeforeJump();
        }
    }

    private void StartWaitingBeforeJump()
    {

        if (!IsStarbitValid(targetStarbit))
        {
            ReleaseTargetStarbit();
            return;
        }
        if (anim_aim != null)
        {
            if (anim_aim.enabled)
                anim_aim.SetTrigger("aim");
            else
                anim_aim.enabled = true;
        }

        TriggerAnimation("wait_jump");
        state = State.WaitingBeforeJump;
    }

    private void UpdateWaitingBeforeJump()
    {
        if (IsStarbitValid(targetStarbit))
        {
            lastStarbitPosition = targetStarbit.transform.position;
        }
        else
        {
            ReleaseTargetStarbit();
        }

        jumpX = lastStarbitPosition.x;
        jumpTargetHeight = lastStarbitPosition.y;

        transform.position = new Vector2(
            jumpX,
            originalSwimHeight
        );
    }

    // =========================================================
    // SAUT STARBIT
    // =========================================================

    public void StartJump()
    {
        if (jump != null)
            jump.PlayJuice();

        TriggerAnimation("jump");

        if (IsStarbitValid(targetStarbit))
            lastStarbitPosition = targetStarbit.transform.position;


        jumpX = lastStarbitPosition.x;
        jumpTargetHeight = lastStarbitPosition.y;

        float heightDifference = Mathf.Abs(
            jumpTargetHeight - originalSwimHeight
        );

        currentJumpDuration = Mathf.Clamp(
            heightDifference / Mathf.Max(0.01f, jumpSpeed),
            minJumpDuration,
            maxJumpDuration
        );

        jumpTimer = 0f;

        transform.position = new Vector2(
            jumpX,
            originalSwimHeight
        );

        isChasingChuchu = false;
        state = State.JumpingUp;
    }

    private void UpdateJumpingUp()
    {
        if (!IsStarbitValid(targetStarbit))
            shouldChaseChuchuAfterJump = true;

        jumpTimer += Time.deltaTime;
        float t = jumpTimer / currentJumpDuration;

        if (t >= 1f)
        {
            transform.position = new Vector2(jumpX, jumpTargetHeight);
            apexTimer = apexDelay;
            state = State.WaitingAtTop;
            return;
        }

        t = Mathf.Clamp01(t);

        float movement = Mathf.Sin(t * Mathf.PI * 0.5f);

        float currentY = Mathf.Lerp(
            originalSwimHeight,
            jumpTargetHeight,
            movement
        );

        transform.position = new Vector2(jumpX, currentY);
    }

    private void UpdateWaitingAtTop()
    {
        if (!IsStarbitValid(targetStarbit))
            shouldChaseChuchuAfterJump = true;

        transform.position = new Vector2(jumpX, jumpTargetHeight);

        apexTimer -= Time.deltaTime;

        if (apexTimer <= 0f)
        {
            if (shouldChaseChuchuAfterJump)
            {
                ReleaseTargetStarbit();
                StartFalling();
                return;
            }

            EatStarbit();
        }
    }

    // =========================================================
    // MANGER LE STARBIT
    // =========================================================

    private void EatStarbit()
    {
        caughtStarbit = false;

        if (IsStarbitValid(targetStarbit))
        {
            float distance = Vector2.Distance(
                transform.position,
                targetStarbit.transform.position
            );

            if (distance <= eatDistance)
            {
                targetStarbit.Destroy_();
                PlayerPrefs.SetInt("fish_no_eat", 1);
                caughtStarbit = true;
            }
        }

        ReleaseTargetStarbit();

        if (caughtStarbit)
        {
            shouldChaseChuchuAfterJump = false;
            isChasingChuchu = false;
            hasChosenStarbit = false;

            StartFalling();
            return;
        }

        shouldChaseChuchuAfterJump = false;
        StartChasingChuchu();
    }

    // =========================================================
    // TRAQUE DE CHUCHU
    // =========================================================

    private void StartChasingChuchu()
    {
        ReleaseTargetStarbit();

        canmove = false;
        isChasingChuchu = true;

        chuchuJumpCount = 0;

        shouldChaseChuchuAfterJump = false;

        transform.position = new Vector2(
            transform.position.x,
            originalSwimHeight
        );

        SetAngryMode();
        state = State.ChasingChuchu;
    }

    public void delay_chase()
    {
        canmove = true;
    }

    private void UpdateChasingChuchu()
    {
        if (SC_player.instance == null)
        {
            StopChasingChuchu();
            return;
        }

        if (!canmove)
            return;

        Transform chuchu = SC_player.instance.transform;

        float distanceX =
            chuchu.position.x - transform.position.x;

        if (Mathf.Abs(distanceX) <= horizontalTolerance)
        {
            StartChuchuPreJump();
            return;
        }

        float direction = Mathf.Sign(distanceX);

        transform.position +=
            Vector3.right * direction * chaseSpeed * Time.deltaTime;

        transform.position = new Vector2(
            transform.position.x,
            originalSwimHeight
        );

        UpdateFacingDirection(direction > 0f);
    }

    // =========================================================
    // PREPARATION DU SAUT SUR CHUCHU
    // =========================================================

    private void StartChuchuPreJump()
    {
        TriggerAnimation("wait_jump");

        if (SC_player.instance == null)
        {
            StopChasingChuchu();
            return;
        }

        if (aim != null)
            aim.targetPoint = SC_player.instance.transform.position;

        if (anim_aim != null)
        {
            if (anim_aim.enabled)
                anim_aim.SetTrigger("aim");
            else
                anim_aim.enabled = true;
        }

        chuchuJumpTargetHeight =
            SC_player.instance.transform.position.y;

        transform.position = new Vector2(
            transform.position.x,
            originalSwimHeight
        );

        state = State.WaitingBeforeChuchuJump;
    }

    private void UpdateWaitingBeforeChuchuJump()
    {
        if (SC_player.instance == null)
        {
            StopChasingChuchu();
            return;
        }

        transform.position = new Vector2(
            transform.position.x,
            originalSwimHeight
        );
    }

    // =========================================================
    // SAUT SUR CHUCHU
    // =========================================================

    public void StartChuchuJump()
    {
        TriggerAnimation("jump");

        if (SC_player.instance == null)
        {
            StopChasingChuchu();
            return;
        }

        // Compte un saut à chaque déclenchement réel du saut.
        chuchuJumpCount++;

        chuchuJumpX = transform.position.x;

        float heightDifference = Mathf.Abs(
            chuchuJumpTargetHeight - originalSwimHeight
        );

        currentChuchuJumpDuration = Mathf.Clamp(
            heightDifference / Mathf.Max(0.01f, chuchuJumpSpeed),
            minChuchuJumpDuration,
            maxChuchuJumpDuration
        );

        transform.position = new Vector2(
            chuchuJumpX,
            originalSwimHeight
        );

        chuchuJumpTimer = 0f;

        isChasingChuchu = true;
        state = State.JumpingAtChuchu;
    }

    private void UpdateJumpingAtChuchu()
    {
        chuchuJumpTimer += Time.deltaTime;

        float t = chuchuJumpTimer / currentChuchuJumpDuration;

        if (t >= 1f)
        {
            transform.position = new Vector2(
                chuchuJumpX,
                chuchuJumpTargetHeight
            );

            chuchuApexTimer = chuchuApexDelay;
            state = State.WaitingAtChuchuTop;
            return;
        }

        t = Mathf.Clamp01(t);

        float movement = Mathf.Sin(t * Mathf.PI * 0.5f);

        float currentY = Mathf.Lerp(
            originalSwimHeight,
            chuchuJumpTargetHeight,
            movement
        );

        transform.position = new Vector2(chuchuJumpX, currentY);
    }

    private void UpdateWaitingAtChuchuTop()
    {
        transform.position = new Vector2(
            chuchuJumpX,
            chuchuJumpTargetHeight
        );

        chuchuApexTimer -= Time.deltaTime;

        if (chuchuApexTimer <= 0f)
            TryCatchChuchu();
    }

    // =========================================================
    // CAPTURE DE CHUCHU
    // =========================================================

    private void TryCatchChuchu()
    {
        if (SC_player.instance == null)
        {
            StartFallingFromChuchu();
            return;
        }

        float distance = Vector2.Distance(
            transform.position,
            SC_player.instance.transform.position
        );

        if (distance <= chuchuCatchDistance)
        {
            CatchChuchu();
            return;
        }

        StartFallingFromChuchu();
    }

    private void CatchChuchu()
    {
        Debug.Log("Le poisson a attrapé Chuchu !");
        StopChasingChuchu();
    }

    // =========================================================
    // CHUTE
    // =========================================================

    private void StartFallingFromChuchu()
    {
        TriggerAnimation("fall");

        fallTimer = 0f;

        jumpX = chuchuJumpX;
        jumpTargetHeight = chuchuJumpTargetHeight;

        isChasingChuchu = true;
        state = State.Falling;
    }

    private void StartFalling()
    {
        fallTimer = 0f;
        TriggerAnimation("fall");
        state = State.Falling;
    }

    private void UpdateFalling()
    {
        fallTimer += Time.deltaTime;

        float t = fallTimer / fallDuration;

        if (t >= 1f)
        {
            transform.position = new Vector2(
                jumpX,
                originalSwimHeight
            );

            if (isChasingChuchu)
            {
                if (big && water != null)
                    water.BigSplashAt(transform.position);

                TriggerAnimation("swim");

                // Arrêt après le nombre de sauts configuré.
                if (chuchuJumpCount >= chuchuJumpsBeforeStop)
                {
                    StopChasingChuchu();
                    return;
                }

                if (SC_player.instance == null)
                {
                    StopChasingChuchu();
                    return;
                }

                state = State.ChasingChuchu;
                return;
            }

            if (shouldChaseChuchuAfterJump)
            {
                shouldChaseChuchuAfterJump = false;
                StartChasingChuchu();
                return;
            }

            StartWaitingAfterJump();
            return;
        }

        t = Mathf.Clamp01(t);

        float currentY = Mathf.Lerp(
            jumpTargetHeight,
            originalSwimHeight,
            t
        );

        transform.position = new Vector2(jumpX, currentY);
    }

    // =========================================================
    // ATTENTE APRES LE SAUT
    // =========================================================

    private void StartWaitingAfterJump()
    {
        if (big && water != null)
            water.BigSplashAt(transform.position);

        postJumpTimer = postJumpDelay;

        if (currentstarbit == starbits_before_leave)
        {
            if (once && caughtStarbit)
            {
                sequenceFinished = true;
                LeaveScreen();
                return;
            }
        }

        currentstarbit++;

        TriggerAnimation("swim");
        state = State.WaitingAfterJump;
    }

    private void UpdateWaitingAfterJump()
    {
        transform.position = new Vector2(
            jumpX,
            originalSwimHeight
        );

        postJumpTimer -= Time.deltaTime;

        if (postJumpTimer <= 0f)
        {
            ReleaseTargetStarbit();

            if (currentstarbit == starbits_before_leave)
            {
                if (once)
                {
                    sequenceFinished = true;
                    LeaveScreen();
                    return;
                }
            }

            currentstarbit++;

            hasChosenStarbit = false;
            searchTimer = 0f;

            state = State.Swimming;
        }

        TriggerAnimation("swim");
    }

    // =========================================================
    // FIN DE LA TRAQUE
    // =========================================================

    private void StopChasingChuchu()
    {
        isChasingChuchu = false;

        chuchuJumpCount = 0;
        chuchuJumpTimer = 0f;
        chuchuApexTimer = 0f;

        canmove = true;

        transform.position = new Vector2(
            transform.position.x,
            originalSwimHeight
        );

        SetNormalMode();

        if (currentstarbit == starbits_before_leave)
        {
            if (once)
            {
                sequenceFinished = true;
                LeaveScreen();
                return;
            }
        }

        currentstarbit++;

        hasChosenStarbit = false;
        searchTimer = 0f;

        state = State.Swimming;
    }

    // =========================================================
    // SORTIE DE L'ECRAN
    // =========================================================

    private void LeaveScreen()
    {
        if (leavingScreen)
            return;

        leavingScreen = true;

        ReleaseTargetStarbit();

        isChasingChuchu = false;
        shouldChaseChuchuAfterJump = false;

        SetNormalMode();
        TriggerAnimation("swim");

        leaveStartPosition = transform.position;
    }

    private void UpdateLeavingScreen()
    {
        transform.position +=
            Vector3.right * swimDirection * swimSpeed * Time.deltaTime;

        UpdateFacingDirection();

        float distanceTravelled = Mathf.Abs(
            transform.position.x - leaveStartPosition.x
        );

        if (distanceTravelled >= leaveScreenDistance)
            gameObject.SetActive(false);
    }

    // =========================================================
    // DIRECTION ET ORIENTATION
    // =========================================================

    private void InitializeSwimDirection()
    {
        if (leftPoint == null || rightPoint == null)
        {
            swimDirection = 1;
            return;
        }

        float middleX =
            (leftPoint.position.x + rightPoint.position.x) * 0.5f;

        if (transform.position.x < middleX)
            swimDirection = 1;
        else
            swimDirection = -1;

        UpdateFacingDirection();
    }

    private void UpdateFacingDirection()
    {
        bool shouldFaceRight = swimDirection > 0;
        UpdateFacingDirection(shouldFaceRight);
    }

    private void UpdateFacingDirection(bool shouldFaceRight)
    {
        if (shouldFaceRight != isFacingRight)
        {
            isFacingRight = shouldFaceRight;

            Vector3 scale = transform.localScale;

            scale.x = Mathf.Abs(scale.x) *
                (isFacingRight ? 1f : -1f);

            transform.localScale = scale;
        }
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            maxStarbitDistance
        );

        if (targetStarbit != null)
        {
            Gizmos.DrawLine(
                transform.position,
                targetStarbit.transform.position
            );
        }

        if (SC_player.instance != null && isChasingChuchu)
        {
            Gizmos.DrawLine(
                transform.position,
                SC_player.instance.transform.position
            );

            Gizmos.DrawWireSphere(
                SC_player.instance.transform.position,
                chuchuCatchDistance
            );
        }

        if (leftPoint != null && rightPoint != null)
        {
            Vector3 left = new Vector3(
                leftPoint.position.x,
                transform.position.y,
                transform.position.z
            );

            Vector3 right = new Vector3(
                rightPoint.position.x,
                transform.position.y,
                transform.position.z
            );

            Gizmos.DrawLine(left, right);

            Gizmos.DrawWireSphere(left, 0.12f);
            Gizmos.DrawWireSphere(right, 0.12f);
        }
    }
}
