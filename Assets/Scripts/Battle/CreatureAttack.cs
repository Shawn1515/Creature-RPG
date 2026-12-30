
using UnityEngine;

public class CreatureAttack : MonoBehaviour
{
    [Header("Attack Animation")]
    public Animator animator;
    public string attackTrigger = "Attack";

    [Header("Stick")]
    public StickThrow stickThrow;

    private Transform attackTarget;

    public void PlayAttack(Transform target)
    {
        attackTarget = target;

        if (animator != null)
        {
            animator.SetTrigger(attackTrigger);
        }
    }

    // Called by an Animation Event
    public void ThrowStick()
    {
        if (stickThrow != null && attackTarget != null)
        {
            StartCoroutine(stickThrow.ThrowAt(attackTarget));
        }
    }
}
