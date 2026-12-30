
using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

public class CreatureAttack : MonoBehaviour
{
    [Header("Attack Animation")]
    public Animator animator;
    public string attackTrigger = "Attack";

    [Header("Slash Effect")]
    public VisualEffect slashEffectPrefab;
    public Transform slashSpawnPoint;
    public float slashSpawnDelay = 0.05f;
    public float slashLifetime = 2f;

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

    private Transform attackTarget;
    private Quaternion originalRotation;
    private Vector3 originalPosition;
    private bool isAttacking;
    private FloatingCreature floatingCreature;

    private void Awake()
    {
        floatingCreature = GetComponent<FloatingCreature>();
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

        // 2. Spawn slash effect.
        yield return new WaitForSeconds(slashSpawnDelay);
        SpawnSlash();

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

    public void ThrowStick()
    {
        if (stickThrow != null && attackTarget != null)
            StartCoroutine(stickThrow.ThrowAt(attackTarget));
    }
}