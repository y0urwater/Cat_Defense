using UnityEngine;
using UnityEngine.Pool;

public class ProjectilePool : MonoBehaviour
{
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private int defaultCapacity = 80;

    private ObjectPool<Projectile> _pool;

    private void Awake()
    {
        _pool = new ObjectPool<Projectile>(
            createFunc: () => Instantiate(projectilePrefab, transform),
            actionOnGet: p => p.gameObject.SetActive(true),
            actionOnRelease: p => p.gameObject.SetActive(false),
            actionOnDestroy: projectile =>
            {
                if (projectile != null)
                    Destroy(projectile.gameObject);
            },
            defaultCapacity: defaultCapacity
        );
    }

    public void SpawnProjectile(ProjectileSpec spec, Vector3 spawnPosition)
    {
        Projectile projectile = _pool.Get();
        projectile.OnFinished += HandleProjectileFinished;
        projectile.Initialize(spec, spawnPosition);
    }

    private void HandleProjectileFinished(Projectile projectile)
    {
        projectile.OnFinished -= HandleProjectileFinished;
        _pool.Release(projectile);
    }
}