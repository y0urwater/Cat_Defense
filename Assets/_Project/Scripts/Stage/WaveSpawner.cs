using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class WaveSpawner : MonoBehaviour
{
    public event Action<int> OnEnemyCountChanged;

    [SerializeField] private TrackPath trackPath;
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private int defaultPoolCapacity = 60;  
    [SerializeField] private List<Enemy> _activeEnemies = new();

    private ObjectPool<Enemy> _enemyPool;

    public IReadOnlyList<Enemy> ActiveEnemies => _activeEnemies;
    public int ActiveEnemyCount => _activeEnemies.Count;

    private void Awake()
    {
         
         
         
         
         
         

        _enemyPool = new ObjectPool<Enemy>(
            createFunc: () =>
            {
                Enemy enemy = Instantiate(enemyPrefab, transform);
                enemy.BindHealthBar();
                return enemy;
            },
            actionOnGet: (enemy) => enemy.gameObject.SetActive(true),
            actionOnRelease: (enemy) => enemy.gameObject.SetActive(false),
            actionOnDestroy: enemy =>
            {
                if (enemy != null)
                    Destroy(enemy.gameObject);
            },
            defaultCapacity: defaultPoolCapacity
        );
    }

    public Enemy SpawnEnemy(EnemySpawnSpec spec)
    {
         
         
         

        Enemy enemy = _enemyPool.Get();
        enemy.transform.position = trackPath.firstWaypoint.position;
        enemy.Initialize(trackPath, spec);
        enemy.OnDied += HandleEnemyDied;
        _activeEnemies.Add(enemy);
        OnEnemyCountChanged?.Invoke(_activeEnemies.Count);
        return enemy;
    }

    private void HandleEnemyDied(Enemy enemy)
    {
         
        enemy.OnDied -= HandleEnemyDied;
        _activeEnemies.Remove(enemy);
        _enemyPool.Release(enemy);
        OnEnemyCountChanged?.Invoke(_activeEnemies.Count);
    }

    public void ClearAllEnemies()
    {
        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = _activeEnemies[i];
            enemy.OnDied -= HandleEnemyDied;
            _enemyPool.Release(enemy);
        }
        _activeEnemies.Clear();
        OnEnemyCountChanged?.Invoke(_activeEnemies.Count);
    }
}