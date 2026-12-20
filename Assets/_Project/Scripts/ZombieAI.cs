using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using System;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(ZombieShaderEffect))]
public class ZombieAI : MonoBehaviour, IDamageable
{
    private enum ZombieState
    {
        Chasing,
        Attacking,
        KnockedBack,
        Dead
    }

    [Header("Stats")]
    [SerializeField] private float maxHealth = 60f;
    [SerializeField] private float moveSpeed = 3.2f;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackDamage = 12f;
    [SerializeField] private float attackCooldown = 1.1f;
    [SerializeField] private float attackHitDelay = 0.45f;
    [SerializeField] private float attackHitMargin = 0.6f;

    [Header("Physics & Knockback")]
    [SerializeField] private float knockbackRecoveryTime = 0.85f;
    [SerializeField] private float maxKnockbackSpeed = 12f;

    [Header("Boss & Resistance")]
    [SerializeField, Range(0f, 1f)] private float knockbackResistance = 0f; 

    public event Action<float, float> OnHealthChanged;
    private float _maxHealthScaled;

    [Header("Effects (Optional)")]
    [SerializeField] private GameObject hitBloodVfxPrefab;
    [SerializeField] private AudioClip hurtSound;
    [SerializeField] private AudioClip deathSound;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private ZombieState _state = ZombieState.Chasing;
    public bool IsDead => _state == ZombieState.Dead;
    private Action<ZombieAI> _onDeathFinished; 
    private Action<ZombieAI> _onKilled;        
    private bool _isInitialized;
    private float _currentHealth;
    private float _nextAttackTime;

    private Transform _target;
    private IDamageable _targetDamageable;

    private NavMeshAgent _agent;
    private Rigidbody _rb;
    private Collider _collider;
    private Animator _animator;
    private ZombieShaderEffect _shaderEffect;
    private AudioSource _audioSource;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _rb = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();
        _animator = GetComponentInChildren<Animator>();
        _shaderEffect = GetComponent<ZombieShaderEffect>();
        _audioSource = GetComponent<AudioSource>();

