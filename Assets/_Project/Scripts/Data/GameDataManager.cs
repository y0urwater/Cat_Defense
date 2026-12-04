using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Linq;

[Serializable]
public class EnemyDataDto
{
    public string enemyId;
    public float baseHp;
    public float moveSpeed;
    public double baseGoldReward;
    public bool isBoss;
}

[Serializable]
public class EnemyDataRoot
{
    public List<EnemyDataDto> enemies;
}

public enum TowerGrade
{
    D,
    C,
    B,
    A,
    S
}

public enum TowerAttackType
{
    Single,
    Rapid,
    Cannon,
    Sniper,
    Thief,
    Executioner
}

[Serializable]
public class TowerDataDto
{
    public int towerId;
    public TowerGrade grade;
    public TowerAttackType attackType;
    public float baseDamage;
    public float attackInterval;
    public float attackRange;
    public TowerSpecialType specialType;
    public float specialValue;
    public string description;
}

[Serializable]
public class TowerDataRoot
{
    public List<TowerDataDto> towers;
}

[Serializable]
public class StageRuleDto
{
    public int minStage;
    public int maxStage;
    public string normalEnemyId;
    public string bossEnemyId;
}

[Serializable]
public class StageScalingDto
{
    public float hpMultiplierPerStage;
    public float goldMultiplierPerStage;
}

[Serializable]
public class StageDataRoot
{
    public List<StageRuleDto> stageRules;
    public StageScalingDto defaultScaling;
}

[Serializable]
public struct EnemyVisualEntry
{
    public string enemyId;
    public Sprite sprite;
}

[Serializable]
public struct TowerVisualEntry
{
    public TowerGrade grade;
    public int towerId;
    public Sprite sprite;
}

[Serializable]
public struct ProjectileVisualEntry
{
    public TowerAttackType attackType;
    public Sprite sprite;
}

[Serializable]
public class ProjectileDataDto
{
    public TowerAttackType attackType;
    public float speed;
    public string colorHex;
}

[Serializable]
public class ProjectileDataRoot
{
    public List<ProjectileDataDto> projectiles;
}

