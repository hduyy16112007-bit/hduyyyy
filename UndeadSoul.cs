using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Soul Phase 1.
///
/// - Bay tới vị trí Player lúc được spawn.
/// - Chạm Player -> damage + Destroy.
/// - Tới vị trí đích -> kiểm tra damage -> Destroy.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class UndeadSoul : MonoBehaviour
{
    private Vector3 targetPosition;

    private float moveSpeed;

    private int damage;

    private float lifetime;

    private float arrivalRadius;


    private Rigidbody2D rb;

    private Collider2D soulCollider;


    private bool initialized;

    private bool finished;


    private float lifeTimer;


    private void Awake()
    {
        rb =
            GetComponent<Rigidbody2D>();


        soulCollider =
            GetComponent<Collider2D>();


        soulCollider.isTrigger =
            true;


        rb.bodyType =
            RigidbodyType2D.Kinematic;


        rb.gravityScale = 0f;

        rb.freezeRotation = true;
    }


    public void Initialize(
        Vector3 target,
        float speed,
        int newDamage,
        float scale,
        float newLifetime,
        float newArrivalRadius)
    {
        targetPosition =
            target;


        moveSpeed =
            Mathf.Max(
                0f,
                speed
            );


        damage =
            Mathf.Max(
                1,
                newDamage
            );


        lifetime =
            Mathf.Max(
                0.1f,
                newLifetime
            );


        arrivalRadius =
            Mathf.Max(
                0.05f,
                newArrivalRadius
            );


        transform.localScale *=
            Mathf.Max(
                0.01f,
                scale
            );


        lifeTimer = 0f;

        finished = false;

        initialized = true;
    }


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


    private void FixedUpdate()
    {
        if (!initialized ||
            finished)
        {
            return;
        }


        Vector2 next =
            Vector2.MoveTowards(
                rb.position,
                targetPosition,
                moveSpeed *
                Time.fixedDeltaTime
            );


        rb.MovePosition(
            next
        );


        if (Vector2.Distance(
                next,
                targetPosition)
            <= 0.03f)
        {
            ArriveAtTarget();
        }
    }


    private void OnTriggerEnter2D(
        Collider2D other)
    {
        TryDamagePlayer(
            other
        );
    }


    private void OnTriggerStay2D(
        Collider2D other)
    {
        TryDamagePlayer(
            other
        );
    }


    private void TryDamagePlayer(
        Collider2D other)
    {
        if (finished ||
            other == null)
        {
            return;
        }


        PlayerHealth player =
            other.GetComponentInParent<
                PlayerHealth
            >();


        if (player == null ||
            player.IsDead)
        {
            return;
        }


        player.TakeDamage(
            damage,
            transform.position
        );


        Finish();
    }


    private void ArriveAtTarget()
    {
        if (finished)
        {
            return;
        }


        Collider2D[] hits =
            Physics2D.OverlapCircleAll(
                transform.position,
                arrivalRadius
            );


        HashSet<PlayerHealth> players =
            new HashSet<PlayerHealth>();


        foreach (Collider2D hit in hits)
        {
            PlayerHealth player =
                hit.GetComponentInParent<
                    PlayerHealth
                >();


            if (player == null ||
                player.IsDead)
            {
                continue;
            }


            if (!players.Add(player))
            {
                continue;
            }


            player.TakeDamage(
                damage,
                transform.position
            );


            break;
        }


        /*
         * Dù Player có ở đó hay không,
         * Soul cũng biến mất.
         */
        Finish();
    }


    private void Finish()
    {
        if (finished)
        {
            return;
        }


        finished = true;


        Destroy(
            gameObject
        );
    }
}