        _rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    private void Start()
    {
        if (!_isInitialized)
        {
            InitializeZombie();
        }

        if (_target == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) SetTarget(playerObj.transform);
        }
    }

    public void SpawnFromPool(Vector3 spawnPos, Transform target, float healthMultiplier, float speedMultiplier, Action<ZombieAI> onKilled, Action<ZombieAI> onDeathFinished)
        {
            _onKilled = onKilled;
            _onDeathFinished = onDeathFinished;
            SetTarget(target);

            InitializeZombie(healthMultiplier, speedMultiplier, spawnPos);
        }

    public void SetTarget(Transform target)
    {
        _target = target;
        _targetDamageable = target != null ? target.GetComponent<IDamageable>() : null;
    }

    public void InitializeZombie(float healthMultiplier = 1f, float speedMultiplier = 1f, Vector3? warpPosition = null)
    {
        _isInitialized = true;
        StopAllCoroutines();

        _maxHealthScaled = maxHealth * healthMultiplier;
        _currentHealth = _maxHealthScaled;
        OnHealthChanged?.Invoke(_currentHealth, _maxHealthScaled);
        _state = ZombieState.Chasing;
        _nextAttackTime = 0f;

        _rb.isKinematic = true;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        if (_collider != null) _collider.enabled = true;

        if (warpPosition.HasValue)
        {
            transform.position = warpPosition.Value;
        }

        _agent.enabled = true;
        if (warpPosition.HasValue)
        {
            _agent.Warp(warpPosition.Value);
        }

        _agent.speed = moveSpeed * speedMultiplier;
        _agent.stoppingDistance = attackRange * 0.85f;
        _agent.isStopped = false;

        if (_animator != null && _animator.runtimeAnimatorController != null)
        {
            _animator.ResetTrigger(AttackHash);
            _animator.SetFloat(SpeedHash, 0f);
        }

        _shaderEffect.ResetEffect();
    }

    private void Update()
    {
        if (_state == ZombieState.Dead || _state == ZombieState.KnockedBack || _target == null)
            return;

        float distanceToTarget = Vector3.Distance(transform.position, _target.position);

        if (distanceToTarget <= attackRange)
        {
            _state = ZombieState.Attacking;
            HandleAttack();
        }
        else
        {
            _state = ZombieState.Chasing;
            HandleChase();
        }
    }

    private void HandleChase()
    {
        if (!_agent.enabled || !_agent.isOnNavMesh) return;

        _agent.isStopped = false;
        _agent.SetDestination(_target.position);

        UpdateMoveAnimation(_agent.velocity.magnitude / Mathf.Max(0.1f, moveSpeed));
    }

    private void HandleAttack()
    {
        if (_agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
        }

        UpdateMoveAnimation(0f);

        Vector3 lookDir = _target.position - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * Time.deltaTime);
        }

        if (Time.time >= _nextAttackTime)
        {
            _nextAttackTime = Time.time + attackCooldown;

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetTrigger(AttackHash);
            }

            StartCoroutine(DealDamageAfterDelay());
        }
    }

    private IEnumerator DealDamageAfterDelay()
    {
        yield return new WaitForSeconds(attackHitDelay);

        if (_state == ZombieState.Dead || _state == ZombieState.KnockedBack || _target == null)
            yield break;

        float currentDistance = Vector3.Distance(transform.position, _target.position);
        if (currentDistance <= attackRange + attackHitMargin)
        {
            _targetDamageable?.TakeDamage(attackDamage);
        }
    }

    public void TakeDamage(float amount)
    {
        if (_state == ZombieState.Dead) return;

        _currentHealth -= amount;
        _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealthScaled);
        _shaderEffect.PlayHitFlash();

        if (hitBloodVfxPrefab != null)
        {
            Vector3 hitPos = transform.position + Vector3.up * 1.1f;
            GameObject vfx = Instantiate(hitBloodVfxPrefab, hitPos, Quaternion.identity);
            Destroy(vfx, 1.5f);
        }

        if (_currentHealth <= 0f)
        {
            Die();
        }
        else if (hurtSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(hurtSound);
        }
    }

    public void ApplyExplosionKnockback(float force, Vector3 explosionOrigin, float radius, float upwardModifier)
    {
        if (knockbackResistance >= 0.99f) return;
        force *= (1f - knockbackResistance);

        if (_agent.enabled) _agent.enabled = false;

        _rb.isKinematic = false;
        _rb.linearVelocity = Vector3.zero;
        _rb.AddExplosionForce(force, explosionOrigin, radius, upwardModifier, ForceMode.Impulse);

        if (_rb.linearVelocity.magnitude > maxKnockbackSpeed)
        {
            _rb.linearVelocity = _rb.linearVelocity.normalized * maxKnockbackSpeed;
        }

        if (_state != ZombieState.Dead)
        {
            _state = ZombieState.KnockedBack;
            StopCoroutine(nameof(RecoverFromKnockback));
            StartCoroutine(RecoverFromKnockback());
        }
    }

    private IEnumerator RecoverFromKnockback()
    {
        yield return new WaitForSeconds(knockbackRecoveryTime);

        if (_state == ZombieState.Dead) yield break;

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
            _agent.enabled = true;
            _agent.Warp(hit.position);
            _state = ZombieState.Chasing;
        }
        else
        {
            Die();
        }
    }
    public void ForceDie()
    {
        if (_state == ZombieState.Dead) return;
        Die(countAsKill: false);
    }

    private void Die(bool countAsKill = true)
    {
        _state = ZombieState.Dead;

        if (countAsKill)
        {
            _onKilled?.Invoke(this);
        }

        if (_agent.enabled) _agent.enabled = false;
        UpdateMoveAnimation(0f);

        if (_rb.isKinematic && _collider != null)
        {
            _collider.enabled = false;
        }

        if (deathSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(deathSound);
        }

        _shaderEffect.PlayDissolve(() =>
        {
            if (_onDeathFinished != null)
            {
                _onDeathFinished.Invoke(this);
            }
            else
            {
                Destroy(gameObject);
            }
        });
    }

    private void UpdateMoveAnimation(float normalizedSpeed)
    {
        if (_animator != null && _animator.runtimeAnimatorController != null)
        {
            _animator.SetFloat(SpeedHash, normalizedSpeed, 0.1f, Time.deltaTime);
        }
    }
}