using UnityEngine;
using UnityEngine.UI;

public class ZombieHealthBar : MonoBehaviour
{
    [SerializeField] private ZombieAI zombie;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private GameObject barVisualRoot;

    private Camera _mainCamera;

    private void Awake()
    {
        _mainCamera = Camera.main;
        if (zombie == null) zombie = GetComponentInParent<ZombieAI>();
    }

    private void OnEnable()
    {
        if (zombie != null)
        {
            zombie.OnHealthChanged += HandleHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (zombie != null)
        {
            zombie.OnHealthChanged -= HandleHealthChanged;
        }
    }

    private void LateUpdate()
    {
        if (_mainCamera != null)
        {
            transform.forward = _mainCamera.transform.forward;
        }
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (healthSlider != null && max > 0f)
        {
            healthSlider.value = current / max;
        }

        if (barVisualRoot != null)
        {
            barVisualRoot.SetActive(current > 0f);
        }
    }
}