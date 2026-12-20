using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "ZombieWar/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Info")]
    public string weaponName = "Name_gun";

    [Header("Combat Stats")]
    public float damage = 15f;
    public float fireRate = 8f;  
    public float bulletSpeed = 35f;
    public int pelletsPerShot = 1;
    public float spreadAngle = 3f;

    [Header("Recoil & Effects")]
    public float recoilKickback = 0.1f;
    public GameObject bulletPrefab;
    public GameObject muzzleFlashPrefab;
    public GameObject impactVfxPrefab;
    public AudioClip shootSound;
}