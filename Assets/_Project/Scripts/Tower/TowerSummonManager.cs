using UnityEngine;

 
 
 
public class TowerSummonManager : MonoBehaviour
{
    public const int SummonDiamondCost = 100;

    public static TowerSummonManager Instance { get; private set; }

     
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

     
    public void SummonRandomTower()
    {
        TowerSlotManager slotManager = TowerSlotManager.Instance;
        if (slotManager == null)
            return;

        if (!slotManager.HasEmptyInventorySlot())
        {
            UICanvas.ShowNotice("인벤토리가 부족합니다");
            return;
        }

        if (GameDataManager.Instance == null || !GameDataManager.Instance.TryGetRandomTower(TowerGrade.D, out TowerDataDto towerData))
            return;

        if (CurrencyManager.Instance == null || !CurrencyManager.Instance.SpendDiamond(SummonDiamondCost))
        {
            UICanvas.ShowNotice("재화가 부족합니다");
            return;
        }

        slotManager.TryAddToInventory(towerData);
    }
}
