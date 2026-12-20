using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Pool;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(AudioSource))]
public class WeaponController : MonoBehaviour
{
    [Header("Weapons Setup")]
    [SerializeField] private WeaponData[] weapons;
    [SerializeField] private GameObject[] weaponModels;

    [Header("References")]
    [SerializeField] private Transform weaponHolder; 
    [SerializeField] private Transform firePoint;
    [SerializeField] private HoldButton shootButton;

    [Header("Recoil Settings")]
    [SerializeField] private float recoilRecoverySpeed = 12f;

    private int _currentWeaponIndex;
    private float _nextFireTime;
    private Vector3 _holderDefaultLocalPos;
    private Vector3 _currentRecoilOffset;

    private AudioSource _audioSource;
    private readonly Dictionary<GameObject, ObjectPool<Bullet>> _bulletPools = new Dictionary<GameObject, ObjectPool<Bullet>>();
    private PlayerAnimation _playerAnimation;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _playerAnimation = GetComponent<PlayerAnimation>();
    }

    private void Start()
    {
        if (weaponHolder != null)
        {
            _holderDefaultLocalPos = weaponHolder.localPosition;
        }

        SelectWeapon(0);
    }

    private void Update()
    {
        HandleInput();
        UpdateRecoil();
    }

    private void HandleInput()
    {
        bool wantsToShoot = shootButton != null && shootButton.IsPressed;
        bool wantsToSwitch = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.isPressed) wantsToShoot = true;
            if (Keyboard.current.qKey.wasPressedThisFrame) wantsToSwitch = true;
        }
#else
        if (Input.GetKey(KeyCode.Space)) wantsToShoot = true;
        if (Input.GetKeyDown(KeyCode.Q)) wantsToSwitch = true;
#endif

        if (wantsToSwitch)
        {
            SwitchWeapon();
        }

        if (wantsToShoot && Time.time >= _nextFireTime)
        {
            Fire();
        }
    }

    public void SwitchWeapon()
    {
        if (weapons == null || weapons.Length < 2) return;

        int nextIndex = (_currentWeaponIndex + 1) % weapons.Length;
        SelectWeapon(nextIndex);
    }

    private void SelectWeapon(int index)
    {
        if (weapons == null || weapons.Length == 0) return;

        _currentWeaponIndex = index;

        for (int i = 0; i < weaponModels.Length; i++)
        {
            if (weaponModels[i] != null)
            {
                weaponModels[i].SetActive(i == _currentWeaponIndex);
            }
        }
    }

    private void Fire()
    {
        WeaponData currentWeapon = weapons[_currentWeaponIndex];
        if (currentWeapon == null || currentWeapon.bulletPrefab == null || firePoint == null) return;

        _nextFireTime = Time.time + (1f / currentWeapon.fireRate);

        ObjectPool<Bullet> pool = GetOrCreateBulletPool(currentWeapon.bulletPrefab);

        for (int i = 0; i < currentWeapon.pelletsPerShot; i++)
        {
            float randomYaw = Random.Range(-currentWeapon.spreadAngle * 0.5f, currentWeapon.spreadAngle * 0.5f);
            Quaternion bulletRotation = firePoint.rotation * Quaternion.Euler(0f, randomYaw, 0f);

            Bullet bullet = pool.Get();
            bullet.transform.SetPositionAndRotation(firePoint.position, bulletRotation);
            bullet.Setup(currentWeapon.bulletSpeed, currentWeapon.damage, currentWeapon.impactVfxPrefab, b => pool.Release(b));
        }

        if (currentWeapon.muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(currentWeapon.muzzleFlashPrefab, firePoint.position, firePoint.rotation, firePoint);
            Destroy(flash, 0.5f);
        }

        if (currentWeapon.shootSound != null)
        {
            _audioSource.PlayOneShot(currentWeapon.shootSound);
        }

        _currentRecoilOffset = new Vector3(0f, 0f, -currentWeapon.recoilKickback);

        if (_playerAnimation != null)
        {
            _playerAnimation.PlayShootAnimation();
        }
    }

    private void UpdateRecoil()
    {
        if (weaponHolder == null) return;

        _currentRecoilOffset = Vector3.Lerp(_currentRecoilOffset, Vector3.zero, recoilRecoverySpeed * Time.deltaTime);
        weaponHolder.localPosition = _holderDefaultLocalPos + _currentRecoilOffset;
    }
    private ObjectPool<Bullet> GetOrCreateBulletPool(GameObject prefab)
    {
        if (_bulletPools.TryGetValue(prefab, out ObjectPool<Bullet> existingPool))
        {
            return existingPool;
        }

        ObjectPool<Bullet> newPool = new ObjectPool<Bullet>(
            createFunc: () => Instantiate(prefab).GetComponent<Bullet>(),
            actionOnGet: b => b.gameObject.SetActive(true),
            actionOnRelease: b => b.gameObject.SetActive(false),
            actionOnDestroy: b => Destroy(b.gameObject),
            collectionCheck: false,
            defaultCapacity: 30,
            maxSize: 100
        );

        _bulletPools.Add(prefab, newPool);
        return newPool;
    }
}