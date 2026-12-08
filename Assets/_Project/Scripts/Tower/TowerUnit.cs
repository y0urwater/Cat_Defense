using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public enum TowerSpecialType
{
    None,
    Splash,
    BonusGold,
    MissingHpBonus
}

public class TowerUnit : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform spawnProjectileTransform;

    private TowerDataDto _data;
    private float _attackCooldown;

    private const float FireStretchScale = 1.28f;
    private const float FireStretchDuration = 0.16f;
    private const float MinFireEffectInterval = 0.5f;

    private WaveSpawner _waveSpawner;
    private ProjectilePool _projectilePool;
    private ProjectileSpec _baseProjectileSpec;
    private float _nextFireEffectTime;

    public int TowerId => _data != null ? _data.towerId : 0;
    public TowerGrade CatalogGrade => _data != null ? _data.grade : TowerGrade.D;
    public bool HasTowerData => _data != null;

     
    public void BindCombat(WaveSpawner spawner, ProjectilePool projectilePool)
    {
        _waveSpawner = spawner;
        _projectilePool = projectilePool;
    }

     
    public void ClearIdentity()
    {
        _data = null;
        _attackCooldown = 0f;
        _nextFireEffectTime = 0f;
        _baseProjectileSpec = default;
        StopFireEffect();

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = null;
            spriteRenderer.enabled = false;
        }
    }

     
    public void SetIdentity(TowerDataDto data)
    {
        _data = data;
        _attackCooldown = GetAttackInterval();

        if (GameDataManager.Instance == null)
            return;

        GameDataManager.Instance.TryCreateBaseProjectileSpec(_data, out _baseProjectileSpec);
        ApplyTowerSprite();
    }

    private void ApplyTowerSprite()
    {
        if (spriteRenderer == null || _data == null || GameDataManager.Instance == null)
            return;

        spriteRenderer.enabled = true;
        spriteRenderer.sprite = GameDataManager.Instance.GetTowerSprite(_data.grade, _data.towerId);
    }

     
    public void SetFlipX(bool flipX)
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = flipX;

        if (spawnProjectileTransform != null)
        {
            Vector3 pos = spawnProjectileTransform.localPosition;
            pos.x = flipX ? -Mathf.Abs(pos.x) : Mathf.Abs(pos.x);
            spawnProjectileTransform.localPosition = pos;
        }
    }

    private void Update()
    {
        if (_data == null || _waveSpawner == null)
            return;

        _attackCooldown -= Time.deltaTime;
        if (_attackCooldown <= 0f && TryAttack())
        {
            _attackCooldown = GetAttackInterval();
        }
    }

    private bool TryAttack()
    {
        float damage = CalculateFinalDamage(out bool isCritical);

        Enemy primaryTarget = FindNearestTarget();
        if (primaryTarget == null)
            return false;

        FireProjectile(primaryTarget, damage, isCritical);
        return true;
    }

    private void FireProjectile(Enemy target, float damage, bool isCritical)
{
    ProjectileSpec spec = _baseProjectileSpec;
    spec.Target = target;
    spec.Damage = damage;
        spec.IsCritical = isCritical;

        PlayFireEffect();
        _projectilePool.SpawnProjectile(spec, spawnProjectileTransform.position);
    }

     
    private void PlayFireEffect()
    {
        if (Time.time < _nextFireEffectTime)
            return;

        Transform visual = SpriteTransform;
        if (visual == null)
            return;

        _nextFireEffectTime = Time.time + Mathf.Max(GetAttackInterval(), MinFireEffectInterval);
        visual.DOKill();
        visual.localScale = Vector3.one;
        visual.DOScale(new Vector3(1f, FireStretchScale, 1f), FireStretchDuration)
            .SetLoops(2, LoopType.Yoyo)
            .SetEase(Ease.OutQuad)
            .SetLink(visual.gameObject, LinkBehaviour.KillOnDisable);
    }

     
    private void StopFireEffect()
    {
        Transform visual = SpriteTransform;
        if (visual == null)
            return;

        visual.DOKill();
        visual.localScale = Vector3.one;
    }

    private Transform SpriteTransform => spriteRenderer != null ? spriteRenderer.transform : null;

    private Enemy FindNearestTarget()
    {
        IReadOnlyList<Enemy> enemies = _waveSpawner.ActiveEnemies;
        Enemy nearest = null;
        float minSqrDist = _data.attackRange * _data.attackRange;
        Vector3 myPos = transform.position;

        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            float sqrDist = (enemy.transform.position - myPos).sqrMagnitude;
            if (sqrDist <= minSqrDist)
            {
                minSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        return nearest;
    }

    private float CalculateFinalDamage(out bool isCritical)
    {
        float attackMultiplier = 1f;
        float permanentMultiplier = 1f;
        float criticalMultiplier = 1f;
        isCritical = false;
        PlayerStatManager stats = PlayerStatManager.Instance;
        if (stats != null)
        {
            attackMultiplier = stats.AttackPowerMultiplier;
            permanentMultiplier = stats.PermanentAttackPowerMultiplier;
            if (stats.RollCritical())
            {
                isCritical = true;
                criticalMultiplier = stats.CriticalDamageMultiplier;
            }
        }

        return _data.baseDamage * attackMultiplier * permanentMultiplier * criticalMultiplier;
    }

     
    private float GetAttackInterval()
    {
        float speedMultiplier = PlayerStatManager.Instance != null
            ? PlayerStatManager.Instance.TotalAttackSpeedMultiplier
            : 1f;
        return _data.attackInterval / Mathf.Max(0.01f, speedMultiplier);
    }
}