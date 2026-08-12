using UnityEngine;

/// <summary>
/// Rain Soul của Undead.
///
/// Cơ chế:
/// - Khi được spawn, lấy vị trí Player hiện tại làm tâm mưa.
/// - Random X xung quanh Player để không rơi thành 1 hàng.
/// - Random nhẹ độ cao và tốc độ.
/// - Nếu có Ground/Platform phía trên Player,
///   Soul sẽ tự spawn bên DƯỚI platform đó.
/// - Sau khi spawn, Soul chỉ rơi xuống, không dí Player.
/// - Chạm Player -> damage + Destroy.
/// - Chạm Ground -> Destroy.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class UndeadRainSoul : MonoBehaviour
{
    // =========================================================
    // NATURAL RAIN
    // =========================================================

    [Header("===== NATURAL RAIN =====")]

    [Tooltip(
        "Độ rộng vùng mưa xung quanh Player.\n" +
        "Ví dụ 6 = random từ -3 đến +3 quanh Player."
    )]
    [SerializeField]
    private float rainWidth = 6f;


    [Tooltip(
        "Random thêm độ cao để các Soul không nằm cùng một hàng ngang."
    )]
    [SerializeField]
    private float spawnHeightRandom = 1.5f;


    [Tooltip(
        "Random tốc độ rơi. Ví dụ 2 = tốc độ +/-2."
    )]
    [SerializeField]
    private float fallSpeedRandom = 2f;


    [Tooltip(
        "Độ lệch ngang nhẹ khi rơi để trông tự nhiên hơn.\n" +
        "Đặt 0 nếu muốn rơi thẳng tuyệt đối."
    )]
    [SerializeField]
    private float horizontalDriftMax = 0.35f;


    // =========================================================
    // CEILING / PLATFORM CHECK
    // =========================================================

    [Header("===== PLATFORM CHECK =====")]

    [Tooltip(
        "Raycast bắt đầu cao hơn Player một chút để tránh " +
        "bắt nhầm Collider dưới chân."
    )]
    [SerializeField]
    private float ceilingCheckStartOffset = 0.3f;


    [Tooltip(
        "Soul sẽ spawn thấp hơn mặt dưới Platform khoảng này."
    )]
    [SerializeField]
    private float ceilingSpawnOffset = 0.15f;


    [Tooltip(
        "Khoảng tối thiểu Soul cố gắng spawn cao hơn Player " +
        "khi không có Platform chắn."
    )]
    [SerializeField]
    private float minimumFallHeight = 2f;


    // =========================================================
    // RUNTIME DATA
    // =========================================================

    private float fallSpeed;

    private float actualFallSpeed;

    private float horizontalDrift;

    private int damage;

    private LayerMask groundLayer;

    private float lifetime;


    private Rigidbody2D rb;

    private Collider2D rainCollider;


    private bool initialized;

    private bool finished;


    private float lifeTimer;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        rb =
            GetComponent<Rigidbody2D>();

        rainCollider =
            GetComponent<Collider2D>();


        rainCollider.isTrigger =
            true;


        rb.bodyType =
            RigidbodyType2D.Kinematic;


        rb.gravityScale =
            0f;


        rb.freezeRotation =
            true;


        rb.linearVelocity =
            Vector2.zero;
    }


    // =========================================================
    // INITIALIZE
    // =========================================================

    public void Initialize(
        float newFallSpeed,
        int newDamage,
        LayerMask newGroundLayer,
        float newLifetime)
    {
        fallSpeed =
            Mathf.Max(
                0.1f,
                newFallSpeed
            );


        damage =
            Mathf.Max(
                1,
                newDamage
            );


        groundLayer =
            newGroundLayer;


        lifetime =
            Mathf.Max(
                0.1f,
                newLifetime
            );


        // =====================================================
        // RANDOM SPEED
        // =====================================================

        actualFallSpeed =
            fallSpeed +
            Random.Range(
                -fallSpeedRandom,
                fallSpeedRandom
            );


        actualFallSpeed =
            Mathf.Max(
                0.5f,
                actualFallSpeed
            );


        // =====================================================
        // RANDOM DRIFT
        // =====================================================

        horizontalDrift =
            Random.Range(
                -horizontalDriftMax,
                horizontalDriftMax
            );


        // =====================================================
        // FIX SPAWN POSITION
        // =====================================================

        SetupNaturalRainSpawn();


        lifeTimer =
            0f;


        initialized =
            true;


        finished =
            false;
    }


    // =========================================================
    // NATURAL SPAWN
    // =========================================================

    private void SetupNaturalRainSpawn()
    {
        /*
         * Tìm Player.
         *
         * Rain Soul chỉ dùng để lấy vị trí tại
         * thời điểm vừa được tạo.
         *
         * Sau đó không follow nữa.
         */
        PlayerHealth playerHealth =
            FindFirstObjectByType<PlayerHealth>();


        if (playerHealth == null)
        {
            /*
             * Không tìm thấy Player:
             * giữ nguyên vị trí do Controller truyền.
             */
            return;
        }


        Transform player =
            playerHealth.transform;


        // =====================================================
        // RANDOM X
        // =====================================================

        float halfWidth =
            rainWidth * 0.5f;


        float randomX =
            player.position.x +
            Random.Range(
                -halfWidth,
                halfWidth
            );


        // =====================================================
        // DESIRED Y
        // =====================================================

        /*
         * Controller đã spawn Soul phía trên Player.
         *
         * Ta giữ độ cao đó nhưng random thêm một chút
         * để Soul không xuất hiện thành một hàng ngang.
         */
        float desiredY =
            transform.position.y +
            Random.Range(
                0f,
                spawnHeightRandom
            );


        /*
         * Đảm bảo nếu Controller spawn hơi thấp
         * thì Soul vẫn có khoảng rơi.
         */
        desiredY =
            Mathf.Max(
                desiredY,
                player.position.y +
                minimumFallHeight
            );


        // =====================================================
        // CHECK PLATFORM ABOVE PLAYER
        // =====================================================

        /*
         * Bắt đầu raycast ngay phía trên Player.
         *
         * Ray đi thẳng LÊN tại X mà Soul chuẩn bị rơi.
         */
        Vector2 rayStart =
            new Vector2(
                randomX,
                player.position.y +
                ceilingCheckStartOffset
            );


        float rayDistance =
            Mathf.Max(
                0f,
                desiredY -
                rayStart.y
            );


        RaycastHit2D ceilingHit =
            Physics2D.Raycast(
                rayStart,
                Vector2.up,
                rayDistance,
                groundLayer
            );


        float finalY;


        if (ceilingHit.collider != null)
        {
            /*
             * Có Platform / Ground nằm giữa Player
             * và điểm spawn dự kiến.
             *
             * Spawn Rain Soul ngay BÊN DƯỚI platform.
             *
             * Nhờ vậy Soul không bị platform chặn
             * ngay khi vừa xuất hiện.
             */
            finalY =
                ceilingHit.point.y -
                ceilingSpawnOffset;


            /*
             * Không cho Soul spawn thấp hơn Player.
             *
             * Trường hợp platform quá sát đầu Player.
             */
            finalY =
                Mathf.Max(
                    finalY,
                    player.position.y +
                    0.4f
                );
        }
        else
        {
            /*
             * Không có gì chắn phía trên.
             *
             * Spawn ở độ cao bình thường.
             */
            finalY =
                desiredY;
        }


        // =====================================================
        // APPLY
        // =====================================================

        Vector3 newPosition =
            transform.position;


        newPosition.x =
            randomX;


        newPosition.y =
            finalY;


        transform.position =
            newPosition;


        if (rb != null)
        {
            rb.position =
                newPosition;
        }


        Physics2D.SyncTransforms();
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!initialized ||
            finished)
        {
            return;
        }


        lifeTimer +=
            Time.deltaTime;


        if (lifeTimer >=
            lifetime)
        {
            Finish();
        }
    }


    // =========================================================
    // FALL
    // =========================================================

    private void FixedUpdate()
    {
        if (!initialized ||
            finished)
        {
            return;
        }


        /*
         * Soul chủ yếu rơi xuống.
         *
         * Có drift ngang rất nhỏ để nhìn
         * giống mưa hơn thay vì một đường thẳng cứng.
         */
        Vector2 movement =
            new Vector2(
                horizontalDrift,
                -actualFallSpeed
            );


        Vector2 newPosition =
            rb.position +
            movement *
            Time.fixedDeltaTime;


        rb.MovePosition(
            newPosition
        );
    }


    // =========================================================
    // COLLISION
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        CheckHit(
            other
        );
    }


    private void OnTriggerStay2D(
        Collider2D other)
    {
        CheckHit(
            other
        );
    }


    private void CheckHit(
        Collider2D other)
    {
        if (!initialized ||
            finished ||
            other == null)
        {
            return;
        }


        // =====================================================
        // PLAYER
        // =====================================================

        PlayerHealth playerHealth =
            other.GetComponentInParent<
                PlayerHealth
            >();


        if (playerHealth != null)
        {
            if (!playerHealth.IsDead)
            {
                playerHealth.TakeDamage(
                    damage,
                    transform.position
                );
            }


            Finish();


            return;
        }


        // =====================================================
        // GROUND / PLATFORM
        // =====================================================

        if (IsInLayerMask(
                other.gameObject.layer,
                groundLayer))
        {
            /*
             * Rain Soul chạm Ground:
             *
             * - Không AOE.
             * - Không spawn gì thêm.
             * - Destroy ngay.
             */
            Finish();
        }
    }


    // =========================================================
    // LAYER MASK
    // =========================================================

    private bool IsInLayerMask(
        int layer,
        LayerMask mask)
    {
        return (
            mask.value &
            (1 << layer)
        ) != 0;
    }


    // =========================================================
    // DESTROY
    // =========================================================

    private void Finish()
    {
        if (finished)
        {
            return;
        }


        finished =
            true;


        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;
        }


        Destroy(
            gameObject
        );
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        /*
         * Khi chọn RainSoul trong Scene,
         * vẽ hướng rơi xuống.
         */
        Gizmos.DrawLine(
            transform.position,
            transform.position +
            Vector3.down * 3f
        );
    }
}