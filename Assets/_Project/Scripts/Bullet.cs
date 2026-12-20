using System;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    private float _speed;
    private float _damage;
    private GameObject _impactVfxPrefab;
    private float _lifeTime = 2f;

    private Action<Bullet> _returnToPool;
    private bool _isReleased;

    public void Setup(float speed, float damage, GameObject impactVfx, Action<Bullet> returnToPool = null)
    {
        _speed = speed;
        _damage = damage;
        _impactVfxPrefab = impactVfx;
        _returnToPool = returnToPool;
        _isReleased = false;

        // Xóa hẹn giờ cũ (nếu viên đạn vừa được tái sử dụng) rồi hẹn tự thu hồi sau 2 giây
        CancelInvoke(nameof(Release));
        Invoke(nameof(Release), _lifeTime);
    }

    private void Update()
    {
        if (_isReleased) return;

        float moveDistance = _speed * Time.deltaTime;

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, moveDistance))
        {
            HandleHit(hit);
            return;
        }

        transform.position += transform.forward * moveDistance;
    }

    private void HandleHit(RaycastHit hit)
    {
        if (_impactVfxPrefab != null)
        {
            GameObject vfx = Instantiate(_impactVfxPrefab, hit.point, Quaternion.LookRotation(hit.normal));
            Destroy(vfx, 2f);
        }

        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(_damage);
        }

        Release();
    }

    private void Release()
    {
        if (_isReleased) return;
        _isReleased = true;
        CancelInvoke(nameof(Release));

        if (_returnToPool != null)
        {
            _returnToPool.Invoke(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}