[DefaultExecutionOrder(-100)]
public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance { get; private set; }

    private const string PlayerSaveFileName = "playerSave.json";

    private static readonly JsonSerializerSettings PlayerSaveSettings = new JsonSerializerSettings
    {
        Formatting = Formatting.Indented,
        Converters = { new StringEnumConverter() }
    };

    [Header("Enemy Visual Mapping")]
    [SerializeField] private List<EnemyVisualEntry> enemyVisuals = new();

    [Header("Tower Visual Mapping")]
    [SerializeField] private List<TowerVisualEntry> towerVisuals = new();

    [Header("Projectile Visual Mapping")]
    [SerializeField] private List<ProjectileVisualEntry> projectileVisuals = new();

    [SerializeField] private Sprite fallbackSprite;

    private readonly Dictionary<string, EnemyDataDto> _enemyMap = new();
    private readonly Dictionary<TowerGrade, List<TowerDataDto>> _towersByGrade = new();
    private readonly Dictionary<string, Sprite> _enemyVisualMap = new();
    private readonly Dictionary<TowerGrade, Dictionary<int, Sprite>> _towerVisualMap = new();
    private readonly Dictionary<TowerAttackType, Sprite> _projectileVisualMap = new();
    private readonly Dictionary<TowerAttackType, ProjectileDataDto> _projectileMap = new();
    private StageDataRoot _stageData;
    private PlayerSaveData _playerSave;
    private bool _hasLoadedSave;
    private bool _readyToSave;
    private bool _loading;
    private int _loadStep;
    private const int LoadStepCount = 9;

     
    public bool HasLoadedSave => _hasLoadedSave;

     
    public event Action<float> OnLoadProgress;

     
    public float LoadProgress { get; private set; }

     
    public event Action OnGameReady;

     
    public bool IsGameReady { get; private set; }

     
    public int LastOfflineGold { get; private set; }

     
    public event Action<int> OnOfflineGoldGranted;

     
    private static string PlayerSavePath => Path.Combine(Application.persistentDataPath, PlayerSaveFileName);

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        _loading = true;
    }

     
    private void Update()
    {
        if (!_loading || Instance != this)
            return;

        RunLoadStep(_loadStep);
        _loadStep++;
        LoadProgress = _loadStep / (float)LoadStepCount;
        OnLoadProgress?.Invoke(LoadProgress);
        if (_loadStep < LoadStepCount)
            return;

        _loading = false;
        _readyToSave = true;
        IsGameReady = true;
        OnGameReady?.Invoke();
    }

     
    private void RunLoadStep(int step)
    {
        switch (step)
        {
            case 0:
                BuildVisualMap();
                break;
            case 1:
                LoadEnemyData();
                break;
            case 2:
                LoadTowerData();
                break;
            case 3:
                LoadProjectileData();
                break;
            case 4:
                LoadStageData();
                break;
            case 5:
                LoadPlayerSave();
                break;
            case 6:
                ApplySavedProgress();
                break;
            case 7:
                TowerSlotManager.Instance?.LoadSlotsFromSave();
                break;
            case 8:
                StageManager.Instance?.BeginSavedSession();
                break;
        }
    }

     
    private void ApplySavedProgress()
    {
        if (_playerSave == null)
            return;

        if (CurrencyManager.Instance != null && _playerSave.currency != null)
        {
            CurrencyManager.Instance.ApplySavedAmounts(
                _playerSave.currency.gold,
                _playerSave.currency.diamond,
                _playerSave.currency.rebootPoint);
        }

        if (PlayerStatManager.Instance != null)
            PlayerStatManager.Instance.ApplySavedLevels(_playerSave.upgrades);

        GrantOfflineGold();
    }

     
     
     
     
    private void GrantOfflineGold()
    {
        if (!_hasLoadedSave || _playerSave == null || _playerSave.lastQuitUtcTicks <= 0 || CurrencyManager.Instance == null)
            return;

        DateTime quitTime;
        try
        {
            quitTime = new DateTime(_playerSave.lastQuitUtcTicks, DateTimeKind.Utc);
        }
        catch (ArgumentException)
        {
            return;
        }

        const int maxOfflineMinutes = 8 * 60;
        int wholeMinutes = (int)Math.Floor((DateTime.UtcNow - quitTime).TotalMinutes);
        if (wholeMinutes <= 0)
            return;

        int paidMinutes = Math.Min(wholeMinutes, maxOfflineMinutes);
        int stage = Mathf.Max(1, _playerSave.currentStage);
        int goldPerMinute = 300 + (stage - 1) * 150;
        long total = (long)paidMinutes * goldPerMinute;
        int grant = total > int.MaxValue ? int.MaxValue : (int)total;
        CurrencyManager.Instance.AddOfflineGold(grant);
        LastOfflineGold = grant;
        _playerSave.lastQuitUtcTicks = wholeMinutes > maxOfflineMinutes
            ? DateTime.UtcNow.Ticks
            : quitTime.AddMinutes(paidMinutes).Ticks;
        OnOfflineGoldGranted?.Invoke(grant);
    }

     
    private void OnApplicationPause(bool paused)
    {
        if (Instance != this || !_readyToSave)
            return;

        if (!paused)
            GrantOfflineGold();

        SavePlayerData();
    }

     
    private void OnApplicationQuit()
    {
        if (Instance == this)
            SavePlayerData();
    }

    private void BuildVisualMap()
    {
         
        foreach (var entry in enemyVisuals)
            _enemyVisualMap[entry.enemyId] = entry.sprite;

        foreach (TowerVisualEntry entry in towerVisuals)
        {
            if (!_towerVisualMap.TryGetValue(entry.grade, out Dictionary<int, Sprite> gradeSprites))
            {
                gradeSprites = new Dictionary<int, Sprite>();
                _towerVisualMap[entry.grade] = gradeSprites;
            }

            gradeSprites[entry.towerId] = entry.sprite;
        }

        foreach (ProjectileVisualEntry entry in projectileVisuals)
            _projectileVisualMap[entry.attackType] = entry.sprite;
    }

    private void LoadEnemyData()
    {
         
         
        var enemyData = Resources.Load<TextAsset>("Data/Jsons/enemy");
        var enemyDataRoot = JsonConvert.DeserializeObject<EnemyDataRoot>(enemyData.text);
        foreach (var dto in enemyDataRoot.enemies)
        {
            _enemyMap[dto.enemyId] = dto;
        }
    }

    private void LoadTowerData()
    {
        var towerData = Resources.Load<TextAsset>("Data/Jsons/tower");
        var towerDataRoot = JsonConvert.DeserializeObject<TowerDataRoot>(towerData.text);
        foreach (var dto in towerDataRoot.towers)
        {
            if (!_towersByGrade.TryGetValue(dto.grade, out List<TowerDataDto> gradeTowers))
            {
                gradeTowers = new List<TowerDataDto>();
                _towersByGrade[dto.grade] = gradeTowers;
            }

            int insertIndex = gradeTowers.FindIndex(tower => tower.towerId > dto.towerId);
            if (insertIndex < 0)
                gradeTowers.Add(dto);
            else
                gradeTowers.Insert(insertIndex, dto);
        }
    }

    private void LoadProjectileData()
    {
        var projectileData = Resources.Load<TextAsset>("Data/Jsons/projectile");
        var projectileDataRoot = JsonConvert.DeserializeObject<ProjectileDataRoot>(projectileData.text);
        foreach (var dto in projectileDataRoot.projectiles)
            _projectileMap[dto.attackType] = dto;
    }

    private void LoadStageData()
    {
         
        var stageData = Resources.Load<TextAsset>("Data/Jsons/stage");
        _stageData = JsonConvert.DeserializeObject<StageDataRoot>(stageData.text);
    }

     
    public bool TryGetPlayerSave(out PlayerSaveData save)
    {
        save = _playerSave;
        return save != null;
    }

     
    public void SavePlayerData()
    {
        if (!_readyToSave)
            return;

        PlayerSaveData save = CapturePlayerSave();
        if (_playerSave != null)
            save.highestReachedStage = _playerSave.highestReachedStage;
        _playerSave = save;

        try
        {
            File.WriteAllText(PlayerSavePath, JsonConvert.SerializeObject(save, PlayerSaveSettings));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"플레이어 데이터를 저장하지 못했습니다. {exception.Message}");
        }
    }

     
    private void LoadPlayerSave()
    {
        if (!File.Exists(PlayerSavePath))
        {
            _hasLoadedSave = false;
            _playerSave = CreateInitialPlayerSave();
            return;
        }

        try
        {
            string json = File.ReadAllText(PlayerSavePath);
            PlayerSaveData save = JsonConvert.DeserializeObject<PlayerSaveData>(json, PlayerSaveSettings);
            if (save == null)
            {
                _hasLoadedSave = false;
                _playerSave = CreateInitialPlayerSave();
                return;
            }

            if (save.currency == null)
                save.currency = new PlayerCurrencySave();
            if (save.upgrades == null)
                save.upgrades = new PlayerUpgradeSave();
            if (save.inventorySlots == null)
                save.inventorySlots = Array.Empty<SavedTowerSlot>();
            if (save.battleFieldSlots == null)
                save.battleFieldSlots = Array.Empty<SavedTowerSlot>();

            int alreadyCleared = Mathf.Max(0, save.currentStage - 1);
            if (save.highestReachedStage < alreadyCleared)
                save.highestReachedStage = alreadyCleared;

            _hasLoadedSave = true;
            _playerSave = save;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"플레이어 저장 데이터를 읽지 못했습니다. 초기 데이터로 시작합니다. {exception.Message}");
            _hasLoadedSave = false;
            _playerSave = CreateInitialPlayerSave();
        }
    }

     
    private static PlayerSaveData CreateInitialPlayerSave()
    {
        return new PlayerSaveData();
    }

     
    public void GrantStageClearDiamond(int clearedStage)
    {
        if (_playerSave == null || clearedStage <= _playerSave.highestReachedStage)
            return;

        _playerSave.highestReachedStage = clearedStage;
        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.AddDiamond(40);
    }

     
    private static PlayerSaveData CapturePlayerSave()
    {
        PlayerSaveData save = new PlayerSaveData();

        if (CurrencyManager.Instance != null)
        {
            save.currency.gold = CurrencyManager.Instance.Gold;
            save.currency.diamond = CurrencyManager.Instance.Diamond;
            save.currency.rebootPoint = CurrencyManager.Instance.RebootPoint;
        }

        if (PlayerStatManager.Instance != null)
        {
            save.upgrades.attackPowerLevel = PlayerStatManager.Instance.AttackPowerLevel;
            save.upgrades.attackSpeedLevel = PlayerStatManager.Instance.AttackSpeedLevel;
            save.upgrades.criticalDamageLevel = PlayerStatManager.Instance.CriticalDamageLevel;
            save.upgrades.goldIncomeLevel = PlayerStatManager.Instance.GoldIncomeLevel;
            save.upgrades.permanentAttackPowerLevel = PlayerStatManager.Instance.PermanentAttackLevel;
            save.upgrades.permanentAttackSpeedLevel = PlayerStatManager.Instance.PermanentAttackSpeedLevel;
            save.upgrades.permanentGoldIncomeLevel = PlayerStatManager.Instance.PermanentGoldIncomeLevel;
            save.upgrades.permanentCriticalLevel = PlayerStatManager.Instance.PermanentCriticalLevel;
        }

        if (StageManager.Instance != null)
            save.currentStage = Mathf.Max(1, StageManager.Instance.CurrentStage);

        save.lastQuitUtcTicks = DateTime.UtcNow.Ticks;

        if (TowerSlotManager.Instance != null)
        {
            save.inventorySlots = TowerSlotManager.Instance.CaptureInventorySave();
            save.battleFieldSlots = TowerSlotManager.Instance.CaptureBattleFieldSave();
        }

        return save;
    }

    public EnemySpawnSpec CreateEnemySpec(int stage, bool isBoss)
    {
         
         
         
         
         
         
        int cycleLength = _stageData.stageRules[^1].maxStage;
        int ruleStage = stage;
        if (stage > cycleLength)
        {
            ruleStage = stage % cycleLength;
            if (ruleStage == 0)
                ruleStage = cycleLength;
        }

        var stageRule = _stageData.stageRules.FirstOrDefault(rule => ruleStage >= rule.minStage && ruleStage <= rule.maxStage);
        var enemyId = isBoss ? stageRule.bossEnemyId : stageRule.normalEnemyId;
        var enemyData = _enemyMap[enemyId];
        var hpScale = Mathf.Pow(_stageData.defaultScaling.hpMultiplierPerStage, stage - 1);
        var goldScale = Mathf.Pow(_stageData.defaultScaling.goldMultiplierPerStage, stage - 1);
        var tempSprite = _enemyVisualMap.TryGetValue(enemyId, out var sprite) ? sprite : fallbackSprite;
        return new EnemySpawnSpec
        {
            MaxHp = enemyData.baseHp * hpScale,
            MoveSpeed = enemyData.moveSpeed,
            GoldReward = enemyData.baseGoldReward * goldScale,
            IsBoss = enemyData.isBoss,
            Appearance = tempSprite,
        };
    }

     
     
     
     
    public bool TryGetTowerData(TowerGrade grade, int towerId, out TowerDataDto towerData)
    {
        towerData = null;
        if (!_towersByGrade.TryGetValue(grade, out List<TowerDataDto> gradeTowers))
            return false;

        for (int i = 0; i < gradeTowers.Count; i++)
        {
            if (gradeTowers[i].towerId != towerId)
                continue;

            towerData = gradeTowers[i];
            return true;
        }

        return false;
    }

     
    public bool TryGetRandomTower(TowerGrade grade, out TowerDataDto towerData)
    {
        towerData = null;
        if (!_towersByGrade.TryGetValue(grade, out List<TowerDataDto> gradeTowers) || gradeTowers.Count == 0)
            return false;

        int index = UnityEngine.Random.Range(0, gradeTowers.Count);
        towerData = gradeTowers[index];
        return true;
    }

     
    public Sprite GetTowerSprite(TowerGrade grade, int towerId)
    {
        if (_towerVisualMap.TryGetValue(grade, out Dictionary<int, Sprite> gradeSprites)
            && gradeSprites.TryGetValue(towerId, out Sprite sprite)
            && sprite != null)
            return sprite;

        return fallbackSprite;
    }

     
    public Sprite GetProjectileSprite(TowerAttackType attackType)
    {
        if (_projectileVisualMap.TryGetValue(attackType, out Sprite sprite) && sprite != null)
            return sprite;

        return fallbackSprite;
    }

    public bool TryCreateBaseProjectileSpec(TowerDataDto towerData, out ProjectileSpec baseSpec)
    {
        baseSpec = default;
        if (!_projectileMap.TryGetValue(towerData.attackType, out ProjectileDataDto projDto))
            return false;

        ColorUtility.TryParseHtmlString(projDto.colorHex, out Color parsedColor);

        baseSpec = new ProjectileSpec
        {
            Speed = projDto.speed,
            SpecialType = towerData.specialType,
            SpecialValue = towerData.specialValue,
            Color = parsedColor,
            Sprite = GetProjectileSprite(towerData.attackType),
        };
        return true;
    }
}