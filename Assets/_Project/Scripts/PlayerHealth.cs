using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float damageCooldown = 0.3f;

    [Header("Hit Effects")]
    [SerializeField] private GameObject bloodVfxPrefab;
    [SerializeField] private AudioClip hurtSound;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDamaged;
    public event Action OnDied;

    public bool IsDead { get; private set; }

    private float _currentHealth;
    private float _lastDamageTime = -10f;
    private AudioSource _audioSource;

    private void Awake()
    {
        _currentHealth = maxHealth;
        _audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        if (Time.time < _lastDamageTime + damageCooldown) return;
        _lastDamageTime = Time.time;

        _currentHealth = Mathf.Clamp(_currentHealth - amount, 0f, maxHealth);

        if (bloodVfxPrefab != null)
        {
            Vector3 hitPos = transform.position + Vector3.up * 1f;
            GameObject vfx = Instantiate(bloodVfxPrefab, hitPos, Quaternion.identity);
            Destroy(vfx, 1.5f);
        }

        if (hurtSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(hurtSound);
        }

        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        OnDamaged?.Invoke();

        if (_currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        IsDead = true;


        if (TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = false;
        if (TryGetComponent<WeaponController>(out var weapon)) weapon.enabled = false;

        OnDied?.Invoke();
        AudioManager.Instance?.PlayGameOver();
    }

    [ContextMenu("Test Take 25 Damage")]
    private void TestDamage() => TakeDamage(25f);
}