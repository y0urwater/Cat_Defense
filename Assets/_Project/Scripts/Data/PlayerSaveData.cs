using System;

 
[Serializable]
public class SavedTowerSlot
{
    public int towerId;
    public TowerGrade grade;
}

 
[Serializable]
public class PlayerCurrencySave
{
    public int gold;
    public int diamond = 100;
    public int rebootPoint;
}

 
[Serializable]
public class PlayerUpgradeSave
{
    public int attackPowerLevel = 1;
    public int attackSpeedLevel = 1;
    public int criticalDamageLevel = 1;
    public int goldIncomeLevel = 1;
    public int permanentAttackPowerLevel;
    public int permanentAttackSpeedLevel;
    public int permanentGoldIncomeLevel;
    public int permanentCriticalLevel;
}

 
[Serializable]
public class PlayerSaveData
{
    public PlayerCurrencySave currency = new PlayerCurrencySave();
    public PlayerUpgradeSave upgrades = new PlayerUpgradeSave();
    public int currentStage = 1;

     
    public int highestReachedStage;

    public long lastQuitUtcTicks;
    public SavedTowerSlot[] inventorySlots = Array.Empty<SavedTowerSlot>();
    public SavedTowerSlot[] battleFieldSlots = new SavedTowerSlot[]
    {
        new SavedTowerSlot { towerId = 1, grade = TowerGrade.D }
    };
}
