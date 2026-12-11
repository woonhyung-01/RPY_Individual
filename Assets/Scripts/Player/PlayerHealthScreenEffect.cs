using System.Collections;
using UnityEngine;

public class PlayerHealthScreenEffect : MonoBehaviour
{
    [SerializeField] private Material hitBorderMaterial;
    [SerializeField, Range(0f, 0.2f)] private float peakBorderAmount = 0.03f;
    [SerializeField, Min(0.05f)] private float flashDuration = 0.1f;

    private static readonly int HitAmountId = Shader.PropertyToID("_HitAmount");
    private Coroutine flashRoutine;

    private void Awake()
    {
        ResetBorder();
    }

    private void OnEnable()
    {
        ResetBorder();
    }

    private void OnDisable()
    {
        ResetBorder();
    }

    // 플레이어가 피격될 때 호출
    public void TriggerHitBorder()
    {
        if (hitBorderMaterial == null || !gameObject.activeInHierarchy) return;

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        float elapsed = 0f;
        hitBorderMaterial.SetFloat(HitAmountId, peakBorderAmount);

        while (elapsed < flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / flashDuration);
            float currentAmount = Mathf.Lerp(peakBorderAmount, 0f, t);
            hitBorderMaterial.SetFloat(HitAmountId, currentAmount);
            yield return null;
        }

        hitBorderMaterial.SetFloat(HitAmountId, 0f);
        flashRoutine = null;
    }

    public void ResetBorder()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (hitBorderMaterial != null)
        {
            hitBorderMaterial.SetFloat(HitAmountId, 0f);
        }
    }
}