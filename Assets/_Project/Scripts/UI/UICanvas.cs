using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

 
 
 
public class UICanvas : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text txtGold;
    [SerializeField] private TMP_Text txtDiamond;
    [SerializeField] private TMP_Text txtRebootPoint;
    [SerializeField] private TMP_Text txtStage;
    [SerializeField] private TMP_Text txtEnemyCount;
    [SerializeField] private TMP_Text txtBossTime;
    [SerializeField] private TMP_Text txtStageNotice;
    [SerializeField] private TMP_Text txtSystemNotice;

    [Header("Panel")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private GameObject rebootPanel;
    [SerializeField] private GameObject loadingScreen;
    [SerializeField] private Image loadingBarFill;

    [Header("Idle")]
    [SerializeField] private GameObject idlePopup;
    [SerializeField] private TMP_Text idleDetailText;
    [SerializeField] private Button btnIdleClose;

    [Header("Button")]
    [SerializeField] private Button btnInventory;
    [SerializeField] private Button btnInventoryClose;
    [SerializeField] private Button btnReboot;
    [SerializeField] private Button btnRebootPopUp;
    [SerializeField] private Button btnRebootClose;
    [SerializeField] private Button btnStageChallenge;

    [Header("Upgrade")]
    [SerializeField] private Button btnAttackPowerUpgrade;
    [SerializeField] private Button btnAttackSpeedUpgrade;
    [SerializeField] private Button btnGoldGainUpgrade;
    [SerializeField] private Button btnCriticalDamageUpgrade;

    [Header("RebootUpgrade")]
    [SerializeField] private Button btnRebootAttackPowerUpgrade;
    [SerializeField] private Button btnRebootAttackSpeedUpgrade;
    [SerializeField] private Button btnRebootGoldGainUpgrade;
    [SerializeField] private Button btnRebootCriticalUpgrade;

    [Header("ButtonText")]
    [SerializeField] private TMP_Text btnRebootText;
    [SerializeField] private TMP_Text btnAttackPowerUpgradeText;
    [SerializeField] private TMP_Text btnAttackSpeedUpgradeText;
    [SerializeField] private TMP_Text btnGoldGainUpgradeText;
    [SerializeField] private TMP_Text btnCriticalDamageUpgradeText;
    [SerializeField] private TMP_Text txtAttackPowerCost;
    [SerializeField] private TMP_Text txtAttackPowerChange;
    [SerializeField] private TMP_Text txtAttackSpeedCost;
    [SerializeField] private TMP_Text txtAttackSpeedChange;
    [SerializeField] private TMP_Text txtGoldGainCost;
    [SerializeField] private TMP_Text txtGoldGainChange;
    [SerializeField] private TMP_Text txtCriticalDamageCost;
    [SerializeField] private TMP_Text txtCriticalDamageChange;

    [Header("RebootUpgradeText")]
    [SerializeField] private TMP_Text txtRebootAttackPowerCost;
    [SerializeField] private TMP_Text txtRebootAttackPowerChange;
    [SerializeField] private TMP_Text txtRebootAttackSpeedCost;
    [SerializeField] private TMP_Text txtRebootAttackSpeedChange;
    [SerializeField] private TMP_Text txtRebootGoldGainCost;
    [SerializeField] private TMP_Text txtRebootGoldGainChange;
    [SerializeField] private TMP_Text txtRebootCriticalCost;
    [SerializeField] private TMP_Text txtRebootCriticalChange;

    private const float LoadingFadeSeconds = 0.2f;
    private const float NoticeSeconds = 2f;
    private const int RebootUnlockStage = 5;

    private static UICanvas _instance;

    private WaveSpawner _waveSpawner;
    private bool _isFadingLoadingScreen;
    private int _pendingIdleGold;
    private float _stageNoticeRemaining;
    private float _systemNoticeRemaining;

    private void Awake()
    {
        _instance = this;
    }

     
    private void Start()
    {
        _waveSpawner = FindAnyObjectByType<WaveSpawner>();

        AddButton(btnInventory, ToggleInventory);
        AddButton(btnInventoryClose, CloseInventory);
        AddButton(btnRebootPopUp, ToggleRebootPanel);
        AddButton(btnRebootClose, CloseRebootPanel);
        AddButton(btnReboot, Reboot);
        AddButton(btnStageChallenge, StartStageChallenge);
        AddButton(btnAttackPowerUpgrade, UpgradeAttackPower);
        AddButton(btnAttackSpeedUpgrade, UpgradeAttackSpeed);
        AddButton(btnGoldGainUpgrade, UpgradeGoldIncome);
        AddButton(btnCriticalDamageUpgrade, UpgradeCritical);
        AddButton(btnRebootAttackPowerUpgrade, UpgradePermanentAttackPower);
        AddButton(btnRebootAttackSpeedUpgrade, UpgradePermanentAttackSpeed);
        AddButton(btnRebootGoldGainUpgrade, UpgradePermanentGoldIncome);
        AddButton(btnRebootCriticalUpgrade, UpgradePermanentCritical);
        AddButton(btnIdleClose, CloseIdlePopup);

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnGoldChanged += RefreshGold;
            CurrencyManager.Instance.OnDiamondChanged += RefreshDiamond;
            CurrencyManager.Instance.OnRebootPointChanged += RefreshRebootPoint;
        }

        if (PlayerStatManager.Instance != null)
            PlayerStatManager.Instance.OnStatsChanged += RefreshUpgradeButtons;

        if (StageManager.Instance != null)
        {
            StageManager.Instance.OnStageStateChanged += RefreshStage;
            StageManager.Instance.OnBossTimerChanged += RefreshBossTime;
            StageManager.Instance.OnWaveCountdown += RefreshWaveCountdown;
            StageManager.Instance.OnStageNotice += ShowStageNotice;
        }

        if (_waveSpawner != null)
            _waveSpawner.OnEnemyCountChanged += RefreshEnemyCount;

        if (loadingScreen != null)
            loadingScreen.transform.SetAsLastSibling();

        if (loadingBarFill != null)
            loadingBarFill.fillAmount = 0f;

        if (idlePopup != null)
            idlePopup.SetActive(false);

        PrepareNotice(txtStageNotice);
        PrepareNotice(txtSystemNotice);

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.OnLoadProgress += SetLoadingProgress;
            GameDataManager.Instance.OnGameReady += HideLoadingScreen;
            GameDataManager.Instance.OnOfflineGoldGranted += ReceiveOfflineGold;
            SetLoadingProgress(GameDataManager.Instance.LoadProgress);
            if (GameDataManager.Instance.LastOfflineGold > 0)
                ReceiveOfflineGold(GameDataManager.Instance.LastOfflineGold);
            if (GameDataManager.Instance.IsGameReady)
                HideLoadingScreen();
        }
        else
        {
            HideLoadingScreen();
        }

        RefreshGold();
        RefreshDiamond();
        RefreshRebootPoint();
        RefreshUpgradeButtons();
        RefreshStageFromManager();
        RefreshEnemyCount(_waveSpawner != null ? _waveSpawner.ActiveEnemyCount : 0);
        RefreshBossTime(StageManager.Instance != null ? StageManager.Instance.BossRemainingTime : 0f);
    }

     
    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;

        RemoveButton(btnInventory, ToggleInventory);
        RemoveButton(btnInventoryClose, CloseInventory);
        RemoveButton(btnRebootPopUp, ToggleRebootPanel);
        RemoveButton(btnRebootClose, CloseRebootPanel);
        RemoveButton(btnReboot, Reboot);
        RemoveButton(btnStageChallenge, StartStageChallenge);
        RemoveButton(btnAttackPowerUpgrade, UpgradeAttackPower);
        RemoveButton(btnAttackSpeedUpgrade, UpgradeAttackSpeed);
        RemoveButton(btnGoldGainUpgrade, UpgradeGoldIncome);
        RemoveButton(btnCriticalDamageUpgrade, UpgradeCritical);
        RemoveButton(btnRebootAttackPowerUpgrade, UpgradePermanentAttackPower);
        RemoveButton(btnRebootAttackSpeedUpgrade, UpgradePermanentAttackSpeed);
        RemoveButton(btnRebootGoldGainUpgrade, UpgradePermanentGoldIncome);
        RemoveButton(btnRebootCriticalUpgrade, UpgradePermanentCritical);
        RemoveButton(btnIdleClose, CloseIdlePopup);

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnGoldChanged -= RefreshGold;
            CurrencyManager.Instance.OnDiamondChanged -= RefreshDiamond;
            CurrencyManager.Instance.OnRebootPointChanged -= RefreshRebootPoint;
        }

        if (PlayerStatManager.Instance != null)
            PlayerStatManager.Instance.OnStatsChanged -= RefreshUpgradeButtons;

        if (StageManager.Instance != null)
        {
            StageManager.Instance.OnStageStateChanged -= RefreshStage;
            StageManager.Instance.OnBossTimerChanged -= RefreshBossTime;
            StageManager.Instance.OnWaveCountdown -= RefreshWaveCountdown;
            StageManager.Instance.OnStageNotice -= ShowStageNotice;
        }

        if (_waveSpawner != null)
            _waveSpawner.OnEnemyCountChanged -= RefreshEnemyCount;

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.OnLoadProgress -= SetLoadingProgress;
            GameDataManager.Instance.OnGameReady -= HideLoadingScreen;
            GameDataManager.Instance.OnOfflineGoldGranted -= ReceiveOfflineGold;
        }
    }

     
    private void SetLoadingProgress(float progress)
    {
        if (loadingBarFill == null)
            return;

        loadingBarFill.fillAmount = Mathf.Clamp01(progress);
    }

     
    private async void HideLoadingScreen()
    {
        if (loadingScreen == null)
        {
            SoundManager.Instance?.PlayBackgroundMusic();
            return;
        }

        if (_isFadingLoadingScreen)
            return;

        _isFadingLoadingScreen = true;
        if (!loadingScreen.activeInHierarchy)
        {
            ShowPendingIdlePopup();
            SoundManager.Instance?.PlayBackgroundMusic();
            return;
        }

        if (loadingBarFill != null)
            loadingBarFill.fillAmount = 1f;
        CanvasGroup group = loadingScreen.GetComponent<CanvasGroup>();
        if (group == null)
            group = loadingScreen.AddComponent<CanvasGroup>();

        group.alpha = 1f;
        group.blocksRaycasts = true;

        float elapsed = 0f;
        while (elapsed < LoadingFadeSeconds)
        {
            await Awaitable.NextFrameAsync();
            if (this == null || loadingScreen == null)
                return;

            elapsed += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(elapsed / LoadingFadeSeconds);
        }

        group.alpha = 0f;
        group.blocksRaycasts = false;
        loadingScreen.SetActive(false);
        ShowPendingIdlePopup();
        SoundManager.Instance?.PlayBackgroundMusic();
    }

     
    private void ReceiveOfflineGold(int gold)
    {
        if (gold <= 0)
            return;

        _pendingIdleGold = gold;
        if (loadingScreen != null && loadingScreen.activeSelf)
            return;

        ShowPendingIdlePopup();
    }

     
    private void ShowPendingIdlePopup()
    {
        if (_pendingIdleGold <= 0 || idlePopup == null)
            return;

        SetText(idleDetailText, $"{_pendingIdleGold} 골드를 획득하였습니다.");
        _pendingIdleGold = 0;
        idlePopup.SetActive(true);
        idlePopup.transform.SetAsLastSibling();
    }

     
    private void CloseIdlePopup()
    {
        if (idlePopup != null)
            idlePopup.SetActive(false);
    }

     
    private void ToggleInventory()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
    }

     
    private void CloseInventory()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
    }

     
    private void StartStageChallenge()
    {
        StageManager.Instance?.RetryWaveFromFarming();
    }

     
    private void ToggleRebootPanel()
    {
        if (rebootPanel != null)
            rebootPanel.SetActive(!rebootPanel.activeSelf);
    }

     
    private void CloseRebootPanel()
    {
        if (rebootPanel != null)
            rebootPanel.SetActive(false);
    }

     
    private void Reboot()
    {
        if (!CanReboot())
        {
            ShowNotice("리부트는 5스테이지 이후부터 가능합니다");
            return;
        }

        if (PlayerStatManager.Instance == null || CurrencyManager.Instance == null)
            return;

        int stage = StageManager.Instance != null ? StageManager.Instance.CurrentStage : 0;
        PlayerStatManager.Instance.ResetForReboot();
        CurrencyManager.Instance.ResetForReboot(stage * 10);
        StageManager.Instance?.RestartFromFirstStage();
        RefreshUpgradeButtons();
    }

    private void UpgradeAttackPower()
    {
        TryUpgrade(stats => stats.TryUpgradeAttackPower());
    }

    private void UpgradeAttackSpeed()
    {
        TryUpgrade(stats => stats.TryUpgradeAttackSpeed());
    }

    private void UpgradeGoldIncome()
    {
        TryUpgrade(stats => stats.TryUpgradeGoldIncome());
    }

    private void UpgradeCritical()
    {
        TryUpgrade(stats => stats.TryUpgradeCritical());
    }

    private void UpgradePermanentAttackPower()
    {
        TryUpgrade(stats => stats.TryUpgradePermanentAttack());
    }

    private void UpgradePermanentAttackSpeed()
    {
        TryUpgrade(stats => stats.TryUpgradePermanentAttackSpeed());
    }

    private void UpgradePermanentGoldIncome()
    {
        TryUpgrade(stats => stats.TryUpgradePermanentGoldIncome());
    }

    private void UpgradePermanentCritical()
    {
        TryUpgrade(stats => stats.TryUpgradePermanentCritical());
    }

     
    private void TryUpgrade(System.Func<PlayerStatManager, bool> upgrade)
    {
        PlayerStatManager stats = PlayerStatManager.Instance;
        if (stats == null || upgrade(stats))
            return;

        ShowNotice("재화가 부족합니다");
    }

    private void RefreshGold()
    {
        SetText(txtGold, CurrencyManager.Instance != null ? CurrencyManager.Instance.Gold.ToString() : "0");
    }

    private void RefreshDiamond()
    {
        SetText(txtDiamond, CurrencyManager.Instance != null ? CurrencyManager.Instance.Diamond.ToString() : "0");
    }

    private void RefreshRebootPoint()
    {
        SetText(txtRebootPoint, CurrencyManager.Instance != null ? CurrencyManager.Instance.RebootPoint.ToString() : "0");
        RefreshUpgradeButtons();
    }

    private void RefreshStage(int stage, StageState state)
    {
        SetText(txtStage, $"Stage {stage}");
        SetText(btnRebootText, $"{RebootReward(stage)} 획득");
        ApplyBattleHud(state);
    }

     
    public static void ShowNotice(string message)
    {
        _instance?.ShowSystemNotice(message);
    }

    private void Update()
    {
        TickNotice(ref _stageNoticeRemaining, ShowStageNotice);
        TickNotice(ref _systemNoticeRemaining, ShowSystemNotice);
    }

     
    private void ShowStageNotice(string message)
    {
        ShowTimedNotice(txtStageNotice, ref _stageNoticeRemaining, message);
    }

     
    private void ShowSystemNotice(string message)
    {
        ShowTimedNotice(txtSystemNotice, ref _systemNoticeRemaining, message);
    }

    private void TickNotice(ref float remaining, Action<string> hide)
    {
        if (remaining <= 0f)
            return;

        remaining -= Time.unscaledDeltaTime;
        if (remaining <= 0f)
            hide(string.Empty);
    }

     
    private static void ShowTimedNotice(TMP_Text notice, ref float remaining, string message)
    {
        if (notice == null)
            return;

        bool show = !string.IsNullOrEmpty(message);
        notice.gameObject.SetActive(show);
        if (!show)
        {
            remaining = 0f;
            return;
        }

        notice.text = message;
        remaining = NoticeSeconds;
    }

     
    private static void PrepareNotice(TMP_Text notice)
    {
        if (notice == null)
            return;

        notice.enableAutoSizing = true;
        notice.fontSizeMin = 10f;
        notice.fontSizeMax = notice.fontSizeMax > 0f ? notice.fontSizeMax : 72f;
        notice.textWrappingMode = TextWrappingModes.NoWrap;
        notice.gameObject.SetActive(false);
    }

     
    private static int RebootReward(int stage)
    {
        return CanReboot() ? stage * 10 : 0;
    }

     
    private static bool CanReboot()
    {
        return StageManager.Instance != null && StageManager.Instance.CurrentStage > RebootUnlockStage;
    }

     
    private void ApplyBattleHud(StageState state)
    {
        bool showEnemyCount = state == StageState.NormalWave;
        bool showBossTime = state == StageState.BossFight;
        SetActive(txtEnemyCount, showEnemyCount);
        SetActive(txtBossTime, showBossTime);
        SetActive(btnStageChallenge, state == StageState.Farming);

        if (showEnemyCount && (StageManager.Instance == null || !StageManager.Instance.IsWaveCountingDown))
            SetText(txtEnemyCount, EnemyCountText(_waveSpawner != null ? _waveSpawner.ActiveEnemyCount : 0));

        if (showBossTime && StageManager.Instance != null)
            SetText(txtBossTime, Mathf.CeilToInt(Mathf.Max(0f, StageManager.Instance.BossRemainingTime)).ToString());
    }

    private void RefreshStageFromManager()
    {
        if (StageManager.Instance == null)
        {
            RefreshStage(1, StageState.NormalWave);
            return;
        }

        RefreshStage(StageManager.Instance.CurrentStage, StageManager.Instance.CurrentState);
    }

    private void RefreshEnemyCount(int count)
    {
        if (StageManager.Instance != null && (StageManager.Instance.CurrentState != StageState.NormalWave || StageManager.Instance.IsWaveCountingDown))
            return;

        SetText(txtEnemyCount, EnemyCountText(count));
    }

     
    private static string EnemyCountText(int count)
    {
        int maxCount = StageManager.Instance != null ? StageManager.Instance.MaxEnemyCount : 0;
        return $"{count} / {maxCount}";
    }

     
    private void RefreshWaveCountdown(int seconds)
    {
        if (seconds > 0)
        {
            SetText(txtEnemyCount, seconds.ToString());
            return;
        }

        RefreshEnemyCount(_waveSpawner != null ? _waveSpawner.ActiveEnemyCount : 0);
    }

    private void RefreshBossTime(float remainingTime)
    {
        if (StageManager.Instance == null || StageManager.Instance.CurrentState != StageState.BossFight)
            return;

        SetText(txtBossTime, Mathf.CeilToInt(Mathf.Max(0f, remainingTime)).ToString());
    }

     
    private void RefreshUpgradeButtons()
    {
        PlayerStatManager stats = PlayerStatManager.Instance;
        if (stats == null)
            return;

        SetGoldUpgrade(
            btnAttackPowerUpgradeText, txtAttackPowerCost, txtAttackPowerChange,
            stats.GetAttackUpgradeCost(),
            $"{FormatValue(stats.TotalBaseAttackPower)} > {FormatValue(stats.NextBaseAttackPower)}");
        SetGoldUpgrade(
            btnAttackSpeedUpgradeText, txtAttackSpeedCost, txtAttackSpeedChange,
            stats.GetAttackSpeedUpgradeCost(),
            PercentStep((stats.AttackSpeedLevel - 1) * 25, stats.AttackSpeedLevel * 25));
        SetGoldUpgrade(
            btnGoldGainUpgradeText, txtGoldGainCost, txtGoldGainChange,
            stats.GetGoldIncomeUpgradeCost(),
            PercentStep((stats.GoldIncomeLevel - 1) * 100, stats.GoldIncomeLevel * 100));
        SetGoldUpgrade(
            btnCriticalDamageUpgradeText, txtCriticalDamageCost, txtCriticalDamageChange,
            stats.GetCriticalUpgradeCost(),
            PercentStep(1500 + (stats.CriticalDamageLevel - 1) * 20, 1500 + stats.CriticalDamageLevel * 20));
        SetText(txtRebootAttackPowerCost, stats.GetPermanentAttackCost().ToString());
        SetText(txtRebootAttackPowerChange, $"{FormatValue(stats.TotalBaseAttackPower)} > {FormatValue(stats.NextPermanentBaseAttackPower)}");
        SetText(txtRebootAttackSpeedCost, stats.GetPermanentAttackSpeedCost().ToString());
        SetText(txtRebootAttackSpeedChange, PercentStep(stats.PermanentAttackSpeedLevel * 30, (stats.PermanentAttackSpeedLevel + 1) * 30));
        SetText(txtRebootGoldGainCost, stats.GetPermanentGoldIncomeCost().ToString());
        SetText(txtRebootGoldGainChange, PercentStep(stats.PermanentGoldIncomeLevel * 150, (stats.PermanentGoldIncomeLevel + 1) * 150));
        SetText(txtRebootCriticalCost, stats.GetPermanentCriticalCost().ToString());
        SetText(txtRebootCriticalChange, PercentStep(50 + stats.PermanentCriticalLevel * 5, 50 + (stats.PermanentCriticalLevel + 1) * 5));
    }

     
    private static void SetGoldUpgrade(TMP_Text label, TMP_Text costText, TMP_Text changeText, int cost, string change)
    {
        SetText(costText, cost.ToString() + "G");
        if (changeText != null)
        {
            SetText(changeText, change);
            return;
        }

        SetText(label, costText != null ? change : $"{change}\n{cost} 골드");
    }

     
    private static string PercentStep(int currentTenths, int nextTenths)
    {
        return $"{FormatPercent(currentTenths)} > {FormatPercent(nextTenths)}";
    }

    private static string FormatValue(float value)
    {
        float rounded = Mathf.Round(value * 10f) / 10f;
        return Mathf.Approximately(rounded % 1f, 0f) ? rounded.ToString("0") : rounded.ToString("0.0");
    }

    private static string FormatPercent(int tenths)
    {
        int whole = tenths / 10;
        int fraction = tenths % 10;
        return fraction == 0 ? $"{whole}%" : $"{whole}.{fraction}%";
    }

    private static void AddButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private static void RemoveButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.RemoveListener(action);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
            text.text = value;
    }

    private static void SetActive(TMP_Text text, bool active)
    {
        if (text != null)
            text.gameObject.SetActive(active);
    }

    private static void SetActive(Button button, bool active)
    {
        if (button != null)
            button.gameObject.SetActive(active);
    }
}
