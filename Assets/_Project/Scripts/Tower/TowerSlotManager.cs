using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

 
public enum SlotType
{
     
    Inventory,

     
    BattleField
}

 
 
 
 
public class TowerSlotManager : MonoBehaviour
{
     
    public static TowerSlotManager Instance { get; private set; }

     
    public Action<SlotType, int, TowerDataDto> OnInventoryTowerInspected;

     
    [SerializeField] private int inventoryCapacity = 42;

     
    [SerializeField] private RectTransform inventorySlotPrefab;

     
    [SerializeField] private RectTransform inventorySlotParent;

     
    private TowerDataDto[] _inventorySlots;

     
    private InventorySlot[] _inventorySlotViews;

     
    private SlotType _dragSlotType;

     
    private int _inventoryDragIndex = -1;

     
    private int _pendingInventoryIndex = -1;

     
    private RectTransform _inventoryDragIcon;

     
    private Vector2 _inventoryDragPosition;

     
    private readonly List<RaycastResult> _inventoryRaycastHits = new List<RaycastResult>();

     
    private readonly List<GameObject> _hiddenCanvasUi = new List<GameObject>();

     
    private GameObject _placementCancelButton;

     
    private GameObject _placementDetailPanel;

     
    [SerializeField] private int battleFieldCapacity = 10;

     
    [SerializeField] private TowerUnitPool towerUnitPool;

     
    [SerializeField] private Transform[] battleFieldAnchors;

     
    private TowerUnit[] _battleFieldSlots;

