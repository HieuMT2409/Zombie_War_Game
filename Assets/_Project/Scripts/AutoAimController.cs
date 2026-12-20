using UnityEngine;

public class AutoAimController : MonoBehaviour
{
    [Header("Aim Settings")]
    [SerializeField] private float aimRange = 13f;           
    [SerializeField] private float scanInterval = 0.1f;      
    [SerializeField] private float targetHeightOffset = 0.9f;  
    [SerializeField] private float maxAimAngleForPitch = 30f;   

    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform targetMarker;          

    public ZombieAI CurrentTarget { get; private set; }

    private readonly Collider[] _hitBuffer = new Collider[128];
    private float _nextScanTime;

    private void Update()
    {
        if (CurrentTarget != null)
        {
            float sqrDist = (CurrentTarget.transform.position - transform.position).sqrMagnitude;
            if (!CurrentTarget.gameObject.activeInHierarchy ||
                CurrentTarget.IsDead ||
                sqrDist > aimRange * aimRange)
            {
                CurrentTarget = null;
                _nextScanTime = 0f;
            }
        }

        if (Time.time >= _nextScanTime)
        {
            _nextScanTime = Time.time + scanInterval;
            CurrentTarget = FindBestTarget();
        }

        UpdateTargetMarker();
    }

    private void LateUpdate()
    {
        UpdateFirePointPitch();
    }

    private ZombieAI FindBestTarget()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, aimRange, _hitBuffer);

        ZombieAI bestTarget = null;
        float closestSqrDist = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _hitBuffer[i];
            if (col == null) continue;

            ZombieAI zombie = col.GetComponentInParent<ZombieAI>();
            if (zombie == null || zombie.IsDead || !zombie.gameObject.activeInHierarchy)
                continue;

            float sqrDist = (zombie.transform.position - transform.position).sqrMagnitude;
            if (sqrDist >= closestSqrDist) continue;

            if (!HasClearLineOfSight(zombie)) continue;

            closestSqrDist = sqrDist;
            bestTarget = zombie;
        }

        return bestTarget;
    }

    private bool HasClearLineOfSight(ZombieAI zombie)
    {
        Vector3 origin = transform.position + Vector3.up * targetHeightOffset;
        Vector3 destination = zombie.transform.position + Vector3.up * targetHeightOffset;
        Vector3 dir = destination - origin;
        float distance = dir.magnitude;

        if (distance <= 0.1f) return true;

        if (Physics.Raycast(origin, dir / distance, out RaycastHit hit, distance))
        {
            return hit.collider.GetComponentInParent<ZombieAI>() == zombie;
        }

        return true;
    }

    private void UpdateFirePointPitch()
    {
        if (firePoint == null) return;

        if (CurrentTarget != null)
        {
            Vector3 targetChest = CurrentTarget.transform.position + Vector3.up * targetHeightOffset;
            Vector3 flatDir = targetChest - transform.position;
            flatDir.y = 0f;

            if (flatDir.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flatDir) <= maxAimAngleForPitch)
            {
                Vector3 aimDir = targetChest - firePoint.position;
                if (aimDir.sqrMagnitude > 0.01f)
                {
                    firePoint.rotation = Quaternion.LookRotation(aimDir);
                    return;
                }
            }
        }

        firePoint.localRotation = Quaternion.identity;
    }

    private void UpdateTargetMarker()
    {
        if (targetMarker == null) return;

        if (CurrentTarget != null)
        {
            if (!targetMarker.gameObject.activeSelf) targetMarker.gameObject.SetActive(true);
            targetMarker.position = CurrentTarget.transform.position + Vector3.up * 0.08f;
        }
        else if (targetMarker.gameObject.activeSelf)
        {
            targetMarker.gameObject.SetActive(false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, aimRange);
    }
}