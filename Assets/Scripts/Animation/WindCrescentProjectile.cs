
using UnityEngine;

public class WindCrescentProjectile : MonoBehaviour
{
    public float duration = 0.65f;
    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float timer;

    public void Launch(Vector3 start, Vector3 target)
    {
        startPosition = start;
        targetPosition = target;
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;

        float t = Mathf.Clamp01(timer / duration);

        Vector3 position = Vector3.Lerp(
            startPosition,
            targetPosition,
            t
        );

        transform.position = position;

        if (t >= 1f)
            Destroy(gameObject);
    }
}
