using System;
using UnityEngine;

public struct ProjectileSpec
{
    public Enemy Target;
    public float Damage;
    public bool IsCritical;
    public float Speed;
    public TowerSpecialType SpecialType;
    public float SpecialValue;
    public Color Color;
    public Sprite Sprite;
}

public class Projectile : MonoBehaviour
{
     
    private const float SpriteForwardAngle = 45f;

    public event Action<Projectile> OnFinished;

    [SerializeField] private SpriteRenderer spriteRenderer;

    private ProjectileSpec _spec;
    private Vector3 _lastTargetPosition;
    private bool _isActive;
    private bool _isFinished = false;

    public void Initialize(ProjectileSpec spec, Vector3 spawnPosition)
    {
        transform.position = spawnPosition;
        _spec = spec;
        _isActive = true;
        _isFinished = false;

        if (spriteRenderer != null)
        {
            if (spec.Sprite != null)
                spriteRenderer.sprite = spec.Sprite;

            spriteRenderer.color = spec.Color;
        }

        if (_spec.SpecialType == TowerSpecialType.Splash)
            transform.rotation = Quaternion.identity;
        else if (IsTargetAlive())
        {
            _lastTargetPosition = _spec.Target.transform.position;
            FaceFlightDirection();
        }
    }

    private void Update()
    {
        if (!_isActive)
        return;

        if (!_isFinished &&IsTargetAlive())
            _lastTargetPosition = _spec.Target.transform.position;
        else
        {
            _isFinished = true;
        }

        FaceFlightDirection();
        transform.position = Vector3.MoveTowards(transform.position, _lastTargetPosition, _spec.Speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, _lastTargetPosition) < 0.1f)
        {
            OnHit();
            Finish();
        }
    }

    private void OnHit()
    {
         
        if (_spec.SpecialType == TowerSpecialType.Splash)
        {
            PlayHitParticle();
            Collider2D[] hits = Physics2D.OverlapCircleAll(_lastTargetPosition, _spec.SpecialValue);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent(out Enemy enemy) && enemy.gameObject.activeInHierarchy)
                    HitEnemy(enemy, _spec.Damage);
            }
            return;
        }

         
        if (_isFinished || !IsTargetAlive())
            return;

        PlayHitParticle();

        switch (_spec.SpecialType)
        {
            case TowerSpecialType.None:
                HitEnemy(_spec.Target, _spec.Damage);
                break;

            case TowerSpecialType.BonusGold:
                HitEnemy(_spec.Target, _spec.Damage);
                int bonusGold = Mathf.Max(1, Mathf.RoundToInt(StageManager.Instance.CurrentStage * _spec.SpecialValue));
                CurrencyManager.Instance.AddGold(bonusGold);
                break;

            case TowerSpecialType.MissingHpBonus:
                float missingHp = Mathf.Max(0f, _spec.Target.MaxHp - _spec.Target.CurrentHp);
                HitEnemy(_spec.Target, _spec.Damage + missingHp * _spec.SpecialValue);
                break;
        }
    }

     
    private void PlayHitParticle()
    {
        if (_spec.SpecialType == TowerSpecialType.Splash)
            ParticlePool.Instance?.PlayExplosion(_lastTargetPosition);
        else
            ParticlePool.Instance?.PlaySmoke(_lastTargetPosition);
    }

     
    private void HitEnemy(Enemy enemy, float damage)
    {
        if (enemy == null)
            return;

        Vector3 hitPosition = enemy.transform.position;
        enemy.TakeDamage(damage);
        Color textColor = _spec.IsCritical ? Color.red : Color.white;
        string damageText = Mathf.RoundToInt(damage).ToString();
        if (enemy.CurrentHp <= 0f)
            PopupMessagePool.Instance?.Show(damageText, textColor, hitPosition, -PopupMessage.KillSideOffset, true);
        else
            PopupMessagePool.Instance?.Show(damageText, textColor, hitPosition, true);
    }

     
    private void FaceFlightDirection()
    {
        if (_spec.SpecialType == TowerSpecialType.Splash)
            return;

        Vector3 direction = _lastTargetPosition - transform.position;
        if (direction.sqrMagnitude < 0.0001f)
            return;

        float travelAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, travelAngle - SpriteForwardAngle);
    }

    private bool IsTargetAlive()
    {
        return _spec.Target != null && _spec.Target.gameObject.activeInHierarchy;
    }

    private void Finish()
    {
        _isActive = false;
        OnFinished?.Invoke(this);
    }
}