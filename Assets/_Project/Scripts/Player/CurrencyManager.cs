using System;
using UnityEngine;

public enum CurrencyType
{
    Gold,
    RebootPoint,
    Diamond
}

 
 
 
public class CurrencyManager : MonoBehaviour
{
     
    public static CurrencyManager Instance { get; private set; }

     
    [SerializeField] private int gold;

     
    [SerializeField] private int rebootPoint;

     
    [SerializeField] private int diamond;

     
    public int Gold => gold;

     
    public int RebootPoint => rebootPoint;

    public int Diamond => diamond;

     
    public Action<int> OnGoldChanged;

     
    public Action<int> OnRebootPointChanged;

    public Action<int> OnDiamondChanged;

     

     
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

     
    public void AddGold(int amount)
    {
        if (amount <= 0)
            return;

        float incomeMultiplier = PlayerStatManager.Instance != null
            ? PlayerStatManager.Instance.TotalGoldIncomeMultiplier
            : 1f;
        gold += Mathf.Max(1, Mathf.RoundToInt(amount * incomeMultiplier));
        OnGoldChanged?.Invoke(amount);
    }

     
    public void AddOfflineGold(int amount)
    {
        if (amount <= 0)
            return;

        long sum = (long)gold + amount;
        gold = sum > int.MaxValue ? int.MaxValue : (int)sum;
        OnGoldChanged?.Invoke(amount);
    }

     
    public bool SpendGold(int amount)
    {
        if (amount <= 0 || gold < amount)
            return false;

        gold -= amount;
        OnGoldChanged?.Invoke(-amount);
        return true;
    }

     

    public void AddDiamond(int amount)
    {
        if (amount <= 0)
            return;

        diamond += amount;
        OnDiamondChanged?.Invoke(amount);
    }

    public bool SpendDiamond(int amount)
    {
        if (amount <= 0 || diamond < amount)
            return false;

        diamond -= amount;
        OnDiamondChanged?.Invoke(-amount);
        return true;
    }

     
    public void AddRebootPoint(int amount)
    {
        if (amount <= 0)
            return;

        rebootPoint += amount;
        OnRebootPointChanged?.Invoke(amount);
    }

     
    public bool SpendRebootPoint(int amount)
    {
        if (amount <= 0 || rebootPoint < amount)
            return false;

        rebootPoint -= amount;
        OnRebootPointChanged?.Invoke(-amount);
        return true;
    }

     
    public void ApplySavedAmounts(int savedGold, int savedDiamond, int savedRebootPoint)
    {
        gold = Mathf.Max(0, savedGold);
        diamond = Mathf.Max(0, savedDiamond);
        rebootPoint = Mathf.Max(0, savedRebootPoint);
        OnGoldChanged?.Invoke(0);
        OnDiamondChanged?.Invoke(0);
        OnRebootPointChanged?.Invoke(0);
    }

     
    public void ResetForReboot(int earnedRebootPoints)
    {
        gold = 0;
        OnGoldChanged?.Invoke(0);
        AddRebootPoint(earnedRebootPoints);
    }
}
