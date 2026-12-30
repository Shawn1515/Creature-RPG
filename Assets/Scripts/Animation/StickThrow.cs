
using System.Collections;
using UnityEngine;

public class StickThrow : MonoBehaviour
{
    [Header("References")]
    public Transform mouthBone;

    [Header("Throw Settings")]
    public float throwDuration = 0.35f;
    public float returnDuration = 0.4f;
    public float spinSpeed = 1080f;
    public float arcHeight = 1f;
    public float returnArcHeight = 1f;

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private Vector3 originalLocalScale;
    private bool isThrowing;

    void Start()
    {
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;
        originalLocalScale = transform.localScale;
    }

    public IEnumerator ThrowAt(Transform target)
    {
        if (isThrowing || target == null || mouthBone == null)
            yield break;

        isThrowing = true;

        // Detach from the mouth while keeping its world transform.
        transform.SetParent(null, true);

        Vector3 startPosition = transform.position;
        Vector3 hitPosition = target.position;
        Quaternion startRotation = transform.rotation;

        // Fly toward the opponent.
        float timer = 0f;

        while (timer < throwDuration)
        {
            if (target == null)
                break;

            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / throwDuration);

            Vector3 position = Vector3.Lerp(startPosition, hitPosition, t);
            position.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            transform.position = position;
            transform.rotation = startRotation *
                Quaternion.Euler(0f, 0f, spinSpeed * t);

            yield return null;
        }

        // Briefly reach the opponent.
        if (target != null)
            transform.position = target.position;

        yield return new WaitForSeconds(0.1f);

        // Fly back toward the mouth.
        Vector3 returnStart = transform.position;
        Quaternion returnRotation = transform.rotation;

        timer = 0f;

        while (timer < returnDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / returnDuration);

            Vector3 position = Vector3.Lerp(
                returnStart,
                mouthBone.position,
                t
            );

            position.y += Mathf.Sin(t * Mathf.PI) * returnArcHeight;

            transform.position = position;
            transform.rotation = returnRotation *
                Quaternion.Euler(0f, 0f, spinSpeed * t);

            yield return null;
        }

        // Reattach exactly where it started.
        transform.SetParent(mouthBone, false);
        transform.localPosition = originalLocalPosition;
        transform.localRotation = originalLocalRotation;
        transform.localScale = originalLocalScale;

        isThrowing = false;
    }
}
