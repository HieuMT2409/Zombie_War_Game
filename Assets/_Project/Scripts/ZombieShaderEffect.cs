using System;
using System.Collections;
using UnityEngine;

public class ZombieShaderEffect : MonoBehaviour
{
    [Header("Effect Timings")]
    [SerializeField] private float hitFlashDuration = 0.1f;
    [SerializeField] private float dissolveDuration = 1.2f;

    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
    private static readonly int DissolveId = Shader.PropertyToID("_DissolveAmount");

    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _flashRoutine;
    private Coroutine _dissolveRoutine;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>(true);
        _propBlock = new MaterialPropertyBlock();
    }

    public void ResetEffect()
    {
        StopAllCoroutines();
        ApplyShaderValues(0f, 0f);
    }

    public void PlayHitFlash()
    {
        if (_flashRoutine != null) StopCoroutine(_flashRoutine);
        _flashRoutine = StartCoroutine(HitFlashCoroutine());
    }

    public void PlayDissolve(Action onComplete = null)
    {
        if (_dissolveRoutine != null) StopCoroutine(_dissolveRoutine);
        _dissolveRoutine = StartCoroutine(DissolveCoroutine(onComplete));
    }

    private IEnumerator HitFlashCoroutine()
    {
        ApplyFloatProperty(HitFlashId, 1f);
        yield return new WaitForSeconds(hitFlashDuration);
        ApplyFloatProperty(HitFlashId, 0f);
        _flashRoutine = null;
    }

    private IEnumerator DissolveCoroutine(Action onComplete)
    {
        ApplyFloatProperty(HitFlashId, 0f);

        float elapsed = 0f;
        while (elapsed < dissolveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / dissolveDuration);
            ApplyFloatProperty(DissolveId, progress);
            yield return null;
        }

        ApplyFloatProperty(DissolveId, 1f);
        onComplete?.Invoke();
    }

    private void ApplyFloatProperty(int propertyId, float value)
    {
        foreach (Renderer rend in _renderers)
        {
            if (rend == null) continue;
            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetFloat(propertyId, value);
            rend.SetPropertyBlock(_propBlock);
        }
    }

    private void ApplyShaderValues(float hitFlash, float dissolve)
    {
        foreach (Renderer rend in _renderers)
        {
            if (rend == null) continue;
            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetFloat(HitFlashId, hitFlash);
            _propBlock.SetFloat(DissolveId, dissolve);
            rend.SetPropertyBlock(_propBlock);
        }
    }
}