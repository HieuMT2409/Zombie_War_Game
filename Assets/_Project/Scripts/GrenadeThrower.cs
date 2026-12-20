using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GrenadeThrower : MonoBehaviour
{
    [Header("Grenade Setup")]
    [SerializeField] private GameObject grenadePrefab;
    [SerializeField] private Transform throwPoint;      
    [SerializeField] private float throwForwardForce = 10f;
    [SerializeField] private float throwUpwardForce = 5.5f;
    [SerializeField] private float cooldown = 5f;     

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip throwSound;

    [Header("Cooldown UI")]
    [SerializeField] private Button grenadeButton;
    [SerializeField] private Image cooldownFillImage;    
    [SerializeField] private TMP_Text cooldownText;     

    private float _nextThrowTime;
    private Collider[] _ownerColliders;
    private AudioSource _audioSource;

    private void Awake()
    {
        _ownerColliders = GetComponentsInChildren<Collider>();
        _audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        ResetCooldownUI();
    }

    private void Update()
    {
        HandleKeyboardShortcut();
        UpdateCooldownUI();
    }

    private void HandleKeyboardShortcut()
    {
        bool pressedG = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
            pressedG = true;
#else
        if (Input.GetKeyDown(KeyCode.G))
            pressedG = true;
#endif

        if (pressedG)
        {
            TryThrowGrenade();
        }
    }

    public void TryThrowGrenade()
    {
        if (Time.time < _nextThrowTime) return;
        if (grenadePrefab == null || throwPoint == null) return;

        _nextThrowTime = Time.time + cooldown;

        GameObject grenadeObj = Instantiate(grenadePrefab, throwPoint.position, throwPoint.rotation);
        if (grenadeObj.TryGetComponent<Grenade>(out Grenade grenade))
        {
            Vector3 throwVelocity = throwPoint.forward * throwForwardForce + Vector3.up * throwUpwardForce;
            grenade.Launch(throwVelocity, _ownerColliders);
        }

        if (throwSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(throwSound);
        }
    }

    private void UpdateCooldownUI()
    {
        float remaining = _nextThrowTime - Time.time;

        if (remaining > 0f)
        {
            if (grenadeButton != null) grenadeButton.interactable = false;
            if (cooldownFillImage != null) cooldownFillImage.fillAmount = remaining / cooldown;
            if (cooldownText != null)
            {
                cooldownText.gameObject.SetActive(true);
                cooldownText.text = Mathf.CeilToInt(remaining).ToString();
            }
        }
        else
        {
            ResetCooldownUI();
        }
    }

    private void ResetCooldownUI()
    {
        if (grenadeButton != null) grenadeButton.interactable = true;
        if (cooldownFillImage != null) cooldownFillImage.fillAmount = 0f;
        if (cooldownText != null) cooldownText.gameObject.SetActive(false);
    }
}