    [SerializeField] private BattleFieldSlot[] battleFieldSlot;

     
    [SerializeField] private RectTransform placementBackground;

     
    private Canvas OverlayCanvas =>
        inventorySlotParent != null ? inventorySlotParent.GetComponentInParent<Canvas>() : null;

     
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureSlotArrays();
    }

     
    private void Start()
    {
        if (towerUnitPool != null)
            towerUnitPool.EnsureCount(battleFieldCapacity);
    }

     
    private void Update()
    {
        if (_inventoryDragIndex < 0)
            return;

        Pointer pointer = Pointer.current;
        if (pointer == null)
        {
            EndInventoryPointer(_inventoryDragPosition);
            return;
        }

        _inventoryDragPosition = pointer.position.ReadValue();
        if (_inventoryDragIcon != null)
            _inventoryDragIcon.position = _inventoryDragPosition;
        if (!pointer.press.isPressed)
            EndInventoryPointer(_inventoryDragPosition);
    }

     
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        DestroyInventoryDragIcon();
    }

     
    public bool HasEmptyInventorySlot()
    {
        EnsureSlotArrays();
        return FindFirstEmptySlot(_inventorySlots) >= 0;
    }

     
    public bool TryAddToInventory(TowerDataDto data)
    {
        if (data == null)
            return false;

        EnsureSlotArrays();

        int emptySlotIndex = FindFirstEmptySlot(_inventorySlots);
        if (emptySlotIndex < 0)
            return false;

        _inventorySlots[emptySlotIndex] = data;
        ApplyInventorySlotVisual(emptySlotIndex);
        return true;
    }

     
    public int CountBattleTowers()
    {
        EnsureSlotArrays();
        int count = 0;
        for (int i = 0; i < _battleFieldSlots.Length; i++)
        {
            if (_battleFieldSlots[i] != null)
                count++;
        }

        return count;
    }

     
    public void TryRemove(SlotType slotType, int index)
    {
        EnsureSlotArrays();

        if (slotType == SlotType.Inventory)
        {
            if (!IsValidIndex(_inventorySlots, index) || _inventorySlots[index] == null)
                return;

            _inventorySlots[index] = null;
            ApplyInventorySlotVisual(index);
        }
        else if (slotType == SlotType.BattleField)
        {
            if (!IsValidIndex(_battleFieldSlots, index) || _battleFieldSlots[index] == null)
                return;

            TowerUnit unit = _battleFieldSlots[index];
            _battleFieldSlots[index] = null;
            ReleaseBattleUnit(unit);
        }
    }

     
    public void BeginInventoryPlacement(int inventoryIndex, GameObject cancelButton = null, GameObject detailPanel = null)
    {
        EnsureSlotArrays();
        if (!IsValidIndex(_inventorySlots, inventoryIndex) || _inventorySlots[inventoryIndex] == null)
        {
            CancelInventoryPlacement();
            return;
        }

        _pendingInventoryIndex = inventoryIndex;
        _placementCancelButton = cancelButton;
        _placementDetailPanel = detailPanel;
        HideCanvasExceptBattleField();
        if (_placementCancelButton != null)
            _placementCancelButton.SetActive(true);
    }

     
    public bool TryAcceptBattlePlacement(int battleIndex)
    {
        if (_pendingInventoryIndex < 0)
            return false;

        int inventoryIndex = _pendingInventoryIndex;
        _pendingInventoryIndex = -1;
        MoveInventoryToBattleField(inventoryIndex, battleIndex);
        ExitInventoryPlacement(true);
        return true;
    }

     
    public void CancelInventoryPlacement()
    {
        if (_pendingInventoryIndex < 0)
            return;

        _pendingInventoryIndex = -1;
        ExitInventoryPlacement(false);
    }

     
    private void ExitInventoryPlacement(bool closeDetail)
    {
        if (_placementCancelButton != null)
            _placementCancelButton.SetActive(false);

        _placementCancelButton = null;
        RestoreCanvasUi();
        if (closeDetail && _placementDetailPanel != null)
            _placementDetailPanel.SetActive(false);

        _placementDetailPanel = null;
    }

     
    private void HideCanvasExceptBattleField()
    {
        if (_placementCancelButton == null)
            return;

        Canvas cancelCanvas = _placementCancelButton.GetComponentInParent<Canvas>();
        if (cancelCanvas != null)
            HidePlacementUi(cancelCanvas.transform);
    }

     
    private void HidePlacementUi(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            GameObject childObject = child.gameObject;
            if (!childObject.activeSelf)
                continue;

            if (placementBackground != null &&
                (childObject == placementBackground.gameObject || placementBackground.IsChildOf(child)))
                continue;

            if (_placementCancelButton != null && childObject == _placementCancelButton)
                continue;

            if (_placementCancelButton != null && _placementCancelButton.transform.IsChildOf(child))
            {
                HidePlacementUi(child);
                continue;
            }

            childObject.SetActive(false);
            _hiddenCanvasUi.Add(childObject);
        }
    }

     
    private void RestoreCanvasUi()
    {
        for (int i = 0; i < _hiddenCanvasUi.Count; i++)
        {
            if (_hiddenCanvasUi[i] != null)
                _hiddenCanvasUi[i].SetActive(true);
        }

        _hiddenCanvasUi.Clear();
    }

     
    public bool TryReturnBattleTowerToInventory(int battleIndex)
    {
        EnsureSlotArrays();
        int emptySlotIndex = FindFirstEmptySlot(_inventorySlots);
        if (emptySlotIndex < 0)
            return false;

        if (!IsValidIndex(_battleFieldSlots, battleIndex) || _battleFieldSlots[battleIndex] == null)
            return false;

        MoveBattleFieldToInventory(battleIndex, emptySlotIndex);
        return _battleFieldSlots[battleIndex] == null;
    }

     
    public SavedTowerSlot[] CaptureInventorySave()
    {
        EnsureSlotArrays();
        SavedTowerSlot[] saved = new SavedTowerSlot[_inventorySlots.Length];
        for (int i = 0; i < _inventorySlots.Length; i++)
            saved[i] = ToSavedSlot(_inventorySlots[i]);

        return saved;
    }

     
    public SavedTowerSlot[] CaptureBattleFieldSave()
    {
        EnsureSlotArrays();
        SavedTowerSlot[] saved = new SavedTowerSlot[_battleFieldSlots.Length];
        for (int i = 0; i < _battleFieldSlots.Length; i++)
        {
            TryGetTowerData(_battleFieldSlots[i], out TowerDataDto data);
            saved[i] = ToSavedSlot(data);
        }

        return saved;
    }

     
    private void HandleInventoryDrop(int fromIndex, int toIndex)
    {
        if (!IsValidIndex(_inventorySlots, fromIndex) || !IsValidIndex(_inventorySlots, toIndex))
            return;

        TowerDataDto source = _inventorySlots[fromIndex];
        if (source == null)
            return;

        TowerDataDto destination = _inventorySlots[toIndex];
        TowerDataDto merged = null;
        bool mergedNow = destination != null && TowerMergeService.TryMerge(source, destination, out merged);
        if (destination == null || mergedNow)
        {
            _inventorySlots[toIndex] = mergedNow ? merged : source;
            _inventorySlots[fromIndex] = null;
        }
        else
        {
            _inventorySlots[fromIndex] = destination;
            _inventorySlots[toIndex] = source;
        }

        ApplyInventorySlotVisual(fromIndex);
        ApplyInventorySlotVisual(toIndex);
    }

     
    private void HandleBattleFieldDrop(int fromIndex, int toIndex)
    {
        if (!IsValidIndex(_battleFieldSlots, fromIndex) || !IsValidIndex(_battleFieldSlots, toIndex))
            return;

        TowerUnit source = _battleFieldSlots[fromIndex];
        if (source == null)
            return;

        TowerUnit destination = _battleFieldSlots[toIndex];
        _battleFieldSlots[toIndex] = source;
        _battleFieldSlots[fromIndex] = destination;
        PlaceBattleUnit(source, toIndex);
        PlaceBattleUnit(destination, fromIndex);
    }

     
    private void MoveInventoryToBattleField(int inventoryIndex, int battleIndex)
    {
        if (!IsValidIndex(_inventorySlots, inventoryIndex) || !IsValidIndex(_battleFieldSlots, battleIndex))
            return;

        TowerDataDto source = _inventorySlots[inventoryIndex];
        if (source == null)
            return;

        TowerUnit destination = _battleFieldSlots[battleIndex];
        if (destination != null && !TryGetTowerData(destination, out _))
            return;

        TowerUnit spawned = SpawnBattleUnit(source, battleIndex);
        if (spawned == null)
            return;

        TowerDataDto displaced = null;
        if (destination != null)
        {
            TryGetTowerData(destination, out displaced);
            ReleaseBattleUnit(destination);
        }

        _battleFieldSlots[battleIndex] = spawned;
        _inventorySlots[inventoryIndex] = displaced;
        ApplyInventorySlotVisual(inventoryIndex);
    }

     
    private void MoveBattleFieldToInventory(int battleIndex, int inventoryIndex)
    {
        if (!IsValidIndex(_battleFieldSlots, battleIndex) || !IsValidIndex(_inventorySlots, inventoryIndex))
            return;

        TowerUnit source = _battleFieldSlots[battleIndex];
        if (source == null || !TryGetTowerData(source, out TowerDataDto sourceData))
            return;

        TowerDataDto destination = _inventorySlots[inventoryIndex];
        TowerUnit spawned = null;
        if (destination != null)
        {
            spawned = SpawnBattleUnit(destination, battleIndex);
            if (spawned == null)
                return;
        }

        _inventorySlots[inventoryIndex] = sourceData;
        _battleFieldSlots[battleIndex] = spawned;
        ApplyInventorySlotVisual(inventoryIndex);
        ReleaseBattleUnit(source);
    }

     
    private void CreateInventorySlots()
    {
        EnsureSlotArrays();
        if (inventorySlotPrefab == null || inventorySlotParent == null)
            return;

        int existingCount = inventorySlotParent.childCount;
        for (int i = existingCount - 1; i >= 0; i--)
            Destroy(inventorySlotParent.GetChild(i).gameObject);

        _inventorySlotViews = new InventorySlot[inventoryCapacity];

        for (int i = 0; i < inventoryCapacity; i++)
        {
            RectTransform slotObject = Instantiate(inventorySlotPrefab, inventorySlotParent);
            slotObject.name = $"InventorySlot_{i:00}";
            slotObject.SetSiblingIndex(i);
            _inventorySlotViews[i] = slotObject.GetComponent<InventorySlot>();
            ApplyInventorySlotVisual(i);
        }
    }

     
    private void ApplyInventorySlotVisual(int index)
    {
        if (_inventorySlotViews == null || !IsValidIndex(_inventorySlots, index) || index >= _inventorySlotViews.Length)
            return;

        InventorySlot slot = _inventorySlotViews[index];
        if (slot == null)
            return;

        TowerDataDto data = _inventorySlots[index];
        if (data == null || GameDataManager.Instance == null)
        {
            slot.SetData(null, string.Empty, index);
            return;
        }

        Sprite sprite = GameDataManager.Instance.GetTowerSprite(data.grade, data.towerId);
        slot.SetData(sprite, data.grade.ToString(), index);
    }

     
    public void BeginInventoryPointer(SlotType slotType, int index)
    {
        if (_pendingInventoryIndex >= 0)
            CancelInventoryPlacement();

        if (_inventoryDragIndex >= 0 || !TryGetSlotTowerData(slotType, index, out _))
            return;

        _dragSlotType = slotType;
        _inventoryDragIndex = index;
        CreateInventoryDragIcon(slotType, index);

        Pointer pointer = Pointer.current;
        if (pointer == null)
            return;

        _inventoryDragPosition = pointer.position.ReadValue();
        if (_inventoryDragIcon != null)
            _inventoryDragIcon.position = _inventoryDragPosition;
    }

     
    private void EndInventoryPointer(Vector2 screenPosition)
    {
        int fromIndex = _inventoryDragIndex;
        SlotType slotType = _dragSlotType;
        _inventoryDragIndex = -1;
        DestroyInventoryDragIcon();

        int toIndex = FindSlotIndex(slotType, screenPosition);
        if (toIndex < 0)
            return;

        if (fromIndex == toIndex)
        {
            if (TryGetSlotTowerData(slotType, fromIndex, out TowerDataDto towerData))
                OnInventoryTowerInspected?.Invoke(slotType, fromIndex, towerData);
            return;
        }

        if (slotType == SlotType.Inventory)
            HandleInventoryDrop(fromIndex, toIndex);
        else
            HandleBattleFieldDrop(fromIndex, toIndex);
    }

     
    private void CreateInventoryDragIcon(SlotType slotType, int index)
    {
        RectTransform slotRect = GetSlotRect(slotType, index);
        Canvas canvas = OverlayCanvas;
        if (canvas == null && slotRect != null)
            canvas = slotRect.GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        var iconObject = new GameObject("InventoryDragIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObject.transform.SetParent(canvas.transform, false);
        iconObject.transform.SetAsLastSibling();

        _inventoryDragIcon = iconObject.GetComponent<RectTransform>();
        _inventoryDragIcon.anchorMin = new Vector2(0.5f, 0.5f);
        _inventoryDragIcon.anchorMax = new Vector2(0.5f, 0.5f);
        _inventoryDragIcon.pivot = new Vector2(0.5f, 0.5f);
        if (slotRect != null)
            _inventoryDragIcon.sizeDelta = slotRect.rect.size;

        bool flipX = slotType == SlotType.BattleField && IsLeftAnchor(index);
        _inventoryDragIcon.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);

        TryGetSlotTowerData(slotType, index, out TowerDataDto data);
        Image image = iconObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.color = new Color(1f, 1f, 1f, 0.4f);
        image.sprite = data != null && GameDataManager.Instance != null
            ? GameDataManager.Instance.GetTowerSprite(data.grade, data.towerId)
            : null;
    }

     
    private int FindSlotIndex(SlotType slotType, Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return -1;

        var pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        _inventoryRaycastHits.Clear();
        EventSystem.current.RaycastAll(pointerData, _inventoryRaycastHits);
        for (int i = 0; i < _inventoryRaycastHits.Count; i++)
        {
            if (slotType == SlotType.Inventory)
            {
                InventorySlot inventorySlot = _inventoryRaycastHits[i].gameObject.GetComponentInParent<InventorySlot>();
                if (inventorySlot != null)
                    return inventorySlot.SlotIndex;
            }
            else
            {
                BattleFieldSlot battleSlot = _inventoryRaycastHits[i].gameObject.GetComponentInParent<BattleFieldSlot>();
                if (battleSlot != null)
                    return battleSlot.SlotIndex;
            }
        }

        return -1;
    }

     
    private bool TryGetSlotTowerData(SlotType slotType, int index, out TowerDataDto data)
    {
        data = null;
        if (slotType == SlotType.Inventory)
        {
            if (!IsValidIndex(_inventorySlots, index))
                return false;

            data = _inventorySlots[index];
            return data != null;
        }

        return IsValidIndex(_battleFieldSlots, index) && TryGetTowerData(_battleFieldSlots[index], out data);
    }

     
    private RectTransform GetSlotRect(SlotType slotType, int index)
    {
        if (slotType == SlotType.Inventory)
        {
            if (_inventorySlotViews == null || index < 0 || index >= _inventorySlotViews.Length || _inventorySlotViews[index] == null)
                return null;

            return _inventorySlotViews[index].transform as RectTransform;
        }

        if (battleFieldSlot == null || index < 0 || index >= battleFieldSlot.Length || battleFieldSlot[index] == null)
            return null;

        return battleFieldSlot[index].transform as RectTransform;
    }

     
    private void DestroyInventoryDragIcon()
    {
        if (_inventoryDragIcon == null)
            return;

        Destroy(_inventoryDragIcon.gameObject);
        _inventoryDragIcon = null;
    }

     
    private TowerUnit SpawnBattleUnit(TowerDataDto data, int battleIndex)
    {
        if (data == null || towerUnitPool == null)
            return null;

        TowerUnit tower = towerUnitPool.Get(data);
        if (tower == null)
            return null;

        PlaceBattleUnit(tower, battleIndex);
        return tower;
    }

     
    private void ReleaseBattleUnit(TowerUnit unit)
    {
        if (towerUnitPool == null)
            return;

        towerUnitPool.Release(unit);
    }

     
    private void PlaceBattleUnit(TowerUnit unit, int battleIndex)
    {
        if (unit == null)
            return;

        Transform anchor = battleFieldAnchors != null && battleIndex >= 0 && battleIndex < battleFieldAnchors.Length
            ? battleFieldAnchors[battleIndex]
            : null;
        if (anchor != null)
        {
            unit.transform.SetParent(anchor, false);
            unit.transform.localPosition = Vector3.zero;
            unit.transform.localRotation = Quaternion.identity;
        }
        else
        {
            unit.transform.SetParent(transform, false);
        }

        unit.SetFlipX(IsLeftAnchor(battleIndex));
    }

     
    private static bool IsLeftAnchor(int battleIndex)
    {
        int anchorNumber = battleIndex + 1;
        return anchorNumber == 1 || anchorNumber == 2 || anchorNumber == 5 || anchorNumber == 7 || anchorNumber == 8;
    }

     
    private static bool TryGetTowerData(TowerUnit unit, out TowerDataDto data)
    {
        data = null;
        if (unit == null || !unit.HasTowerData || GameDataManager.Instance == null)
            return false;

        return GameDataManager.Instance.TryGetTowerData(unit.CatalogGrade, unit.TowerId, out data);
    }

     
    public void LoadSlotsFromSave()
    {
        EnsureSlotArrays();
        GameDataManager.Instance.TryGetPlayerSave(out PlayerSaveData save);

        for (int i = 0; i < _inventorySlots.Length; i++)
            _inventorySlots[i] = ResolveSavedSlot(save.inventorySlots, i);

        CreateInventorySlots();

        if (battleFieldSlot != null)
        {
            int slotCount = Mathf.Min(battleFieldSlot.Length, _battleFieldSlots.Length);
            for (int i = 0; i < slotCount; i++)
            {
                if (battleFieldSlot[i] != null)
                    battleFieldSlot[i].SetData(i);
            }
        }

        int count = Mathf.Min(_battleFieldSlots.Length, save.battleFieldSlots.Length);
        for (int i = 0; i < count; i++)
        {
            TowerDataDto data = ResolveSavedSlot(save.battleFieldSlots, i);
            if (data == null)
                continue;

            _battleFieldSlots[i] = SpawnBattleUnit(data, i);
        }
    }

     
    private static TowerDataDto ResolveSavedSlot(SavedTowerSlot[] source, int index)
    {
        if (index < 0 || index >= source.Length)
            return null;

        SavedTowerSlot saved = source[index];
        if (saved.towerId <= 0)
            return null;

        GameDataManager.Instance.TryGetTowerData(saved.grade, saved.towerId, out TowerDataDto data);
        return data;
    }

     
    private static SavedTowerSlot ToSavedSlot(TowerDataDto data)
    {
        if (data == null || data.towerId <= 0)
            return new SavedTowerSlot();

        return new SavedTowerSlot
        {
            towerId = data.towerId,
            grade = data.grade
        };
    }

     
    private void EnsureSlotArrays()
    {
        if (_inventorySlots == null)
        {
            inventoryCapacity = Mathf.Max(0, inventoryCapacity);
            _inventorySlots = new TowerDataDto[inventoryCapacity];
        }

        if (_battleFieldSlots == null)
        {
            battleFieldCapacity = Mathf.Max(0, battleFieldCapacity);
            _battleFieldSlots = new TowerUnit[battleFieldCapacity];
        }
    }

     
    private static int FindFirstEmptySlot<T>(T[] slots) where T : class
    {
        if (slots == null)
            return -1;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null)
                return i;
        }

        return -1;
    }

     
    private static bool IsValidIndex<T>(T[] slots, int index)
    {
        return slots != null && index >= 0 && index < slots.Length;
    }
}
