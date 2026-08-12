using System;
using UnityEngine;

/// <summary>
/// Phase 3:
///
/// Undead thật hóa thành Giant Soul,
/// khóa vị trí Player,
/// lao tới vị trí đó,
/// sau đó Boss xuất hiện lại.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class UndeadBossSoulCharge : MonoBehaviour
{
    private Vector3 targetPosition;

    private float moveSpeed;

    private int damage;

    private float lifetime;

    private float hitRadius;


    private Rigidbody2D rb;

    private Collider2D soulCollider;


    private Action<Vector3> finishCallback;


    private bool initialized;

    private bool finished;

    private bool damageDone;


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
        float newHitRadius,
        Action<Vector3> onFinish)
    {
        targetPosition =
            target;


        moveSpeed =
            speed;


        damage =
            Mathf.Max(
                1,
                newDamage
            );


        lifetime =
            newLifetime;


        hitRadius =
            newHitRadius;


        finishCallback =
            onFinish;


        transform.localScale *=
            scale;


        initialized = true;

        finished = false;

        damageDone = false;

        lifeTimer = 0f;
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
            TryDamageAtTarget();


            Finish();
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
        if (damageDone ||
            finished)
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


        damageDone = true;


        player.TakeDamage(
            damage,
            transform.position
        );


        /*
         * Chạm Player là hóa lại Undead luôn.
         */
        Finish();
    }


    private void TryDamageAtTarget()
    {
        if (damageDone)
        {
            return;
        }


        Collider2D[] hits =
            Physics2D.OverlapCircleAll(
                transform.position,
                hitRadius
            );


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


            damageDone = true;


            player.TakeDamage(
                damage,
                transform.position
            );


            break;
        }
    }


    private void Finish()
    {
        if (finished)
        {
            return;
        }


        finished = true;


        Action<Vector3> callback =
            finishCallback;


        finishCallback =
            null;


        callback?.Invoke(
            transform.position
        );


        Destroy(
            gameObject
        );
    }


    public void CancelWithoutCallback()
    {
        if (finished)
        {
            return;
        }


        finished = true;

        finishCallback = null;


        Destroy(
            gameObject
        );
    }
}