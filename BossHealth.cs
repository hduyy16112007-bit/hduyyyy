using UnityEngine;

/// <summary>
/// Quản lý:
/// - Máu Boss.
/// - Nhận damage.
/// - Hồi máu.
/// - Enrage / Phase 2.
/// - Immune / Armor.
/// - Trạng thái chết.
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
public class BossHealth : MonoBehaviour
{
    [Header("===== MÁU BOSS =====")]

    [SerializeField, Min(1)]
    private int maxHealth = 300;

    [SerializeField]
    private int currentHealth;

    [Header("===== ENRAGE / PHASE 2 =====")]

    [Tooltip(
        "Boss Enrage / Phase 2 khi máu bằng " +
        "hoặc thấp hơn tỷ lệ này."
    )]
    [SerializeField, Range(0.05f, 0.95f)]
    private float enrageHealthPercent = 0.5f;

    [Tooltip("Tốc độ Boss khi đã Enrage.")]
    [SerializeField, Min(0f)]
    private float enragedRunSpeed = 5f;

    [Header("===== DEATH =====")]

    [Tooltip("Thời gian chờ trước khi xóa Boss.")]
    [SerializeField, Min(0f)]
    private float destroyDelay = 0f;

    private Animator animator;
    private Rigidbody2D rb;

    private Collider2D[] bossColliders;

    private BossDefenseSkill defenseSkill;

    private bool isDead;
    private bool isEnraged;

    // =========================================================
    // PUBLIC
    // =========================================================

    public int CurrentHealth =>
        currentHealth;

    public int MaxHealth =>
        maxHealth;

    public bool IsDead =>
        isDead;

    public bool IsEnraged =>
        isEnraged;

    public float EnragedRunSpeed =>
        enragedRunSpeed;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        animator =
            GetComponent<Animator>();

        rb =
            GetComponent<Rigidbody2D>();

        defenseSkill =
            GetComponent<BossDefenseSkill>();

        bossColliders =
            GetComponentsInChildren<Collider2D>();

        currentHealth =
            maxHealth;
    }

    // =========================================================
    // TAKE DAMAGE
    // =========================================================

    public void TakeDamage(
        int damage)
    {
        if (isDead ||
            damage <= 0)
        {
            return;
        }

        int originalDamage =
            damage;

        // =====================================================
        // IMMUNE / ARMOR
        // =====================================================

        if (defenseSkill != null)
        {
            damage =
                defenseSkill
                    .ModifyIncomingDamage(
                        damage
                    );

            /*
             * Immune trả damage về 0.
             */
            if (damage <= 0)
            {
                Debug.Log(
                    "Boss đang IMMUNE -> " +
                    "miễn toàn bộ " +
                    originalDamage +
                    " damage."
                );

                return;
            }

            /*
             * Nếu Armor đã giảm damage.
             */
            if (damage <
                originalDamage)
            {
                Debug.Log(
                    "Boss ARMOR: " +
                    originalDamage +
                    " -> " +
                    damage +
                    " damage."
                );
            }
        }

        // =====================================================
        // TRỪ MÁU
        // =====================================================

        currentHealth -=
            damage;

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        Debug.Log(
            "Boss nhận " +
            damage +
            " damage. Máu còn: " +
            currentHealth +
            "/" +
            maxHealth
        );

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        CheckEnrage();
    }

    // =========================================================
    // HEAL
    // =========================================================

    public void Heal(
        int amount)
    {
        if (isDead ||
            amount <= 0)
        {
            return;
        }

        int healthBefore =
            currentHealth;

        currentHealth =
            Mathf.Clamp(
                currentHealth +
                amount,
                0,
                maxHealth
            );

        int actualHeal =
            currentHealth -
            healthBefore;

        Debug.Log(
            "Boss hồi " +
            actualHeal +
            " HP. Máu hiện tại: " +
            currentHealth +
            "/" +
            maxHealth
        );
    }

    // =========================================================
    // ENRAGE / PHASE 2
    // =========================================================

    private void CheckEnrage()
    {
        if (isDead ||
            isEnraged)
        {
            return;
        }

        int enrageHealth =
            Mathf.RoundToInt(
                maxHealth *
                enrageHealthPercent
            );

        if (currentHealth <=
            enrageHealth)
        {
            EnterEnrage();
        }
    }

    private void EnterEnrage()
    {
        if (isDead ||
            isEnraged)
        {
            return;
        }

        isEnraged = true;

        Debug.Log(
            "Boss đã vào PHASE 2 / ENRAGE!"
        );

        if (HasAnimatorParameter(
                "isEnrage",
                AnimatorControllerParameterType.Bool))
        {
            animator.SetBool(
                "isEnrage",
                true
            );
        }
    }

    // =========================================================
    // DEATH
    // =========================================================

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead =
            true;

        if (animator != null)
        {
            if (HasAnimatorParameter(
                    "isAttack",
                    AnimatorControllerParameterType.Trigger))
            {
                animator.ResetTrigger(
                    "isAttack"
                );
            }

            if (HasAnimatorParameter(
                    "isShoot",
                    AnimatorControllerParameterType.Trigger))
            {
                animator.ResetTrigger(
                    "isShoot"
                );
            }

            if (HasAnimatorParameter(
                    "isImmune",
                    AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(
                    "isImmune",
                    false
                );
            }

            if (HasAnimatorParameter(
                    "isArmor",
                    AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(
                    "isArmor",
                    false
                );
            }

            animator.enabled =
                false;
        }

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.simulated =
                false;
        }

        if (bossColliders != null)
        {
            foreach (
                Collider2D bossCollider
                in bossColliders)
            {
                if (bossCollider != null)
                {
                    bossCollider.enabled =
                        false;
                }
            }
        }

        Debug.Log(
            "Boss đã chết!"
        );

        Destroy(
            gameObject,
            destroyDelay
        );
    }

    // =========================================================
    // ANIMATOR PARAMETER CHECK
    // =========================================================

    private bool HasAnimatorParameter(
        string parameterName,
        AnimatorControllerParameterType parameterType)
    {
        if (animator == null)
        {
            return false;
        }

        foreach (
            AnimatorControllerParameter parameter
            in animator.parameters)
        {
            if (parameter.name ==
                    parameterName &&
                parameter.type ==
                    parameterType)
            {
                return true;
            }
        }

        return false;
    }
}