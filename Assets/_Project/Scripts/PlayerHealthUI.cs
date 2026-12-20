using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image damageOverlay;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Damage Flash Settings")]
    [SerializeField, Range(0f, 1f)] private float flashMaxAlpha = 0.45f;
    [SerializeField] private float flashFadeSpeed = 2.5f;

    private float _currentFlashAlpha;

    private void OnEnable()
    {
        if (playerHealth == null) return;

        playerHealth.OnHealthChanged += UpdateHealthBar;
        playerHealth.OnDamaged += TriggerDamageFlash;
        playerHealth.OnDied += ShowGameOver;
    }

    private void OnDisable()
    {
        if (playerHealth == null) return;

        playerHealth.OnHealthChanged -= UpdateHealthBar;
        playerHealth.OnDamaged -= TriggerDamageFlash;
        playerHealth.OnDied -= ShowGameOver;
    }

    private void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        SetOverlayAlpha(0f);
    }

    private void Update()
    {
        if (_currentFlashAlpha > 0f)
        {
            _currentFlashAlpha = Mathf.MoveTowards(_currentFlashAlpha, 0f, flashFadeSpeed * Time.deltaTime);
            SetOverlayAlpha(_currentFlashAlpha);
        }
    }

    private void UpdateHealthBar(float current, float max)
    {
        if (healthSlider != null && max > 0f)
        {
            healthSlider.value = current / max;
        }
    }

    private void TriggerDamageFlash()
    {
        _currentFlashAlpha = flashMaxAlpha;
        SetOverlayAlpha(_currentFlashAlpha);
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (damageOverlay == null) return;

        Color c = damageOverlay.color;
        c.a = alpha;
        damageOverlay.color = c;
    }

    private void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}