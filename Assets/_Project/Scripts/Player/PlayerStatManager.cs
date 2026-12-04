using System;
using UnityEngine;

 
 
 
public class PlayerStatManager : MonoBehaviour
{
     
    public static PlayerStatManager Instance { get; private set; }

     
    [SerializeField] private int attackPowerLevel = 1;

    [SerializeField] private int attackSpeedLevel = 1;

    [SerializeField] private int criticalDamageLevel = 1;

    [SerializeField] private int goldIncomeLevel = 1;

     
    [SerializeField] private int permanentAttackPowerLevel;

    [SerializeField] private int permanentattackSpeedLevel;

    [SerializeField] private int permanentGoldIncomeLevel;

    [SerializeField] private int permanentCriticalLevel;

     
    public int AttackPowerLevel => attackPowerLevel;

    public int AttackSpeedLevel => attackSpeedLevel;

    public int CriticalDamageLevel => criticalDamageLevel;

    public int GoldIncomeLevel => goldIncomeLevel;

     
    public int PermanentAttackLevel => permanentAttackPowerLevel;

    public int PermanentAttackSpeedLevel => permanentattackSpeedLevel;

    public int PermanentCriticalLevel => permanentCriticalLevel;

    public int PermanentGoldIncomeLevel => permanentGoldIncomeLevel;

     
    public float AttackPowerMultiplier => 1f + (AttackPowerLevel - 1) * 0.12f;

     
    private float AttackSpeedMultiplier => 1f + (AttackSpeedLevel - 1) * 0.025f;

     
    private float GoldIncomeMultiplier => 1f + (GoldIncomeLevel - 1) * 0.1f;

     
    public float CriticalDamageMultiplier => 1.5f + (CriticalDamageLevel - 1) * 0.02f;

     
    public float PermanentAttackPowerMultiplier => 1f + PermanentAttackLevel * 0.15f;

     
    private float PermanentAttackSpeedMultiplier => 1f + PermanentAttackSpeedLevel * 0.03f;

     
    private float PermanentGoldIncomeMultiplier => 1f + PermanentGoldIncomeLevel * 0.15f;

     
    public float CriticalChance => 0.05f + PermanentCriticalLevel * 0.005f;

     
    public float TotalAttackSpeedMultiplier => AttackSpeedMultiplier * PermanentAttackSpeedMultiplier;

     
    public float TotalGoldIncomeMultiplier => GoldIncomeMultiplier * PermanentGoldIncomeMultiplier;

     
    public float TotalBaseAttackPower => 10f * AttackPowerMultiplier * PermanentAttackPowerMultiplier;

     
    public float NextBaseAttackPower => 10f * (1f + AttackPowerLevel * 0.12f) * PermanentAttackPowerMultiplier;

     
    public float NextPermanentBaseAttackPower => 10f * AttackPowerMultiplier * (1f + (PermanentAttackLevel + 1) * 0.15f);

     
    public bool RollCritical()
    {
        return UnityEngine.Random.value < CriticalChance;
    }

     
    public Action OnStatsChanged;

     
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

     
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

     
    public int GetAttackUpgradeCost()
    {
        return ScaleGoldCost(30, 1.18, AttackPowerLevel);
    }

     
    public int GetAttackSpeedUpgradeCost()
    {
        return ScaleGoldCost(50, 1.22, AttackSpeedLevel);
    }

     
    public int GetGoldIncomeUpgradeCost()
    {
        return ScaleGoldCost(60, 1.2, GoldIncomeLevel);
    }

     
    public int GetCriticalUpgradeCost()
    {
        return ScaleGoldCost(80, 1.22, CriticalDamageLevel);
    }

     
    public int GetPermanentAttackCost()
    {
        return 5 + PermanentAttackLevel * 5;
    }

     
    public int GetPermanentAttackSpeedCost()
    {
        return 8 + PermanentAttackSpeedLevel * 8;
    }

     
    public int GetPermanentGoldIncomeCost()
    {
        return 5 + PermanentGoldIncomeLevel * 5;
    }

     
    public int GetPermanentCriticalCost()
    {
        return 10 + PermanentCriticalLevel * 5;
    }

     
    public bool TryUpgradeAttackPower()
    {
        return TryUpgradeWithGold(ref attackPowerLevel, GetAttackUpgradeCost());
    }

     
    public bool TryUpgradeAttackSpeed()
    {
        return TryUpgradeWithGold(ref attackSpeedLevel, GetAttackSpeedUpgradeCost());
    }

     
    public bool TryUpgradeGoldIncome()
    {
        return TryUpgradeWithGold(ref goldIncomeLevel, GetGoldIncomeUpgradeCost());
    }

     
    public bool TryUpgradeCritical()
    {
        return TryUpgradeWithGold(ref criticalDamageLevel, GetCriticalUpgradeCost());
    }

     
    public bool TryUpgradePermanentAttack()
    {
        return TryUpgradeWithRebootPoint(ref permanentAttackPowerLevel, GetPermanentAttackCost());
    }

     
    public bool TryUpgradePermanentAttackSpeed()
    {
        return TryUpgradeWithRebootPoint(ref permanentattackSpeedLevel, GetPermanentAttackSpeedCost());
    }

     
    public bool TryUpgradePermanentGoldIncome()
    {
        return TryUpgradeWithRebootPoint(ref permanentGoldIncomeLevel, GetPermanentGoldIncomeCost());
    }

     
    public bool TryUpgradePermanentCritical()
    {
        return TryUpgradeWithRebootPoint(ref permanentCriticalLevel, GetPermanentCriticalCost());
    }

     
    private static int ScaleGoldCost(int baseCost, double multiplierPerLevel, int level)
    {
        return (int)Math.Floor(baseCost * Math.Pow(multiplierPerLevel, Math.Max(0, level - 1)));
    }

     
    private bool TryUpgradeWithGold(ref int level, int cost)
    {
        if (CurrencyManager.Instance == null || !CurrencyManager.Instance.SpendGold(cost))
            return false;

        level++;
        OnStatsChanged?.Invoke();
        return true;
    }

     
    private bool TryUpgradeWithRebootPoint(ref int level, int cost)
    {
        if (CurrencyManager.Instance == null || !CurrencyManager.Instance.SpendRebootPoint(cost))
            return false;

        level++;
        OnStatsChanged?.Invoke();
        return true;
    }

     
    public void ApplySavedLevels(PlayerUpgradeSave save)
    {
        if (save == null)
            return;

        attackPowerLevel = Mathf.Max(1, save.attackPowerLevel);
        attackSpeedLevel = Mathf.Max(1, save.attackSpeedLevel);
        criticalDamageLevel = Mathf.Max(1, save.criticalDamageLevel);
        goldIncomeLevel = Mathf.Max(1, save.goldIncomeLevel);
        permanentAttackPowerLevel = Mathf.Max(0, save.permanentAttackPowerLevel);
        permanentattackSpeedLevel = Mathf.Max(0, save.permanentAttackSpeedLevel);
        permanentGoldIncomeLevel = Mathf.Max(0, save.permanentGoldIncomeLevel);
        permanentCriticalLevel = Mathf.Max(0, save.permanentCriticalLevel);
        OnStatsChanged?.Invoke();
    }

     
    public void ResetForReboot()
    {
        attackPowerLevel = 1;
        attackSpeedLevel = 1;
        criticalDamageLevel = 1;
        goldIncomeLevel = 1;
    
        OnStatsChanged?.Invoke();
    }
}
