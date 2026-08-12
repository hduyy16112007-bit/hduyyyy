using UnityEngine;

/// <summary>
/// Quản lý Attack thường của Boss.
///
/// Animation Event:
/// - BeginAttack
/// - DealDamage
/// - EndAttack
/// </summary>
[RequireComponent(typeof(BossHealth))]
public class BossAttack : MonoBehaviour
{
    [Header("===== VÙNG GÂY DAMAGE =====")]

    [Tooltip("GameObject con đặt trước mặt Boss.")]
    [SerializeField]
    private Transform attackPoint;

    [Tooltip("Chỉ chọn Layer Player.")]
    [SerializeField]
    private LayerMask playerLayer;

    [Tooltip("Bán kính vùng gây damage.")]
    [SerializeField, Min(0.01f)]
    private float attackRadius = 0.8f;

    [Header("===== DAMAGE =====")]

    [SerializeField, Min(0)]
    private int normalDamage = 10;

    [SerializeField, Min(0)]
    private int enragedDamage = 20;

    [Header("===== COOLDOWN =====")]

    [Tooltip("Thời gian chờ giữa hai lần Attack.")]
    [SerializeField, Min(0f)]
    private float attackCooldown = 1.2f;

    private BossHealth bossHealth;

    private bool damageAlreadyDealt;
    private bool isAttacking;

    private float nextAttackTime;

    public bool IsAttacking =>
        isAttacking;

    public bool CanStartAttack =>
        !isAttacking &&
        bossHealth != null &&
        !bossHealth.IsDead &&
        Time.time >= nextAttackTime;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        bossHealth =
            GetComponent<BossHealth>();
    }

    // =========================================================
    // START ATTACK
    // =========================================================

    public void StartAttack()
    {
        if (!CanStartAttack)
        {
            return;
        }

        isAttacking =
            true;

        damageAlreadyDealt =
            false;

        /*
         * Bắt đầu cooldown.
         */
        nextAttackTime =
            Time.time +
            attackCooldown;
    }

    // =========================================================
    // ANIMATION EVENT
    // =========================================================

    public void BeginAttack()
    {
        damageAlreadyDealt =
            false;

        isAttacking =
            true;
    }

    // =========================================================
    // DAMAGE
    // =========================================================

    public void DealDamage()
    {
        if (damageAlreadyDealt)
        {
            return;
        }

        if (bossHealth == null ||
            bossHealth.IsDead ||
            attackPoint == null)
        {
            return;
        }

        damageAlreadyDealt =
            true;

        Collider2D playerCollider =
            Physics2D.OverlapCircle(
                attackPoint.position,
                attackRadius,
                playerLayer
            );

        if (playerCollider == null)
        {
            return;
        }

        PlayerHealth playerHealth =
            playerCollider
                .GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.LogWarning(
                "BossAttack: Không tìm thấy PlayerHealth.",
                playerCollider.gameObject
            );

            return;
        }

        int currentDamage =
            bossHealth.IsEnraged
                ? enragedDamage
                : normalDamage;

        playerHealth.TakeDamage(
            currentDamage,
            transform.position
        );

        Debug.Log(
            "Boss gây " +
            currentDamage +
            " damage cho Player."
        );
    }

    // =========================================================
    // END ATTACK
    // =========================================================

    public void EndAttack()
    {
        damageAlreadyDealt =
            false;

        isAttacking =
            false;
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
        {
            return;
        }

        Gizmos.color =
            Color.red;

        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRadius
        );
    }
}