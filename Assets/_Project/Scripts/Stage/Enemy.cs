using System;
using DG.Tweening;
using UnityEngine;

public struct EnemySpawnSpec
{
    public float MaxHp;
    public float MoveSpeed;
    public double GoldReward;
    public bool IsBoss;
    public Sprite Appearance;  
}

public class Enemy : MonoBehaviour
{
    public event Action<Enemy> OnDied;  

    [SerializeField] private SpriteRenderer spriteRenderer;

    private EnemyHealthBar _healthBar;
    private bool _healthBarBound;

    private TrackPath _trackPath;
    private int _targetWaypointIndex;

    private const float BossScale = 1.4f;
    private const float StretchScale = 1.35f;
    private const float StretchDuration = 0.45f;

    private float _maxHp;
    private float _currentHp;
    private float _moveSpeed;
    private double _goldReward;
    private bool _isBoss;

    public float CurrentHp => _currentHp;
    public float MaxHp => _maxHp;
    private float HpRatio => _maxHp > 0f ? Mathf.Clamp01(_currentHp / _maxHp) : 0f;

     
    public void BindHealthBar()
    {
        if (_healthBarBound)
            return;

        _healthBar = GetComponentInChildren<EnemyHealthBar>(true);
        if (_healthBar == null)
            return;

        OnDied += _healthBar.ResetState;
        _healthBarBound = true;
    }

    public void Initialize(TrackPath path, EnemySpawnSpec spec)
    {
        _trackPath = path;
        _maxHp = spec.MaxHp;
        _currentHp = spec.MaxHp;
        _moveSpeed = spec.MoveSpeed;
        _goldReward = spec.GoldReward;
        _isBoss = spec.IsBoss;
        _targetWaypointIndex = _trackPath.GetNextIndex(0);
        spriteRenderer.flipX = false;
        transform.localScale = Vector3.one * (_isBoss ? BossScale : 1f);
        ApplyAppearance(spec.Appearance);
        PlayIdleStretch();
    }

    private void OnDisable()
    {
        StopIdleStretch();
    }

     
    private void PlayIdleStretch()
    {
        Transform visual = SpriteTransform;
        if (visual == null)
            return;

        visual.DOKill();
        visual.localScale = Vector3.one;
        visual.DOScale(new Vector3(1f, StretchScale, 1f), StretchDuration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine)
            .SetLink(visual.gameObject, LinkBehaviour.KillOnDisable);
    }

     
    private void StopIdleStretch()
    {
        Transform visual = SpriteTransform;
        if (visual == null)
            return;

        visual.DOKill();
        visual.localScale = Vector3.one;
    }

    private Transform SpriteTransform => spriteRenderer != null ? spriteRenderer.transform : null;

    private void ApplyAppearance(Sprite appearance)
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null || appearance == null)
            return;

        spriteRenderer.sprite = appearance;
    }

    private void Update()
    {
        MoveAlongTrack();
    }

    private void MoveAlongTrack()
    {
         
         
         
        if (_trackPath != null)
        {
            Vector3 targetPosition = _trackPath.GetWaypointPosition(_targetWaypointIndex);
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, _moveSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, targetPosition) < 0.05f)
            {
                _targetWaypointIndex = _trackPath.GetNextIndex(_targetWaypointIndex);
                if (_targetWaypointIndex == 1 || _targetWaypointIndex == 3)
                    spriteRenderer.flipX = !spriteRenderer.flipX;
            }
        }
    }

    public void TakeDamage(float damage)
    {
         
        _currentHp -= damage;
        if (_currentHp <= 0f)
        {
            int gold = (int)_goldReward;
            if (CurrencyManager.Instance != null)
                CurrencyManager.Instance.AddGold(gold);

            if (gold > 0)
                PopupMessagePool.Instance?.Show($"+{gold}G", new Color(1f, 0.85f, 0.2f), transform.position, PopupMessage.KillSideOffset);

            OnDied?.Invoke(this);
            return;
        }

        _healthBar?.ShowDamage(HpRatio);
    }
}