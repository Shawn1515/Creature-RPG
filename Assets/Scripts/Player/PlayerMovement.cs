
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float rotationSpeed = 12f;
    public float jumpHeight = 1.5f;
    public float gravity = -25f;

    [Header("Swimming")]
    public float swimmingGravity = -5f;
    public float swimmingWalkSpeed = 3.5f;
    public float swimmingSprintSpeed = 5f;
    public float swimmingJumpHeight = 0.3f;

    public Transform cameraTransform;
    public Transform playerModel;

    private CharacterController controller;
    private Vector3 velocity;
    private bool isGrounded;
    private bool isMoving;
    private bool isSwimming;

    public bool IsGrounded => isGrounded;
    public bool IsMoving => isMoving;
    public bool IsRunning => isMoving && Input.GetKey(KeyCode.LeftShift);
    public float VerticalVelocity => velocity.y;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (GameManager.Instance.CurrentState != GameState.Exploration)
        {
            return;
        }

        float currentGravity = isSwimming ? swimmingGravity : gravity;

        float moveSpeed;

        if (Input.GetKey(KeyCode.LeftShift))
        {
            moveSpeed = isSwimming ? swimmingSprintSpeed : sprintSpeed;
        }
        else
        {
            moveSpeed = isSwimming ? swimmingWalkSpeed : walkSpeed;
        }

        isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 input = new Vector3(h, 0, v).normalized;

        Vector3 move = Vector3.zero;

        if (input.magnitude >= 0.1f)
        {
            isMoving = true;

            float targetAngle =
                Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg +
                cameraTransform.eulerAngles.y;

            Vector3 direction =
                Quaternion.Euler(0, targetAngle, 0) * Vector3.forward;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            playerModel.rotation =
                Quaternion.Slerp(
                    playerModel.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );

            move = direction.normalized * moveSpeed;
        }
        else
        {
            isMoving = false;
        }

        float currentJumpHeight = isSwimming
            ? swimmingJumpHeight
            : jumpHeight;

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(
                currentJumpHeight * -2f * currentGravity
            );
        }

        velocity.y += currentGravity * Time.deltaTime;

        Vector3 finalMove =
            move * Time.deltaTime + velocity * Time.deltaTime;

        controller.Move(finalMove);
    }

    public void SetSwimming(bool swimming)
    {
        isSwimming = swimming;
    }

    public void SnapToGround()
    {
        if (
            Physics.Raycast(
                transform.position + Vector3.up * 50f,
                Vector3.down,
                out RaycastHit hit,
                200f,
                LayerMask.GetMask("Ground")
            )
        )
        {
            transform.position = hit.point + Vector3.up * 2f;
        }

        velocity.y = 0f;
    }
}
