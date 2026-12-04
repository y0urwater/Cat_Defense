using UnityEngine;
using UnityEngine.EventSystems;

 
public class BattleFieldSlot : MonoBehaviour, IPointerDownHandler
{
    private int _slotIndex;

     
    public int SlotIndex => _slotIndex;

     
    public void SetData(int slotIndex)
    {
        _slotIndex = slotIndex;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (TowerSlotManager.Instance == null)
            return;

        if (TowerSlotManager.Instance.TryAcceptBattlePlacement(_slotIndex))
            return;

        TowerSlotManager.Instance.BeginInventoryPointer(SlotType.BattleField, _slotIndex);
    }
}
