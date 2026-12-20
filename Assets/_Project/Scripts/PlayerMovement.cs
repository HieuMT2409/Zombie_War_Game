using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private VirtualJoystick joystick;
    [SerializeField] private AutoAimController autoAim;
    [SerializeField] private float aimRotationSpeed = 18f;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -20f;

    private CharacterController _controller;
    private float _verticalVelocity;

    public Vector3 MoveDirection { get; private set; }
    public float NormalizedSpeed => MoveDirection.magnitude;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        ReadInput();
        HandleMovement();
        HandleRotation();
    }

    private void ReadInput()
    {
        Vector2 input = joystick != null ? joystick.Direction : Vector2.zero;
        //dùng cho bàn phím
        if (input.sqrMagnitude < 0.01f)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                float x = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f)
                        - (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
                float y = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f)
                        - (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
                input = new Vector2(x, y);
            }
#else
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        if (input.sqrMagnitude > 1f) input.Normalize();

        MoveDirection = new Vector3(input.x, 0f, input.y);
    }

    private void HandleMovement()
    {
        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -6f;
        }
        else
        {
            _verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 velocity = MoveDirection * moveSpeed;
        velocity.y = _verticalVelocity;

        _controller.Move(velocity * Time.deltaTime);
    }

    private void HandleRotation()
    {
        Vector3 lookDirection = Vector3.zero;
        float currentRotSpeed = rotationSpeed;

        if (autoAim != null && autoAim.CurrentTarget != null)
        {
            lookDirection = autoAim.CurrentTarget.transform.position - transform.position;
            lookDirection.y = 0f; 
            currentRotSpeed = aimRotationSpeed;
        }
        else if (MoveDirection.sqrMagnitude >= 0.01f)
        {
            lookDirection = MoveDirection;
        }

        if (lookDirection.sqrMagnitude < 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, currentRotSpeed * Time.deltaTime);
    }
}