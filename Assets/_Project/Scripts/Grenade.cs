using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class Grenade : MonoBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField] private float fuseTime = 1.4f;          
    [SerializeField] private float explosionRadius = 5.5f; 
    [SerializeField] private float explosionDamage = 90f;   
    [SerializeField] private float explosionForce = 16f;     
    [SerializeField] private float upwardModifier = 1.5f;    
    [SerializeField] private bool damagePlayer = false;     

    [Header("Effects (VFX & SFX)")]
    [SerializeField] private GameObject explosionVfxPrefab;
    [SerializeField] private AudioClip explosionSound;

    private Rigidbody _rb;
    private Collider _collider;
    private bool _hasExploded;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();
    }

    // GrenadeThrower gọi hàm này ngay khi vừa sinh ra quả bom
    public void Launch(Vector3 initialVelocity, Collider[] ownerColliders)
    {
        // Bỏ qua va chạm giữa quả bom với chính Soldier
        if (ownerColliders != null)
        {
            foreach (Collider ownerCol in ownerColliders)
            {
                if (ownerCol != null)
                {
                    Physics.IgnoreCollision(_collider, ownerCol, true);
                }
            }
        }

        // Gán vận tốc ném (quỹ đạo parabol) và tạo độ xoay nhẹ cho quả bom trông tự nhiên
        _rb.linearVelocity = initialVelocity;
        _rb.angularVelocity = Random.insideUnitSphere * 8f;

        // Hẹn đúng fuseTime giây sau sẽ tự động gọi hàm Explode
        Invoke(nameof(Explode), fuseTime);
    }

    private void Explode()
    {
        if (_hasExploded) return;
        _hasExploded = true;

        // 1. Sinh hiệu ứng hạt cháy nổ + âm thanh độc lập tại vị trí nổ
        if (explosionVfxPrefab != null)
        {
            GameObject vfx = Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, 3f);
        }

        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, transform.position);
        }

        // 2. Quét toàn bộ Collider trong vùng nổ
        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);

        // Dùng HashSet để tránh trừ máu hoặc hất văng 1 đối tượng 2 lần nếu nó có nhiều Collider
        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
        HashSet<ZombieAI> knockedZombies = new HashSet<ZombieAI>();

        foreach (Collider hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            // Bỏ qua sát thương lên người chơi nếu damagePlayer = false
            if (!damagePlayer && hit.GetComponentInParent<PlayerHealth>() != null) continue;

            // Gây sát thương giảm dần theo khoảng cách (sát tâm 100%, rìa ngoài tối thiểu 35%)
            IDamageable target = hit.GetComponentInParent<IDamageable>();
            if (target != null && damagedTargets.Add(target))
            {
                float distance = Vector3.Distance(transform.position, hit.transform.position);
                float damageRatio = Mathf.Clamp01(1f - (distance / explosionRadius));
                float finalDamage = explosionDamage * Mathf.Max(0.35f, damageRatio);

                target.TakeDamage(finalDamage);
            }

            // Nếu là Zombie -> gọi hàm tách NavMeshAgent và hất văng vật lý ta đã viết ở Phần 3.2
            ZombieAI zombie = hit.GetComponentInParent<ZombieAI>();
            if (zombie != null && knockedZombies.Add(zombie))
            {
                zombie.ApplyExplosionKnockback(explosionForce, transform.position, explosionRadius, upwardModifier);
            }
            else if (zombie == null)
            {
                // Đẩy các vật thể vật lý tự do khác (nếu có)
                Rigidbody otherRb = hit.GetComponentInParent<Rigidbody>();
                if (otherRb != null && !otherRb.isKinematic)
                {
                    otherRb.AddExplosionForce(explosionForce, transform.position, explosionRadius, upwardModifier, ForceMode.Impulse);
                }
            }
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f); // Màu cam dễ phân biệt với vòng đỏ của thùng nổ
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}