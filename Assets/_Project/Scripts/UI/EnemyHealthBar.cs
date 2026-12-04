using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    private const float FadeDuration = 1.5f;

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image fillImage;

    private float _fadeTimer;
    private bool _isFading;

    private void Awake()
    {
        if (fillImage != null)
        {
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        ResetState(null);
    }

     
    private void SetFillRatio(float ratio)
    {
        if (fillImage == null)
            return;

        fillImage.fillAmount = Mathf.Clamp01(ratio);
    }

     
    private void SetAlpha(float alpha)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = Mathf.Clamp01(alpha);
    }

     
    public void ShowDamage(float ratio)
    {
        SetFillRatio(ratio);
        SetAlpha(1f);
        _fadeTimer = FadeDuration;
        _isFading = true;
    }

     
    public void ResetState(Enemy enemy)
    {
        _isFading = false;
        _fadeTimer = 0f;
        SetFillRatio(1f);
        SetAlpha(0f);
    }

    private void Update()
    {
        if (!_isFading)
            return;

        _fadeTimer -= Time.deltaTime;
        SetAlpha(_fadeTimer / FadeDuration);

        if (_fadeTimer > 0f)
            return;

        _isFading = false;
        SetAlpha(0f);
    }
}
