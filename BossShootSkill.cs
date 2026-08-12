using System.Collections;
using UnityEngine;

/// <summary>
/// Skill bắn cánh tay của Golem.
///
/// Không cần Animation Event.
/// Khi Boss bắt đầu Golem_Shoot:
/// - Chờ shootSpawnDelay.
/// - Tự Spawn Golem_Arm.
/// - Chờ hết shootLockTime.
/// - Mở khóa Boss.
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BossHealth))]
public class BossShootSkill : MonoBehaviour
{
    [Header("===== CÁNH TAY =====")]

    [Tooltip("Prefab Golem_Arm.")]
    [SerializeField]
    private Golem_Arm armPrefab;

    [Tooltip("Vị trí cánh tay được bắn ra.")]
    [SerializeField]
    private Transform shootPoint;

    [Header("===== KHOẢNG CÁCH =====")]

    [Tooltip("Khoảng cách gần nhất Boss được dùng Shoot.")]
    [SerializeField, Min(0f)]
    private float minShootDistance = 2f;

    [Tooltip("Khoảng cách xa nhất Boss được dùng Shoot.")]
    [SerializeField, Min(0.1f)]
    private float maxShootDistance = 8f;

    [Header("===== THỜI GIAN =====")]

    [Tooltip("Thời gian hồi Skill.")]
    [SerializeField, Min(0f)]
    private float shootCooldown = 5f;

    [Tooltip(
        "Sau bao nhiêu giây kể từ lúc animation bắt đầu " +
        "thì cánh tay được Spawn."
    )]
    [SerializeField, Min(0f)]
    private float shootSpawnDelay = 0.3f;

    [Tooltip(
        "Tổng thời gian Boss bị khóa khi dùng Golem_Shoot."
    )]
    [SerializeField, Min(0.1f)]
    private float shootLockTime = 0.8f;

    [Header("===== DAMAGE =====")]

    [SerializeField, Min(0)]
    private int normalShootDamage = 20;

    [SerializeField, Min(0)]
    private int enragedShootDamage = 35;

    [Header("===== ANIMATOR =====")]

    [Tooltip("Trigger Golem_Shoot.")]
    [SerializeField]
    private string shootTrigger = "isShoot";

    private Animator animator;
    private BossHealth bossHealth;

    private Transform player;

    private bool isShooting;
    private float nextShootTime;

    private Coroutine shootCoroutine;

    public bool IsShooting => isShooting;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        animator =
            GetComponent<Animator>();

        bossHealth =
            GetComponent<BossHealth>();
    }

    // =========================================================
    // KIỂM TRA CÓ THỂ SHOOT
    // =========================================================

    public bool CanShoot(
        float distanceToPlayer)
    {
        if (bossHealth == null ||
            bossHealth.IsDead)
        {
            return false;
        }

        if (isShooting)
        {
            return false;
        }

        if (Time.time < nextShootTime)
        {
            return false;
        }

        if (distanceToPlayer <
            minShootDistance)
        {
            return false;
        }

        if (distanceToPlayer >
            maxShootDistance)
        {
            return false;
        }

        return true;
    }

    // =========================================================
    // BẮT ĐẦU SHOOT
    // =========================================================

    public bool StartShoot(
        Transform playerTarget)
    {
        if (bossHealth == null ||
            bossHealth.IsDead)
        {
            return false;
        }

        if (isShooting)
        {
            return false;
        }

        if (playerTarget == null)
        {
            return false;
        }

        if (armPrefab == null)
        {
            Debug.LogWarning(
                "BossShootSkill: Chưa gán Arm Prefab.",
                gameObject
            );

            return false;
        }

        if (shootPoint == null)
        {
            Debug.LogWarning(
                "BossShootSkill: Chưa gán Shoot Point.",
                gameObject
            );

            return false;
        }

        player =
            playerTarget;

        isShooting =
            true;

        nextShootTime =
            Time.time +
            shootCooldown;

        // Không để Attack cũ chen vào.
        if (animator != null)
        {
            animator.ResetTrigger(
                "isAttack"
            );

            animator.ResetTrigger(
                shootTrigger
            );

            animator.SetTrigger(
                shootTrigger
            );
        }

        if (shootCoroutine != null)
        {
            StopCoroutine(
                shootCoroutine
            );
        }

        shootCoroutine =
            StartCoroutine(
                ShootRoutine()
            );

        Debug.Log(
            "Boss bắt đầu Golem_Shoot."
        );

        return true;
    }

    // =========================================================
    // SHOOT ROUTINE
    // =========================================================

    private IEnumerator ShootRoutine()
    {
        // Chờ tới đúng frame muốn bắn tay.
        yield return new WaitForSeconds(
            shootSpawnDelay
        );

        // Spawn tay.
        SpawnArm();

        /*
         * Chờ phần animation còn lại.
         *
         * Ví dụ:
         * shootLockTime = 0.8
         * shootSpawnDelay = 0.3
         *
         * thì chờ thêm 0.5 giây.
         */
        float remainingTime =
            shootLockTime -
            shootSpawnDelay;

        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(
                remainingTime
            );
        }

        // Mở khóa Boss.
        isShooting =
            false;

        shootCoroutine =
            null;

        Debug.Log(
            "Boss kết thúc Golem_Shoot."
        );
    }

    // =========================================================
    // SPAWN CÁNH TAY
    // =========================================================

    private void SpawnArm()
    {
        if (bossHealth == null ||
            bossHealth.IsDead)
        {
            return;
        }

        if (armPrefab == null ||
            shootPoint == null ||
            player == null)
        {
            Debug.LogWarning(
                "BossShootSkill: Không thể Spawn Golem_Arm.",
                gameObject
            );

            return;
        }

        Golem_Arm arm =
            Instantiate(
                armPrefab,
                shootPoint.position,
                Quaternion.identity
            );

        int currentDamage =
            bossHealth.IsEnraged
                ? enragedShootDamage
                : normalShootDamage;

        arm.Initialize(
            player,
            currentDamage
        );

        Debug.Log(
            "Boss đã Spawn Golem_Arm."
        );
    }

    // =========================================================
    // KHI SCRIPT BỊ TẮT
    // =========================================================

    private void OnDisable()
    {
        if (shootCoroutine != null)
        {
            StopCoroutine(
                shootCoroutine
            );

            shootCoroutine =
                null;
        }

        isShooting =
            false;
    }
}