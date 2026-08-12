using UnityEngine;

/// <summary>
/// Script trung tâm của Boss.
///
/// Chức năng:
/// - Tìm Player.
/// - Dí Player.
/// - Attack thường.
/// - Skill bắn Golem_Arm.
/// - Lật hướng.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BossHealth))]
[RequireComponent(typeof(BossAttack))]
[RequireComponent(typeof(BossShootSkill))]
public class Boss : MonoBehaviour
{
    [Header("===== PLAYER =====")]

    [SerializeField]
    private Transform player;

    [Header("===== DI CHUYỂN =====")]

    [Tooltip("Tốc độ Boss dí Player.")]
    [SerializeField, Min(0f)]
    private float moveSpeed = 3f;

    [Tooltip("Khoảng cách Boss Attack thường.")]
    [SerializeField, Min(0.1f)]
    private float attackRange = 1.5f;

    [Header("===== ATTACK =====")]

    [SerializeField]
    private string attackTrigger = "isAttack";

    [Header("===== LẬT HƯỚNG =====")]

    [Tooltip("Bật nếu Sprite gốc nhìn sang phải.")]
    [SerializeField]
    private bool spriteFacesRight = true;

    [SerializeField, Min(0f)]
    private float flipDeadZone = 0.05f;

    private Rigidbody2D rb;
    private Animator animator;

    private BossHealth bossHealth;
    private BossAttack bossAttack;
    private BossShootSkill bossShootSkill;

    private Vector3 originalScale;
    private bool facingRight;

    public Transform Player => player;

    public bool IsDead =>
        bossHealth != null &&
        bossHealth.IsDead;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        rb =
            GetComponent<Rigidbody2D>();

        animator =
            GetComponent<Animator>();

        bossHealth =
            GetComponent<BossHealth>();

        bossAttack =
            GetComponent<BossAttack>();

        bossShootSkill =
            GetComponent<BossShootSkill>();

        originalScale =
            transform.localScale;

        facingRight =
            spriteFacesRight;
    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        FindPlayer();
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (IsDead)
        {
            return;
        }

        if (player == null)
        {
            FindPlayer();

            if (player == null)
            {
                return;
            }
        }

        FacePlayer();
    }

    // =========================================================
    // FIXED UPDATE
    // =========================================================

    private void FixedUpdate()
    {
        if (IsDead)
        {
            StopMoving();
            return;
        }

        if (player == null)
        {
            StopMoving();
            return;
        }

        // =============================================
        // ĐANG ATTACK
        // =============================================

        if (bossAttack != null &&
            bossAttack.IsAttacking)
        {
            StopMoving();
            return;
        }

        // =============================================
        // ĐANG SHOOT
        // =============================================

        if (bossShootSkill != null &&
            bossShootSkill.IsShooting)
        {
            StopMoving();
            return;
        }

        float distanceX =
            Mathf.Abs(
                player.position.x -
                transform.position.x
            );

        // =============================================
        // 1. PLAYER GẦN → ATTACK TRƯỚC
        // =============================================

        if (distanceX <= attackRange)
        {
            StopMoving();

            TryAttack();

            return;
        }

        // =============================================
        // 2. PLAYER XA HƠN → XÉT SHOOT
        // =============================================

        if (bossShootSkill != null &&
            bossShootSkill.CanShoot(
                distanceX
            ))
        {
            StopMoving();

            FacePlayer();

            if (bossShootSkill.StartShoot(
                    player))
            {
                return;
            }
        }

        // =============================================
        // 3. KHÔNG ATTACK/SHOOT → DÍ PLAYER
        // =============================================

        ChasePlayer();
    }

    // =========================================================
    // CHASE
    // =========================================================

    private void ChasePlayer()
    {
        if (player == null ||
            rb == null)
        {
            return;
        }

        float differenceX =
            player.position.x -
            transform.position.x;

        if (Mathf.Abs(differenceX)
            <= flipDeadZone)
        {
            StopMoving();
            return;
        }

        float direction =
            Mathf.Sign(
                differenceX
            );

        rb.linearVelocity =
            new Vector2(
                direction *
                GetCurrentMoveSpeed(),

                rb.linearVelocity.y
            );
    }

    // =========================================================
    // SPEED
    // =========================================================

    private float GetCurrentMoveSpeed()
    {
        if (bossHealth != null &&
            bossHealth.IsEnraged)
        {
            return bossHealth.EnragedRunSpeed;
        }

        return moveSpeed;
    }

    // =========================================================
    // STOP
    // =========================================================

    private void StopMoving()
    {
        if (rb == null)
        {
            return;
        }

        rb.linearVelocity =
            new Vector2(
                0f,
                rb.linearVelocity.y
            );
    }

    // =========================================================
    // ATTACK
    // =========================================================

    private void TryAttack()
    {
        if (animator == null ||
            bossAttack == null)
        {
            return;
        }

        if (!bossAttack.CanStartAttack)
        {
            return;
        }

        FacePlayer();

        bossAttack.StartAttack();

        // Không để Shoot cũ chen vào.
        animator.ResetTrigger(
            "isShoot"
        );

        animator.ResetTrigger(
            attackTrigger
        );

        animator.SetTrigger(
            attackTrigger
        );

        Debug.Log(
            "Boss bắt đầu Attack thường."
        );
    }

    // =========================================================
    // TÌM PLAYER
    // =========================================================

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag(
                "Player"
            );

        if (playerObject != null)
        {
            player =
                playerObject.transform;
        }
    }

    // =========================================================
    // DAMAGE
    // =========================================================

    public void TakeDamage(
        int damage)
    {
        if (bossHealth == null)
        {
            return;
        }

        bossHealth.TakeDamage(
            damage
        );
    }

    // =========================================================
    // FLIP
    // =========================================================

    private void FacePlayer()
    {
        if (player == null)
        {
            return;
        }

        float directionX =
            player.position.x -
            transform.position.x;

        if (Mathf.Abs(directionX)
            <= flipDeadZone)
        {
            return;
        }

        if (directionX > 0f &&
            !facingRight)
        {
            Flip(true);
        }
        else if (
            directionX < 0f &&
            facingRight)
        {
            Flip(false);
        }
    }

    private void Flip(
        bool faceRight)
    {
        facingRight =
            faceRight;

        float direction =
            facingRight
                ? 1f
                : -1f;

        transform.localScale =
            new Vector3(
                Mathf.Abs(
                    originalScale.x
                ) *
                direction,

                originalScale.y,
                originalScale.z
            );
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color =
            Color.blue;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}