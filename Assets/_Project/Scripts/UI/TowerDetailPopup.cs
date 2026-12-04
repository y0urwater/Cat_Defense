using TMPro;
using UnityEngine;
using UnityEngine.UI;

 
 
 
 
public class TowerDetailPopup : MonoBehaviour
{
     
    [SerializeField] private GameObject panel;

     
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text gradeText;

    [Header("Stats")]
    [SerializeField] private TMP_Text baseDamageText;
    [SerializeField] private TMP_Text attackIntervalText;
    [SerializeField] private TMP_Text attackRangeText;
     
    [SerializeField] private TMP_Text detailText;

    [Header("Buttons")]
    [SerializeField] private Button equipButton;
    [SerializeField] private Button deleteButton;

     
    [SerializeField] private Button placementCancelButton;

    private SlotType _openedSlotType;
    private int _openedSlotIndex = -1;

     
    private void Start()
    {
        if (panel != null && panel != gameObject)
            panel.SetActive(false);

        if (placementCancelButton != null)
        {
            placementCancelButton.gameObject.SetActive(false);
            placementCancelButton.onClick.AddListener(CancelPlacement);
        }

        if (equipButton != null)
            equipButton.onClick.AddListener(OnEquipClicked);

        if (deleteButton != null)
            deleteButton.onClick.AddListener(OnDeleteClicked);

        if (TowerSlotManager.Instance == null)
            return;

        TowerSlotManager.Instance.OnInventoryTowerInspected += Show;
    }

     
    private void OnDestroy()
    {
        if (placementCancelButton != null)
            placementCancelButton.onClick.RemoveListener(CancelPlacement);

        if (equipButton != null)
            equipButton.onClick.RemoveListener(OnEquipClicked);

        if (deleteButton != null)
            deleteButton.onClick.RemoveListener(OnDeleteClicked);

        if (TowerSlotManager.Instance == null)
            return;

        TowerSlotManager.Instance.OnInventoryTowerInspected -= Show;
    }

     
    public void OnEquipClicked()
    {
        if (TowerSlotManager.Instance == null || _openedSlotIndex < 0)
            return;

        if (_openedSlotType == SlotType.Inventory)
        {
            GameObject cancelObject = placementCancelButton != null ? placementCancelButton.gameObject : null;
            TowerSlotManager.Instance.BeginInventoryPlacement(_openedSlotIndex, cancelObject, panel);
            return;
        }

        if (IsLastBattleTower())
        {
            UICanvas.ShowNotice("최소 1개의 타워는 장착해야 합니다");
            return;
        }

        if (!TowerSlotManager.Instance.HasEmptyInventorySlot())
        {
            UICanvas.ShowNotice("인벤토리가 부족합니다");
            return;
        }

        if (TowerSlotManager.Instance.TryReturnBattleTowerToInventory(_openedSlotIndex))
            Close();
    }

     
    public void OnDeleteClicked()
    {
        if (TowerSlotManager.Instance == null || _openedSlotIndex < 0)
            return;

        if (_openedSlotType == SlotType.BattleField && IsLastBattleTower())
        {
            UICanvas.ShowNotice("최소 1개의 타워는 장착해야 합니다");
            return;
        }

        TowerSlotManager.Instance.TryRemove(_openedSlotType, _openedSlotIndex);
        Close();
    }

     
    private static bool IsLastBattleTower()
    {
        return TowerSlotManager.Instance != null && TowerSlotManager.Instance.CountBattleTowers() <= 1;
    }

     
    public void CancelPlacement()
    {
        if (TowerSlotManager.Instance == null)
            return;

        TowerSlotManager.Instance.CancelInventoryPlacement();
    }

     
    public void Close()
    {
        if (panel != null)
            panel.SetActive(false);
    }

     
    private void Show(SlotType slotType, int slotIndex, TowerDataDto data)
    {
        if (data == null || panel == null)
            return;

        _openedSlotType = slotType;
        _openedSlotIndex = slotIndex;
        if (equipButton != null)
        {
            TMP_Text labelText = equipButton.GetComponentInChildren<TMP_Text>();
            if (labelText != null)
                labelText.text = slotType == SlotType.Inventory ? "배치" : "해제";
        }

        if (icon != null && GameDataManager.Instance != null)
        {
            icon.sprite = GameDataManager.Instance.GetTowerSprite(data.grade, data.towerId);
            icon.preserveAspect = true;
            icon.color = Color.white;
        }

        if (gradeText != null)
            gradeText.text = data.grade.ToString();

        if (baseDamageText != null)
            baseDamageText.text = data.baseDamage.ToString();

        if (attackIntervalText != null)
            attackIntervalText.text = data.attackInterval.ToString();

        if (attackRangeText != null)
            attackRangeText.text = data.attackRange.ToString();

        if (detailText != null)
            detailText.text = data.description;

        panel.SetActive(true);
    }
}
