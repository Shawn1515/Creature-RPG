
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class CreatureAttack : MonoBehaviour
{
    [Header("Attack Animation")]
    public Animator animator;
    public string attackTrigger = "Attack";

    [Header("Slash Effect - Visual Effect Graph")]
    public VisualEffect slashEffectPrefab;
    public Transform slashSpawnPoint;
    public float slashSpawnDelay = 0.05f;
    public float slashLifetime = 2f;

    [Header("Particle Effect - Particle System")]
    public ParticleSystem particleEffectPrefab;
    public Transform particleSpawnPoint;
    public float particleSpawnDelay = 0.05f;
    public float particleLifetime = 3f;

    [Header("Spin and Jump")]
    public float spinDuration = 0.6f;
    public float spinAmount = 450f;
    public Vector3 spinAxis = Vector3.up;
    public float jumpHeight = 1f;
    public Vector3 jumpDirection = Vector3.up;

    [Header("Slash Rotation")]
    public float slashDuration = 0.3f;
    public float slashAngle = -100f;
    public Vector3 slashAxis = Vector3.forward;

    [Header("Recovery")]
    public float recoveryDuration = 0.25f;

    [Header("Stick")]
    public StickThrow stickThrow;

    [Header("Wind Wing Attack")]
    public Transform leftWing;
    public Transform rightWing;

    public Transform leftWindSpawnPoint;
    public Transform rightWindSpawnPoint;

    public WindCrescentProjectile windCrescentPrefab;

    public float windLaunchDelay = 0.3f;

    public Vector3 leftWingAxis = Vector3.right;
    public Vector3 rightWingAxis = Vector3.right;

    public float wingSpreadAngle = 20f;
    public float wingFlapAngle = 45f;
    public float wingSpreadDuration = 0.2f;
    public float wingFlapDuration = 0.15f;
    public float wingRecoveryDuration = 0.3f;

    private Transform attackTarget;
    private Quaternion originalRotation;
    private Vector3 originalPosition;
    private bool isAttacking;

    private FloatingCreature floatingCreature;
    private WingFlap leftWingFlap;
    private WingFlap rightWingFlap;

    private void Awake()
    {
        floatingCreature = GetComponent<FloatingCreature>();

        if (leftWing != null)
            leftWingFlap = leftWing.GetComponent<WingFlap>();

        if (rightWing != null)
            rightWingFlap = rightWing.GetComponent<WingFlap>();
    }

    public void PlayAttack(Transform target)
    {
        if (isAttacking)
            return;

        attackTarget = target;
        StartCoroutine(PerformAttack());
    }

    private float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
    }

    private IEnumerator PerformAttack()
    {
        isAttacking = true;

        if (floatingCreature != null)
            floatingCreature.isAttacking = true;

        originalRotation = transform.localRotation;
        originalPosition = transform.localPosition;

        if (animator != null)
            animator.SetTrigger(attackTrigger);

        // Start wing/wind attack alongside the main attack.
        StartCoroutine(FlapAndLaunchWind());

        // 1. Spin and jump.
        float timer = 0f;

        while (timer < spinDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / spinDuration);
            float eased = Smooth(t);

            float spin = spinAmount * eased;
            float jump = Mathf.Sin(t * Mathf.PI) * jumpHeight;

            transform.localRotation = originalRotation *
                Quaternion.AngleAxis(spin, spinAxis.normalized);

            transform.localPosition = originalPosition +
                jumpDirection.normalized * jump;

            yield return null;
        }

        Quaternion spinEndRotation = originalRotation *
            Quaternion.AngleAxis(spinAmount, spinAxis.normalized);

        transform.localRotation = spinEndRotation;
        transform.localPosition = originalPosition;

        // 2. Spawn optional effects.
        if (slashEffectPrefab != null)
        {
            yield return new WaitForSeconds(slashSpawnDelay);
            SpawnSlash();
        }

        if (particleEffectPrefab != null)
        {
            yield return new WaitForSeconds(particleSpawnDelay);
            SpawnParticleEffect();
        }

        // 3. Perform slash rotation.
        Quaternion slashEndRotation = spinEndRotation *
            Quaternion.AngleAxis(slashAngle, slashAxis.normalized);

        timer = 0f;

        while (timer < slashDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / slashDuration);
            float eased = t * t;

            transform.localRotation = Quaternion.Slerp(
                spinEndRotation,
                slashEndRotation,
                eased
            );

            yield return null;
        }

        transform.localRotation = slashEndRotation;

        // 4. Smoothly return to original position and rotation.
        Quaternion recoveryStartRotation = transform.localRotation;
        Vector3 recoveryStartPosition = transform.localPosition;

        timer = 0f;

        while (timer < recoveryDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / recoveryDuration);
            float eased = Smooth(t);

            transform.localRotation = Quaternion.Slerp(
                recoveryStartRotation,
                originalRotation,
                eased
            );

            transform.localPosition = Vector3.Lerp(
                recoveryStartPosition,
                originalPosition,
                eased
            );

            yield return null;
        }

        transform.localRotation = originalRotation;
        transform.localPosition = originalPosition;

        if (floatingCreature != null)
            floatingCreature.isAttacking = false;

        isAttacking = false;
    }

    private IEnumerator FlapAndLaunchWind()
    {
        bool hasLeftWing = leftWing != null;
        bool hasRightWing = rightWing != null;
        bool hasWings = hasLeftWing || hasRightWing;

        Quaternion leftOriginal = hasLeftWing
            ? leftWing.localRotation
            : Quaternion.identity;

        Quaternion rightOriginal = hasRightWing
            ? rightWing.localRotation
            : Quaternion.identity;

        // Stop idle wing animations.
        if (leftWingFlap != null)
            leftWingFlap.enabled = false;

        if (rightWingFlap != null)
            rightWingFlap.enabled = false;

        // 1. Spread available wings.
        if (hasWings)
        {
            float timer = 0f;

            while (timer < wingSpreadDuration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / wingSpreadDuration);
                float eased = Smooth(t);

                if (hasLeftWing)
                {
                    leftWing.localRotation = leftOriginal *
                        Quaternion.AngleAxis(
                            -wingSpreadAngle * eased,
                            leftWingAxis.normalized
                        );
                }

                if (hasRightWing)
                {
                    rightWing.localRotation = rightOriginal *
                        Quaternion.AngleAxis(
                            wingSpreadAngle * eased,
                            rightWingAxis.normalized
                        );
                }

                yield return null;
            }

            Quaternion leftSpread = hasLeftWing
                ? leftWing.localRotation
                : Quaternion.identity;

            Quaternion rightSpread = hasRightWing
                ? rightWing.localRotation
                : Quaternion.identity;

            // 2. Flap wings.
            timer = 0f;

            while (timer < wingFlapDuration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / wingFlapDuration);
                float eased = Smooth(t);

                if (hasLeftWing)
                {
                    leftWing.localRotation = leftSpread *
                        Quaternion.AngleAxis(
                            -wingFlapAngle * eased,
                            leftWingAxis.normalized
                        );
                }

                if (hasRightWing)
                {
                    rightWing.localRotation = rightSpread *
                        Quaternion.AngleAxis(
                            wingFlapAngle * eased,
                            rightWingAxis.normalized
                        );
                }

                yield return null;
            }
        }
        else
        {
            // No wings: wait for the creature's animation.
            yield return new WaitForSeconds(windLaunchDelay);
        }

        // 3. Launch wind from assigned spawn points.
        if (windCrescentPrefab != null && attackTarget != null)
        {
            if (leftWindSpawnPoint != null)
            {
                WindCrescentProjectile left = Instantiate(
                    windCrescentPrefab,
                    leftWindSpawnPoint.position,
                    leftWindSpawnPoint.rotation
                );

                left.Launch(
                    leftWindSpawnPoint.position,
                    attackTarget.position
                );
            }

            if (rightWindSpawnPoint != null)
            {
                WindCrescentProjectile right = Instantiate(
                    windCrescentPrefab,
                    rightWindSpawnPoint.position,
                    rightWindSpawnPoint.rotation
                );

                right.Launch(
                    rightWindSpawnPoint.position,
                    attackTarget.position
                );
            }
        }

        // 4. Recover available wings.
        if (hasWings)
        {
            Quaternion leftFlapped = hasLeftWing
                ? leftWing.localRotation
                : Quaternion.identity;

            Quaternion rightFlapped = hasRightWing
                ? rightWing.localRotation
                : Quaternion.identity;

            float timer = 0f;

            while (timer < wingRecoveryDuration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / wingRecoveryDuration);
                float eased = Smooth(t);

                if (hasLeftWing)
                {
                    leftWing.localRotation = Quaternion.Slerp(
                        leftFlapped,
                        leftOriginal,
                        eased
                    );
                }

                if (hasRightWing)
                {
                    rightWing.localRotation = Quaternion.Slerp(
                        rightFlapped,
                        rightOriginal,
                        eased
                    );
                }

                yield return null;
            }

            if (hasLeftWing)
                leftWing.localRotation = leftOriginal;

            if (hasRightWing)
                rightWing.localRotation = rightOriginal;
        }

        // Resume idle wing animations.
        if (leftWingFlap != null)
            leftWingFlap.enabled = true;

        if (rightWingFlap != null)
            rightWingFlap.enabled = true;
    }

    private void SpawnSlash()
    {
        if (slashEffectPrefab == null || slashSpawnPoint == null)
            return;

        VisualEffect slash = Instantiate(
            slashEffectPrefab,
            slashSpawnPoint.position,
            slashSpawnPoint.rotation * slashEffectPrefab.transform.rotation
        );

        slash.Play();
        Destroy(slash.gameObject, slashLifetime);
    }

    private void SpawnParticleEffect()
    {
        if (particleEffectPrefab == null || particleSpawnPoint == null)
            return;

        ParticleSystem particles = Instantiate(
            particleEffectPrefab,
            particleSpawnPoint.position,
            particleSpawnPoint.rotation * particleEffectPrefab.transform.rotation
        );

        particles.Play();
        Destroy(particles.gameObject, particleLifetime);
    }

    public void ThrowStick()
    {
        if (stickThrow != null && attackTarget != null)
            StartCoroutine(stickThrow.ThrowAt(attackTarget));
    }
}