using UnityEngine;

public class ExplosiveBarrel : MonoBehaviour, IDamageable
{
    [Header("Health & Explosion Settings")]
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private float explosionRadius = 6f;
    [SerializeField] private float explosionDamage = 100f;
    [SerializeField] private float explosionForce = 600f;
    [SerializeField] private float upwardModifier = 1.5f;

    [Header("Effects (VFX & SFX)")]
    [SerializeField] private GameObject explosionVfxPrefab;
    [SerializeField] private AudioClip explosionSound;

    private float _currentHealth;
    private bool _hasExploded;

    private void Awake()
    {
        _currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (_hasExploded) return;

        _currentHealth -= amount;

        if (_currentHealth <= 0f)
        {
            Explode();
        }
    }

    [ContextMenu("Test Explode")]
    public void Explode()
    {
        if (_hasExploded) return;

        _hasExploded = true;

        if (explosionVfxPrefab != null)
        {
            GameObject vfx = Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, 3f);
        }

        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, transform.position);
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);

        foreach (Collider hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            IDamageable target = hit.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                float distance = Vector3.Distance(transform.position, hit.transform.position);
                float damageRatio = Mathf.Clamp01(1f - (distance / explosionRadius));
                float finalDamage = explosionDamage * Mathf.Max(0.3f, damageRatio);

                target.TakeDamage(finalDamage);
            }

            ZombieAI zombie = hit.GetComponentInParent<ZombieAI>();
            if (zombie != null)
            {
                zombie.ApplyExplosionKnockback(explosionForce, transform.position, explosionRadius, upwardModifier);
            }
            else
            {
                Rigidbody rb = hit.GetComponentInParent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    rb.AddExplosionForce(explosionForce, transform.position, explosionRadius, upwardModifier, ForceMode.Impulse);
                }
            }
        }

        Destroy(gameObject);
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}