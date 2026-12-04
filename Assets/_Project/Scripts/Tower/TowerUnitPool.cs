using UnityEngine;
using UnityEngine.Pool;

 
 
 
 
public class TowerUnitPool : MonoBehaviour
{
     
    [SerializeField] private TowerUnit towerPrefab;

     
    [SerializeField] private WaveSpawner waveSpawner;

     
    [SerializeField] private ProjectilePool projectilePool;

     
    [SerializeField] private int defaultCapacity = 10;

    private ObjectPool<TowerUnit> _pool;

    private void Awake()
    {
        if (towerPrefab == null)
            return;

        _pool = new ObjectPool<TowerUnit>(
            createFunc: CreateUnit,
            actionOnGet: unit => unit.gameObject.SetActive(true),
            actionOnRelease: ReturnUnit,
            actionOnDestroy: unit =>
            {
                if (unit != null)
                    Destroy(unit.gameObject);
            },
            defaultCapacity: Mathf.Max(1, defaultCapacity));
        EnsureCount(defaultCapacity);
    }

    private void OnDestroy()
    {
        _pool?.Dispose();
        _pool = null;
    }

     
    public void EnsureCount(int count)
    {
        if (_pool == null)
            return;

        int missing = count - _pool.CountAll;
        if (missing <= 0)
            return;

        TowerUnit[] parked = new TowerUnit[_pool.CountInactive];
        for (int i = 0; i < parked.Length; i++)
            parked[i] = _pool.Get();

        TowerUnit[] created = new TowerUnit[missing];
        for (int i = 0; i < created.Length; i++)
            created[i] = _pool.Get();

        for (int i = 0; i < parked.Length; i++)
            _pool.Release(parked[i]);
        for (int i = 0; i < created.Length; i++)
            _pool.Release(created[i]);
    }

     
    public TowerUnit Get(TowerDataDto data)
    {
        if (data == null || _pool == null)
            return null;

        TowerUnit unit = _pool.Get();
        unit.SetIdentity(data);
        return unit;
    }

     
    public void Release(TowerUnit unit)
    {
        if (unit == null || _pool == null)
            return;

        _pool.Release(unit);
    }

    private TowerUnit CreateUnit()
    {
        TowerUnit unit = Instantiate(towerPrefab, transform);
        unit.BindCombat(waveSpawner, projectilePool);
        unit.ClearIdentity();
        return unit;
    }

    private void ReturnUnit(TowerUnit unit)
    {
        unit.ClearIdentity();
        unit.transform.SetParent(transform, false);
        unit.gameObject.SetActive(false);
    }
}
