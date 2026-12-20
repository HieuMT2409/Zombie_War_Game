using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimation : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float speedDampTime = 0.1f;

    private PlayerMovement _movement;
    private Animator _animator;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (_animator == null) return;

        float currentSpeed = _movement.NormalizedSpeed;

        _animator.SetFloat(SpeedHash, currentSpeed, speedDampTime, Time.deltaTime);
    }

    public void PlayShootAnimation()
    {
        if (_animator == null) return;

        _animator.SetTrigger(ShootHash);
    }
}