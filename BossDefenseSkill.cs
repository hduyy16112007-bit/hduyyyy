using System.Collections;
using UnityEngine;

/// <summary>
/// Quản lý 2 Defense Skill của Boss Phase 2.
///
/// ============================================================
/// IMMUNE
/// ============================================================
/// - Chỉ sử dụng khi HP <= 25% Max HP.
/// - Hồi 50 HP khi kích hoạt.
/// - Miễn 100% damage.
/// - Boss đứng yên.
/// - Không Attack.
/// - Không Shoot.
/// - Duration mặc định: 5 giây.
/// - Cooldown mặc định: 40 giây.
/// - Animation chạy 1 lần rồi giữ frame cuối.
///
/// ============================================================
/// ARMOR
/// ============================================================
/// - Chỉ sử dụng ở Phase 2.
/// - Giảm 80% damage.
/// - Boss vẫn di chuyển.
/// - Boss vẫn Attack.
/// - Boss vẫn Shoot.
/// - Duration mặc định: 10 giây.
/// - Cooldown mặc định: 40 giây.
/// - Animation chạy 1 lần rồi giữ frame cuối.
/// </summary>
[RequireComponent(typeof(Boss))]
[RequireComponent(typeof(BossHealth))]
[RequireComponent(typeof(BossAttack))]
[RequireComponent(typeof(BossShootSkill))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
public class BossDefenseSkill : MonoBehaviour
{
    // =========================================================
    // IMMUNE
    // =========================================================

    [Header("===== IMMUNE =====")]

    [Tooltip(
        "Boss chỉ được sử dụng Immune " +
        "khi HP <= tỷ lệ này."
    )]
    [SerializeField, Range(0.01f, 1f)]
    private float immuneHealthThreshold = 0.25f;

    [Tooltip(
        "Thời gian Immune tồn tại."
    )]
    [SerializeField, Min(0.1f)]
    private float immuneDuration = 5f;

    [Tooltip(
        "Cooldown Immune. " +
        "Bắt đầu tính SAU KHI Immune kết thúc."
    )]
    [SerializeField, Min(0f)]
    private float immuneCooldown = 40f;

    [Tooltip(
        "Lượng HP Boss hồi khi kích hoạt Immune."
    )]
    [SerializeField, Min(0)]
    private int immuneHealAmount = 50;

    // =========================================================
    // ARMOR
    // =========================================================

    [Header("===== ARMOR =====")]

    [Tooltip(
        "Thời gian Armor tồn tại."
    )]
    [SerializeField, Min(0.1f)]
    private float armorDuration = 10f;

    [Tooltip(
        "Cooldown Armor. " +
        "Bắt đầu tính SAU KHI Armor kết thúc."
    )]
    [SerializeField, Min(0f)]
    private float armorCooldown = 40f;

    [Tooltip(
        "0.8 = giảm 80% damage. " +
        "Boss chỉ nhận 20% damage."
    )]
    [SerializeField, Range(0f, 1f)]
    private float armorDamageReduction = 0.8f;

    // =========================================================
    // AI
    // =========================================================

    [Header("===== DEFENSE AI =====")]

    [Tooltip(
        "Sau khi Defense Skill kết thúc, " +
        "chờ bao lâu trước khi xét Defense Skill khác."
    )]
    [SerializeField, Min(0f)]
    private float delayBetweenDefenseSkills = 2f;

    [Tooltip(
        "Khoảng thời gian giữa mỗi lần " +
        "kiểm tra khả năng dùng Defense Skill."
    )]
    [SerializeField, Min(0.05f)]
    private float skillCheckInterval = 0.25f;

    // =========================================================
    // ANIMATOR
    // =========================================================

    [Header("===== ANIMATOR =====")]

    [Tooltip("Bool điều khiển Golem_Immune.")]
    [SerializeField]
    private string immuneBool = "isImmune";

    [Tooltip("Bool điều khiển Golem_Armor.")]
    [SerializeField]
    private string armorBool = "isArmor";

    [Tooltip(
        "State nền Phase 2 của Boss."
    )]
    [SerializeField]
    private string phase2BaseStateName = "Golem_Glowing";

    // =========================================================
    // COMPONENT
    // =========================================================

    private Boss boss;
    private BossHealth bossHealth;

    private BossAttack bossAttack;
    private BossShootSkill bossShootSkill;

    private Animator animator;
    private Rigidbody2D rb;

    // =========================================================
    // STATE
    // =========================================================

    private bool isUsingDefenseSkill;

    private bool isImmune;
    private bool hasArmor;

    private float nextImmuneReadyTime;
    private float nextArmorReadyTime;

    private float nextSkillCheckTime;
    private float nextDefenseDecisionTime;

    private Coroutine defenseCoroutine;

    // =========================================================
    // PUBLIC
    // =========================================================

    public bool IsUsingDefenseSkill =>
        isUsingDefenseSkill;

    public bool IsImmune =>
        isImmune;

    public bool HasArmor =>
        hasArmor;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        boss =
            GetComponent<Boss>();

        bossHealth =
            GetComponent<BossHealth>();

        bossAttack =
            GetComponent<BossAttack>();

        bossShootSkill =
            GetComponent<BossShootSkill>();

        animator =
            GetComponent<Animator>();

        rb =
            GetComponent<Rigidbody2D>();
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        // Boss chết.
        if (bossHealth == null ||
            bossHealth.IsDead)
        {
            return;
        }

        // =====================================================
        // CHỈ PHASE 2
        // =====================================================

        /*
         * BossHealth.IsEnraged hiện tại
         * chính là Phase 2 của Boss.
         */
        if (!bossHealth.IsEnraged)
        {
            return;
        }

        // =====================================================
        // IMMUNE
        // =====================================================

        /*
         * Immune khóa hoàn toàn hành động Boss.
         */
        if (isImmune)
        {
            StopBossMovement();
            return;
        }

        // =====================================================
        // ARMOR
        // =====================================================

        /*
         * Armor KHÔNG khóa Boss.
         *
         * Boss.cs vẫn chạy nên Boss vẫn:
         * - Chase
         * - Attack
         * - Shoot
         *
         * Nhưng trong thời gian Armor
         * không được bật thêm Defense Skill.
         */
        if (hasArmor)
        {
            return;
        }

        // =====================================================
        // CHECK INTERVAL
        // =====================================================

        if (Time.time <
            nextSkillCheckTime)
        {
            return;
        }

        nextSkillCheckTime =
            Time.time +
            skillCheckInterval;

        if (Time.time <
            nextDefenseDecisionTime)
        {
            return;
        }

        // =====================================================
        // KHÔNG CHEN ATTACK
        // =====================================================

        if (bossAttack != null &&
            bossAttack.IsAttacking)
        {
            return;
        }

        // =====================================================
        // KHÔNG CHEN SHOOT
        // =====================================================

        if (bossShootSkill != null &&
            bossShootSkill.IsShooting)
        {
            return;
        }

        // =====================================================
        // PHẢI ĐANG Ở GOLEM_GLOWING
        // =====================================================

        /*
         * Defense Skill chỉ được bắt đầu
         * khi Boss đang ở trạng thái nền Phase 2.
         */
        if (!IsBossInPhase2BaseState())
        {
            return;
        }

        // =====================================================
        // IMMUNE CÓ DÙNG ĐƯỢC KHÔNG
        // =====================================================

        /*
         * Immune cần:
         *
         * - Cooldown xong.
         * - HP <= 25%.
         */
        bool canUseImmune =
            Time.time >=
            nextImmuneReadyTime &&
            IsLowEnoughForImmune();

        // =====================================================
        // ARMOR CÓ DÙNG ĐƯỢC KHÔNG
        // =====================================================

        bool canUseArmor =
            Time.time >=
            nextArmorReadyTime;

        if (!canUseImmune &&
            !canUseArmor)
        {
            return;
        }

        // =====================================================
        // RANDOM
        // =====================================================

        /*
         * Nếu cả Immune và Armor đều dùng được
         * thì random 50/50.
         */
        if (canUseImmune &&
            canUseArmor)
        {
            if (Random.value < 0.5f)
            {
                StartImmune();
            }
            else
            {
                StartArmor();
            }

            return;
        }

        /*
         * Chỉ Immune dùng được.
         */
        if (canUseImmune)
        {
            StartImmune();
            return;
        }

        /*
         * Chỉ Armor dùng được.
         */
        if (canUseArmor)
        {
            StartArmor();
        }
    }

    // =========================================================
    // CHECK HP IMMUNE
    // =========================================================

    private bool IsLowEnoughForImmune()
    {
        if (bossHealth == null ||
            bossHealth.MaxHealth <= 0)
        {
            return false;
        }

        float currentHealthPercent =
            (float)bossHealth.CurrentHealth /
            bossHealth.MaxHealth;

        return currentHealthPercent <=
            immuneHealthThreshold;
    }

    // =========================================================
    // START IMMUNE
    // =========================================================

    private void StartImmune()
    {
        if (isUsingDefenseSkill)
        {
            return;
        }

        /*
         * Kiểm tra HP lần nữa để bảo hiểm.
         */
        if (!IsLowEnoughForImmune())
        {
            return;
        }

        if (Time.time <
            nextImmuneReadyTime)
        {
            return;
        }

        if (defenseCoroutine != null)
        {
            StopCoroutine(
                defenseCoroutine
            );
        }

        defenseCoroutine =
            StartCoroutine(
                ImmuneRoutine()
            );
    }

    // =========================================================
    // IMMUNE ROUTINE
    // =========================================================

    private IEnumerator ImmuneRoutine()
    {
        isUsingDefenseSkill =
            true;

        isImmune =
            true;

        hasArmor =
            false;

        // =====================================================
        // DỪNG BOSS
        // =====================================================

        StopBossMovement();

        /*
         * Tạm tắt Boss.cs.
         *
         * Trong Immune:
         * - Không Chase.
         * - Không Attack.
         * - Không Shoot.
         */
        if (boss != null)
        {
            boss.enabled =
                false;
        }

        // =====================================================
        // ANIMATOR
        // =====================================================

        if (animator != null)
        {
            /*
             * Xóa Attack/Shoot cũ.
             */
            animator.ResetTrigger(
                "isAttack"
            );

            animator.ResetTrigger(
                "isShoot"
            );

            /*
             * Không Armor cùng lúc.
             */
            animator.SetBool(
                armorBool,
                false
            );

            /*
             * Bật Immune.
             */
            animator.SetBool(
                immuneBool,
                true
            );
        }

        // =====================================================
        // HỒI 50 HP
        // =====================================================

        if (bossHealth != null)
        {
            bossHealth.Heal(
                immuneHealAmount
            );
        }

        Debug.Log(
            "Boss dùng IMMUNE | " +
            "Hồi " +
            immuneHealAmount +
            " HP | " +
            "Miễn 100% damage."
        );

        // =====================================================
        // GIỮ IMMUNE 5 GIÂY
        // =====================================================

        float timer = 0f;

        while (timer <
               immuneDuration)
        {
            if (bossHealth == null ||
                bossHealth.IsDead)
            {
                break;
            }

            /*
             * Trong suốt Immune,
             * Boss luôn đứng yên.
             */
            StopBossMovement();

            timer +=
                Time.deltaTime;

            yield return null;
        }

        // =====================================================
        // HẾT IMMUNE
        // =====================================================

        isImmune =
            false;

        if (animator != null &&
            bossHealth != null &&
            !bossHealth.IsDead)
        {
            /*
             * Khi false:
             *
             * Golem_Immune
             *      ↓
             * Golem_Glowing
             */
            animator.SetBool(
                immuneBool,
                false
            );
        }

        // =====================================================
        // COOLDOWN IMMUNE 40S
        // =====================================================

        /*
         * Cooldown bắt đầu SAU KHI
         * Duration 5 giây kết thúc.
         */
        nextImmuneReadyTime =
            Time.time +
            immuneCooldown;

        isUsingDefenseSkill =
            false;

        nextDefenseDecisionTime =
            Time.time +
            delayBetweenDefenseSkills;

        // =====================================================
        // BẬT BOSS.CS TRỞ LẠI
        // =====================================================

        if (boss != null &&
            bossHealth != null &&
            !bossHealth.IsDead)
        {
            boss.enabled =
                true;
        }

        defenseCoroutine =
            null;

        Debug.Log(
            "Boss hết IMMUNE | " +
            "Cooldown = " +
            immuneCooldown +
            " giây."
        );
    }

    // =========================================================
    // START ARMOR
    // =========================================================

    private void StartArmor()
    {
        if (isUsingDefenseSkill)
        {
            return;
        }

        if (Time.time <
            nextArmorReadyTime)
        {
            return;
        }

        if (defenseCoroutine != null)
        {
            StopCoroutine(
                defenseCoroutine
            );
        }

        defenseCoroutine =
            StartCoroutine(
                ArmorRoutine()
            );
    }

    // =========================================================
    // ARMOR ROUTINE
    // =========================================================

    private IEnumerator ArmorRoutine()
    {
        isUsingDefenseSkill =
            true;

        hasArmor =
            true;

        isImmune =
            false;

        /*
         * QUAN TRỌNG:
         *
         * KHÔNG:
         *
         * boss.enabled = false;
         *
         * KHÔNG:
         *
         * StopBossMovement();
         *
         * Vì Armor vẫn cho Boss:
         * - Di chuyển.
         * - Attack.
         * - Shoot.
         */

        // =====================================================
        // ANIMATOR
        // =====================================================

        if (animator != null)
        {
            animator.SetBool(
                immuneBool,
                false
            );

            animator.SetBool(
                armorBool,
                true
            );
        }

        Debug.Log(
            "Boss dùng ARMOR | " +
            "Giảm " +
            Mathf.RoundToInt(
                armorDamageReduction *
                100f
            ) +
            "% damage | Duration = " +
            armorDuration +
            " giây."
        );

        // =====================================================
        // GIỮ ARMOR 10 GIÂY
        // =====================================================

        float timer = 0f;

        while (timer <
               armorDuration)
        {
            if (bossHealth == null ||
                bossHealth.IsDead)
            {
                break;
            }

            /*
             * Không khóa movement.
             * Không khóa Attack.
             * Không khóa Shoot.
             */

            timer +=
                Time.deltaTime;

            yield return null;
        }

        // =====================================================
        // HẾT ARMOR
        // =====================================================

        hasArmor =
            false;

        if (animator != null &&
            bossHealth != null &&
            !bossHealth.IsDead)
        {
            /*
             * Khi Armor kết thúc:
             *
             * isArmor = false
             *
             * → trở về Golem_Glowing.
             */
            animator.SetBool(
                armorBool,
                false
            );
        }

        // =====================================================
        // COOLDOWN ARMOR 40S
        // =====================================================

        /*
         * Cooldown chỉ bắt đầu
         * SAU KHI 10 giây Armor kết thúc.
         */
        nextArmorReadyTime =
            Time.time +
            armorCooldown;

        isUsingDefenseSkill =
            false;

        nextDefenseDecisionTime =
            Time.time +
            delayBetweenDefenseSkills;

        defenseCoroutine =
            null;

        Debug.Log(
            "Boss hết ARMOR | " +
            "Cooldown = " +
            armorCooldown +
            " giây."
        );
    }

    // =========================================================
    // MODIFY DAMAGE
    // =========================================================

    public int ModifyIncomingDamage(
        int originalDamage)
    {
        if (originalDamage <= 0)
        {
            return 0;
        }

        // =====================================================
        // IMMUNE = MIỄN 100%
        // =====================================================

        if (isImmune)
        {
            return 0;
        }

        // =====================================================
        // ARMOR = GIẢM 80%
        // =====================================================

        if (hasArmor)
        {
            /*
             * armorDamageReduction = 0.8
             *
             * Damage còn lại:
             *
             * 1 - 0.8 = 0.2
             *
             * Boss nhận 20%.
             */
            float damageMultiplier =
                1f -
                armorDamageReduction;

            int reducedDamage =
                Mathf.RoundToInt(
                    originalDamage *
                    damageMultiplier
                );

            /*
             * Armor không phải Immune.
             *
             * Nếu Player gây damage > 0
             * thì Boss nhận tối thiểu 1 damage.
             */
            return Mathf.Max(
                1,
                reducedDamage
            );
        }

        // Không có Defense Skill.
        return originalDamage;
    }

    // =========================================================
    // CHECK GOLEM_GLOWING
    // =========================================================

    private bool IsBossInPhase2BaseState()
    {
        if (animator == null)
        {
            return false;
        }

        /*
         * Không bật Defense Skill
         * giữa transition.
         */
        if (animator.IsInTransition(0))
        {
            return false;
        }

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        return state.IsName(
            phase2BaseStateName
        );
    }

    // =========================================================
    // STOP MOVEMENT
    // =========================================================

    private void StopBossMovement()
    {
        if (rb == null ||
            !rb.simulated)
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
    // ON DISABLE
    // =========================================================

    private void OnDisable()
    {
        isUsingDefenseSkill =
            false;

        isImmune =
            false;

        hasArmor =
            false;

        if (animator != null)
        {
            animator.SetBool(
                immuneBool,
                false
            );

            animator.SetBool(
                armorBool,
                false
            );
        }
    }
}