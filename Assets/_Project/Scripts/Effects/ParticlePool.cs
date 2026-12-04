using UnityEngine;
using UnityEngine.Pool;

 
 
 
 
public class ParticlePool : MonoBehaviour
{
    public static ParticlePool Instance { get; private set; }

    [SerializeField] private ParticleSystem explosionPrefab;
    [SerializeField] private ParticleSystem smokePrefab;
    [SerializeField] private int defaultCapacity = 30;

    private ObjectPool<PooledParticle> _explosionPool;
    private ObjectPool<PooledParticle> _smokePool;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _explosionPool = CreatePool(explosionPrefab);
        _smokePool = CreatePool(smokePrefab);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        _explosionPool?.Dispose();
        _smokePool?.Dispose();
        _explosionPool = null;
        _smokePool = null;
    }

     
    public void PlayExplosion(Vector3 position)
    {
        Play(_explosionPool, position);
    }

     
    public void PlaySmoke(Vector3 position)
    {
        Play(_smokePool, position);
    }

    private ObjectPool<PooledParticle> CreatePool(ParticleSystem prefab)
    {
        if (prefab == null)
            return null;

        int capacity = Mathf.Max(1, defaultCapacity);
        ObjectPool<PooledParticle> pool = new ObjectPool<PooledParticle>(
            createFunc: () =>
            {
                ParticleSystem instance = Instantiate(prefab, transform);
                PooledParticle pooled = instance.GetComponent<PooledParticle>();
                if (pooled == null)
                    pooled = instance.gameObject.AddComponent<PooledParticle>();
                return pooled;
            },
            actionOnGet: particle => particle.gameObject.SetActive(true),
            actionOnRelease: particle =>
            {
                particle.Stop();
                particle.transform.SetParent(transform, false);
                particle.gameObject.SetActive(false);
            },
            actionOnDestroy: particle =>
            {
                if (particle != null)
                    Destroy(particle.gameObject);
            },
            defaultCapacity: capacity);

        Prewarm(pool, capacity);
        return pool;
    }

    private static void Play(ObjectPool<PooledParticle> pool, Vector3 position)
    {
        if (pool == null)
            return;

        PooledParticle particle = pool.Get();
        particle.OnFinished += HandleFinished;
        particle.Play(position);

        void HandleFinished(PooledParticle finished)
        {
            finished.OnFinished -= HandleFinished;
            pool.Release(finished);
        }
    }

     
    private static void Prewarm(ObjectPool<PooledParticle> pool, int count)
    {
        PooledParticle[] created = new PooledParticle[count];
        for (int i = 0; i < created.Length; i++)
            created[i] = pool.Get();

        for (int i = 0; i < created.Length; i++)
            pool.Release(created[i]);
    }
}
