using System;
using System.Threading;
using UnityEngine;

public enum StageState
{
    NormalWave,
    BossFight,
    Farming,
    Result
}

public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    public event Action<int, StageState> OnStageStateChanged;
    public event Action<float> OnBossTimerChanged;
    public event Action<int> OnWaveCountdown;
    public event Action<string> OnStageNotice;
    public event Action<string> OnBossAppeared;

    private enum StageResult
    {
        None,
        Clear,
        Fail
    }

    [Header("References")]
    [SerializeField] private WaveSpawner waveSpawner;

    [Header("Stage Rules")]
    [SerializeField] private int maxEnemyLimit = 50;           
    [SerializeField] private int farmingMaxEnemies = 30;       
    [SerializeField] private int totalSpawnsForBoss = 60;      
    [SerializeField] private float bossTimeLimit = 30f;
    [SerializeField] private float spawnInterval = 0.6f;
    [SerializeField] private float waveStartDelay = 3f;

    private int _currentStage = 1;
    private int _spawnedCount;
    private StageState _currentState = StageState.NormalWave;
    private float _bossRemainingTime;
    private float _waveStartCountdown;
    private int _shownWaveCountdown = -1;
    private StageResult _pendingResult;
    private float _resultDelay;
    private const float ResultDelaySeconds = 2f;
    private Enemy _currentBoss;
    private EnemySpawnSpec _normalEnemySpec;
    private EnemySpawnSpec _bossEnemySpec;

    private CancellationTokenSource _cts;
    private bool _sessionStarted;

    public int CurrentStage => _currentStage;
    public int MaxEnemyCount => maxEnemyLimit;
    public StageState CurrentState => _currentState;
    public float BossRemainingTime => _bossRemainingTime;
    public bool IsWaveCountingDown => _waveStartCountdown > 0f;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        waveSpawner.OnEnemyCountChanged += HandleEnemyCountChanged;
    }

    private void Start()
    {
        _cts = new CancellationTokenSource();
        if (GameDataManager.Instance == null)
            BeginSavedSession();
    }

     
    public void BeginSavedSession()
    {
        if (_sessionStarted)
            return;

        _sessionStarted = true;
        bool continueFarming = GameDataManager.Instance != null && GameDataManager.Instance.HasLoadedSave;
        StartStage(GetSavedStage(), continueFarming ? StageState.Farming : StageState.NormalWave);
        _ = RunSpawnLoopAsync(_cts.Token);
    }

    private void OnDisable()
    {
        if (waveSpawner != null)
            waveSpawner.OnEnemyCountChanged -= HandleEnemyCountChanged;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private void Update()
    {
        UpdateBossTimer();
        UpdateWaveCountdown();
        UpdateStageResult();
    }

     
    private static int GetSavedStage()
    {
        if (GameDataManager.Instance != null && GameDataManager.Instance.TryGetPlayerSave(out PlayerSaveData save))
            return Mathf.Max(1, save.currentStage);

        return 1;
    }

    private void StartStage(int stage)
    {
        StartStage(stage, StageState.NormalWave);
    }

     
    private void StartStage(int stage, StageState state)
    {
        _currentStage = stage;
        _spawnedCount = 0;
        _currentState = state;
        _waveStartCountdown = state == StageState.NormalWave ? waveStartDelay : 0f;
        _shownWaveCountdown = -1;
        _normalEnemySpec = CreateNormalEnemySpec();
        _bossEnemySpec = CreateBossEnemySpec();
        OnStageStateChanged?.Invoke(_currentStage, _currentState);
        if (_waveStartCountdown > 0f)
            PublishWaveCountdown();
    }

    private async Awaitable RunSpawnLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (_pendingResult == StageResult.None && _currentState == StageState.NormalWave)
            {
                if (_waveStartCountdown <= 0f)
                {
                    waveSpawner.SpawnEnemy(_normalEnemySpec);
                    if (_pendingResult != StageResult.None)
                        continue;

                    _spawnedCount++; // _spawnedCount = totalSpawnsForBoss-2 일때 1초동안 보스 등장 텍스트 출력
                    if (_spawnedCount == totalSpawnsForBoss-2)
                    {
                        SoundManager.Instance.PlaySfx(SfxType.BossWarning);
                        OnBossAppeared.Invoke("Warning!");
                    }
                    if (_spawnedCount >= totalSpawnsForBoss) StartBossFight();
                }
            }
            else if (_pendingResult == StageResult.None && _currentState == StageState.Farming)
            {
                if (waveSpawner.ActiveEnemyCount < farmingMaxEnemies)
                    waveSpawner.SpawnEnemy(_normalEnemySpec);
            }

            float wait = _currentState == StageState.NormalWave && _waveStartCountdown > 0f ? 0.05f : spawnInterval;
            await Awaitable.WaitForSecondsAsync(wait, token);
        }
    }

    private void HandleEnemyCountChanged(int count)
    {        
        if (_currentState == StageState.NormalWave && count > maxEnemyLimit)
            BeginStageResult(StageResult.Fail);
    }

    private void StartBossFight()
    {
        _currentState = StageState.BossFight;
        _bossRemainingTime = bossTimeLimit;
        OnStageStateChanged?.Invoke(_currentStage, _currentState);
        _currentBoss = waveSpawner.SpawnEnemy(_bossEnemySpec);
        _currentBoss.OnDied += HandleBossDied;
    }

     
    private void UpdateWaveCountdown()
    {
        if (_waveStartCountdown <= 0f)
            return;

        _waveStartCountdown -= Time.deltaTime;
        if (_waveStartCountdown < 0f)
            _waveStartCountdown = 0f;

        PublishWaveCountdown();
    }

    private void PublishWaveCountdown()
    {
        int seconds = Mathf.CeilToInt(_waveStartCountdown);
        if (seconds == _shownWaveCountdown)
            return;

        _shownWaveCountdown = seconds;
        OnWaveCountdown?.Invoke(seconds);
    }

    private void UpdateBossTimer()
    {
        if (_currentState == StageState.BossFight)
        {
            _bossRemainingTime -= Time.deltaTime;
            OnBossTimerChanged?.Invoke(_bossRemainingTime);
            if (_bossRemainingTime <= 0f)
                BeginStageResult(StageResult.Fail);
        }
    }

     
    private void BeginStageResult(StageResult result)
    {
        if (_pendingResult != StageResult.None)
            return;

        _pendingResult = result;
        _resultDelay = ResultDelaySeconds;
        _currentState = StageState.Result;
        if (result == StageResult.Fail) // 여기에 실패사운드 넣기
        {
            SoundManager.Instance.PlaySfx(SfxType.StageFail);
            ClearFieldEnemies();
        }            
        OnStageStateChanged?.Invoke(_currentStage, _currentState);
        OnStageNotice?.Invoke(result == StageResult.Clear ? "Stage Clear!" : "Fail..");

        if (result == StageResult.Clear) // 여기에 클리어 사운드 넣기
        {
            SoundManager.Instance.PlaySfx(SfxType.StageClear);
            GameDataManager.Instance?.GrantStageClearDiamond(_currentStage);
        }
            
    }

    private void UpdateStageResult()
    {
        if (_pendingResult == StageResult.None)
            return;

        _resultDelay -= Time.deltaTime;
        if (_resultDelay > 0f)
            return;

        StageResult result = _pendingResult;
        _pendingResult = StageResult.None;
        OnStageNotice?.Invoke(string.Empty);

        if (result == StageResult.Clear)
        {
            StartStage(_currentStage + 1);
            return;
        }

        _currentState = StageState.Farming;
        OnStageStateChanged?.Invoke(_currentStage, _currentState);
    }

     
    private void ClearFieldEnemies()
    {
        if (_currentBoss != null)
        {
            _currentBoss.OnDied -= HandleBossDied;
            _currentBoss = null;
        }

        waveSpawner.ClearAllEnemies();
    }

    private void HandleBossDied(Enemy boss)
    {
        boss.OnDied -= HandleBossDied;
        _currentBoss = null;
        waveSpawner.ClearAllEnemies();
        BeginStageResult(StageResult.Clear);
    }

     
    public void RestartFromFirstStage()
    {
        _pendingResult = StageResult.None;
        _resultDelay = 0f;
        OnStageNotice?.Invoke(string.Empty);
        ClearFieldEnemies();
        StartStage(1);
    }

    public void RetryWaveFromFarming()
    {        
        if (_currentState == StageState.Farming)
        {
            waveSpawner.ClearAllEnemies();
            StartStage(_currentStage);
        }
    }

    private EnemySpawnSpec CreateNormalEnemySpec()
    {
        return GameDataManager.Instance.CreateEnemySpec(_currentStage, false);
    }

    private EnemySpawnSpec CreateBossEnemySpec()
    {
        return GameDataManager.Instance.CreateEnemySpec(_currentStage, true);
    }
}