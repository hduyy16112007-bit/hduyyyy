using UnityEngine;

/// <summary>
/// Cánh tay Boss bắn ra.
///
/// Chức năng:
/// - Dí theo Player.
/// - Xoay về phía Player.
/// - Chạm Player gây damage.
/// - Chỉ gây damage 1 lần.
/// - Tự biến mất sau một khoảng thời gian.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Golem_Arm : MonoBehaviour
{
    [Header("===== DI CHUYỂN =====")]

    [Tooltip("Tốc độ cánh tay dí Player.")]
    [SerializeField, Min(0f)]
    private float moveSpeed = 7f;

    [Tooltip("Bật nếu muốn cánh tay xoay về phía Player.")]
    [SerializeField]
    private bool rotateTowardPlayer = true;

    [Header("===== THỜI GIAN TỒN TẠI =====")]

    [Tooltip("Sau thời gian này cánh tay tự biến mất.")]
    [SerializeField, Min(0.1f)]
    private float lifeTime = 5f;

    [Header("===== DAMAGE =====")]

    [Tooltip("Damage mặc định. BossShootSkill sẽ truyền damage thực tế vào.")]
    [SerializeField, Min(0)]
    private int damage = 20;

    private Rigidbody2D rb;
    private Transform player;

    private bool hasHit;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        Collider2D armCollider =
            GetComponent<Collider2D>();

        if (armCollider != null)
        {
            armCollider.isTrigger = true;
        }
    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        /*
         * Nếu Boss chưa truyền Player vào
         * thì tự tìm Player.
         */
        if (player == null)
        {
            FindPlayer();
        }

        /*
         * Tự Destroy sau X giây.
         */
        Destroy(
            gameObject,
            lifeTime
        );
    }

    // =========================================================
    // KHỞI TẠO
    // =========================================================

    /// <summary>
    /// BossShootSkill gọi hàm này
    /// ngay sau khi Spawn cánh tay.
    /// </summary>
    public void Initialize(
        Transform playerTarget,
        int armDamage)
    {
        player = playerTarget;
        damage = armDamage;
    }

    // =========================================================
    // DI CHUYỂN
    // =========================================================

    private void FixedUpdate()
    {
        if (hasHit)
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

        Vector2 currentPosition =
            rb.position;

        Vector2 targetPosition =
            player.position;

        Vector2 direction =
            (
                targetPosition -
                currentPosition
            ).normalized;

        // =============================================
        // DÍ PLAYER
        // =============================================

        Vector2 newPosition =
            Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                moveSpeed *
                Time.fixedDeltaTime
            );

        rb.MovePosition(
            newPosition
        );

        // =============================================
        // XOAY VỀ PLAYER
        // =============================================

        if (rotateTowardPlayer &&
            direction.sqrMagnitude > 0.001f)
        {
            float angle =
                Mathf.Atan2(
                    direction.y,
                    direction.x
                ) *
                Mathf.Rad2Deg;

            transform.rotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    angle
                );
        }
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
    // CHẠM PLAYER
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        if (hasHit)
        {
            return;
        }

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        /*
         * Không phải Player thì bỏ qua.
         */
        if (playerHealth == null)
        {
            return;
        }

        hasHit = true;

        playerHealth.TakeDamage(
            damage,
            transform.position
        );

        Debug.Log(
            "Golem_Arm gây " +
            damage +
            " damage cho Player."
        );

        Destroy(gameObject);
    }
}