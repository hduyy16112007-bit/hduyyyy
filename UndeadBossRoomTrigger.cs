using System.Collections;
using UnityEngine;

/// <summary>
/// Trigger phòng Undead Boss.
///
/// Khi Player bước vào:
/// - Kích hoạt Boss.
/// - Hiện thanh HP Boss.
/// - Truyền đúng BossHealth thật cho UI.
/// - Đổi nhạc Boss.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class UndeadBossRoomTrigger : MonoBehaviour
{
    // =========================================================
    // BOSS
    // =========================================================

    [Header("===== BOSS =====")]

    [SerializeField]
    private UndeadBossController undeadBoss;


    // =========================================================
    // BOSS UI
    // =========================================================

    [Header("===== BOSS UI =====")]

    [SerializeField]
    private UndeadBossHealthUI bossHealthUI;


    // =========================================================
    // BOSS MUSIC
    // =========================================================

    [Header("===== BOSS MUSIC =====")]

    [SerializeField]
    private AudioSource musicSource;

    [SerializeField]
    private AudioClip bossMusic;

    [Range(0f, 1f)]
    [SerializeField]
    private float bossMusicVolume = 0.7f;

    [SerializeField]
    private float fadeOutTime = 0.6f;

    [SerializeField]
    private float fadeInTime = 0.8f;


    // =========================================================
    // TRIGGER
    // =========================================================

    [Header("===== TRIGGER =====")]

    [SerializeField]
    private bool disableAfterActivate = true;


    // =========================================================
    // PRIVATE
    // =========================================================

    private Collider2D triggerCollider;

    private bool activated;

    private Coroutine musicCoroutine;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        triggerCollider =
            GetComponent<Collider2D>();

        triggerCollider.isTrigger =
            true;
    }


    // =========================================================
    // PLAYER ENTER
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        if (activated)
        {
            return;
        }

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
        {
            return;
        }

        if (playerHealth.IsDead)
        {
            return;
        }


        activated = true;


        // =====================================================
        // KIỂM TRA BOSS
        // =====================================================

        if (undeadBoss == null)
        {
            Debug.LogError(
                "[BOSS ROOM] Chưa gán Undead Boss!"
            );

            return;
        }


        // =====================================================
        // LẤY BOSS HEALTH TỪ CHÍNH BOSS THẬT
        // =====================================================

        UndeadBossHealth realBossHealth =
            undeadBoss.GetComponent<UndeadBossHealth>();


        if (realBossHealth == null)
        {
            Debug.LogError(
                "[BOSS ROOM] Object Undead không có UndeadBossHealth!"
            );

            return;
        }


        Debug.Log(
            $"[BOSS ROOM] Boss thật = {undeadBoss.gameObject.name}, " +
            $"HP = {realBossHealth.CurrentHealth}/" +
            $"{realBossHealth.MaxHealth}"
        );


        // =====================================================
        // ACTIVATE BOSS
        // =====================================================

        undeadBoss.ActivateBoss(
            playerHealth.transform
        );


        // =====================================================
        // SHOW HP UI
        // =====================================================

        if (bossHealthUI != null)
        {
            /*
             * Truyền CHÍNH XÁC Health của Boss thật.
             */
            bossHealthUI.ShowBossUI(
                realBossHealth
            );
        }
        else
        {
            Debug.LogWarning(
                "[BOSS ROOM] Chưa gán Boss Health UI."
            );
        }


        // =====================================================
        // BOSS MUSIC
        // =====================================================

        ChangeToBossMusic();


        Debug.Log(
            "[BOSS ROOM] Player bước vào phòng Undead Boss."
        );


        // =====================================================
        // DISABLE TRIGGER
        // =====================================================

        if (disableAfterActivate &&
            triggerCollider != null)
        {
            triggerCollider.enabled =
                false;
        }
    }


    // =========================================================
    // CHANGE MUSIC
    // =========================================================

    private void ChangeToBossMusic()
    {
        if (musicSource == null ||
            bossMusic == null)
        {
            return;
        }

        if (musicSource.clip ==
            bossMusic &&
            musicSource.isPlaying)
        {
            return;
        }

        if (musicCoroutine != null)
        {
            StopCoroutine(
                musicCoroutine
            );
        }

        musicCoroutine =
            StartCoroutine(
                ChangeMusicRoutine()
            );
    }


    // =========================================================
    // FADE MUSIC
    // =========================================================

    private IEnumerator ChangeMusicRoutine()
    {
        float startVolume =
            musicSource.volume;


        // =====================================================
        // FADE OUT
        // =====================================================

        if (musicSource.isPlaying &&
            fadeOutTime > 0f)
        {
            float timer = 0f;

            while (timer <
                fadeOutTime)
            {
                timer +=
                    Time.unscaledDeltaTime;

                float t =
                    Mathf.Clamp01(
                        timer /
                        fadeOutTime
                    );

                musicSource.volume =
                    Mathf.Lerp(
                        startVolume,
                        0f,
                        t
                    );

                yield return null;
            }
        }


        // =====================================================
        // CHANGE CLIP
        // =====================================================

        musicSource.Stop();

        musicSource.clip =
            bossMusic;

        musicSource.loop =
            true;

        musicSource.volume =
            0f;

        musicSource.Play();


        // =====================================================
        // FADE IN
        // =====================================================

        if (fadeInTime <= 0f)
        {
            musicSource.volume =
                bossMusicVolume;

            musicCoroutine = null;

            yield break;
        }


        float fadeTimer = 0f;

        while (fadeTimer <
            fadeInTime)
        {
            fadeTimer +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    fadeTimer /
                    fadeInTime
                );

            musicSource.volume =
                Mathf.Lerp(
                    0f,
                    bossMusicVolume,
                    t
                );

            yield return null;
        }


        musicSource.volume =
            bossMusicVolume;

        musicCoroutine = null;
    }
}