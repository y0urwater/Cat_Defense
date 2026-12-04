using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text gradeText;
    private int _slotIndex;

     
    public int SlotIndex => _slotIndex;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (TowerSlotManager.Instance == null)
            return;

        TowerSlotManager.Instance.BeginInventoryPointer(SlotType.Inventory, _slotIndex);
    }

     
     
     
     
    public void SetData(Sprite sprite, string grade, int slotIndex)
    {
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.color = sprite != null ? Color.white : new Color(0f, 0f, 0f, 0f);
        }

        if (gradeText != null)
            gradeText.text = string.IsNullOrEmpty(grade) ? string.Empty : grade;

        _slotIndex = slotIndex;
    }
}
