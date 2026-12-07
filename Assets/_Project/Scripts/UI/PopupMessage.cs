using System;
using TMPro;
using UnityEngine;

 
 
 
public class PopupMessage : MonoBehaviour
{
    private const float LifeSeconds = 0.3f;

    public event Action<PopupMessage> OnFinished;

     
    public const float KillSideOffset = 0.15f;

    [SerializeField] private TMP_Text message;
    [SerializeField] private float riseDistance = 0.3f;
    [SerializeField] private float horizontalRange = 0.35f;
    [SerializeField] private float verticalRange = 0.2f;

    private Vector3 _startPosition;
    private float _elapsed;
    private bool _isPlaying;

    private bool _isUpper;

    private Vector3 _floatingDirection;

    public void Play(string message, Color color, Vector3 position, bool randomVertical, bool isUpper = true)
    {
        position.x += UnityEngine.Random.Range(-horizontalRange, horizontalRange);
        _isUpper = isUpper;
        Begin(message, color, position, isUpper, randomVertical);
    }

     
    public void Play(string message, Color color, Vector3 position, float horizontalOffset, bool randomVertical, bool isUpper = true)
    {
        position.x += horizontalOffset;
        _isUpper = isUpper;
        Begin(message, color, position, isUpper, randomVertical);
    }

    private void Begin(string message, Color color, Vector3 position, bool isUpper, bool randomVertical)
    {
        if (randomVertical)
        {
            position.y += UnityEngine.Random.Range(0f, verticalRange);
        }
        transform.position = position;
        _startPosition = position;
        _elapsed = 0f;
        _isPlaying = true;

        if (this.message != null)
        {
            this.message.text = message;
            this.message.color = color;
        }

        SetAlpha(1f);
    }

     
    public void Stop()
    {
        _isPlaying = false;
    }

    private void Update()
    {
        if (!_isPlaying)
            return;

        _elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(_elapsed / LifeSeconds);

        if (_isUpper)
        {
            _floatingDirection = Vector3.up;
        }
        else
        {
            _floatingDirection = Vector3.down;
        }

        transform.position = _startPosition + _floatingDirection * (riseDistance * progress);
        SetAlpha(1f - progress);

        if (progress < 1f)
            return;

        _isPlaying = false;
        OnFinished?.Invoke(this);
    }

     
    private void SetAlpha(float alpha)
    {
        if (message == null)
            return;

        Color color = message.color;
        color.a = alpha;
        message.color = color;
    }
}
