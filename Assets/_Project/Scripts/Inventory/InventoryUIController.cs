using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Rangabhoomi.UI;

namespace Rangabhoomi.Inventory
{
    /// <summary>
    /// Controls opening/closing the Inventory panel and moving items via Drag & Drop or Click-to-Move.
    /// </summary>
    public class InventoryUIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InventorySystem inventorySystem;
        [SerializeField] private GameObject inventoryOverlay;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private TextMeshProUGUI itemNameText;
        [SerializeField] private TextMeshProUGUI itemDetailsText;

        [Header("Drag Visual")]
        [SerializeField] private UnityEngine.UI.Image dragGhostImage;
        [SerializeField] private TextMeshProUGUI dragGhostText;

        [Header("Slots")]
        [SerializeField] private List<InventorySlotUI> slotUIs = new List<InventorySlotUI>();

        private readonly List<MonoBehaviour> disabledGameplay = new List<MonoBehaviour>();
        private PauseMenuController pauseMenu;
        private int selectedIndex = -1;
        private int draggingIndex = -1;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (inventorySystem == null)
                inventorySystem = GetComponent<InventorySystem>();

            pauseMenu = FindAnyObjectByType<PauseMenuController>();

            for (int i = 0; i < slotUIs.Count; i++)
            {
                if (slotUIs[i] != null)
                    slotUIs[i].Initialize(i, this);
            }

            if (closeButton != null)
                closeButton.onClick.AddListener(CloseInventory);

            if (inventoryOverlay != null)
                inventoryOverlay.SetActive(false);

            if (dragGhostImage != null)
                dragGhostImage.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (inventorySystem != null)
                inventorySystem.OnInventoryChanged += RefreshAllSlots;
        }

        private void OnDisable()
        {
            if (inventorySystem != null)
                inventorySystem.OnInventoryChanged -= RefreshAllSlots;
        }

        private void Start()
        {
            RefreshAllSlots();
            UpdateDetails(null);
        }

        private void Update()
        {
            if (Keyboard.current == null) return;
            if (pauseMenu != null && pauseMenu.IsPaused) return;

            if (Keyboard.current.iKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame)
            {
                ToggleInventory();
            }
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(CloseInventory);
        }

        public void ToggleInventory()
        {
            if (IsOpen) CloseInventory();
            else OpenInventory();
        }

        public void OpenInventory()
        {
            if (IsOpen) return;

            IsOpen = true;
            selectedIndex = -1;
            draggingIndex = -1;

            if (inventoryOverlay != null)
                inventoryOverlay.SetActive(true);

            SetGameplayInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            RefreshAllSlots();
            UpdateDetails(null);
        }

        public void CloseInventory()
        {
            if (!IsOpen) return;

            IsOpen = false;
            selectedIndex = -1;
            EndDrag();

            if (inventoryOverlay != null)
                inventoryOverlay.SetActive(false);

            SetGameplayInputEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void HandleSlotClick(int index)
        {
            if (inventorySystem == null) return;

            if (selectedIndex < 0)
            {
                var clicked = inventorySystem.GetSlot(index);
                if (clicked != null && !clicked.IsEmpty)
                {
                    selectedIndex = index;
                    UpdateDetails(clicked);
                    RefreshAllSlots();
                }
                else
                {
                    UpdateDetails(null);
                }
                return;
            }

            if (selectedIndex == index)
            {
                selectedIndex = -1;
                UpdateDetails(null);
                RefreshAllSlots();
                return;
            }

            inventorySystem.MoveOrSwap(selectedIndex, index);
            selectedIndex = -1;
            UpdateDetails(inventorySystem.GetSlot(index));
            RefreshAllSlots();
        }

        public void BeginDrag(int index, InventorySlotData data, Vector2 screenPos)
        {
            draggingIndex = index;
            selectedIndex = index;
            UpdateDetails(data);

            if (dragGhostImage != null)
            {
                dragGhostImage.gameObject.SetActive(true);
                dragGhostImage.color = data.item.badgeColor;
                dragGhostImage.rectTransform.position = screenPos;
            }
            if (dragGhostText != null)
            {
                dragGhostText.text = data.item.shortCode;
            }
        }

        public void UpdateDrag(Vector2 screenPos)
        {
            if (draggingIndex < 0 || dragGhostImage == null) return;
            dragGhostImage.rectTransform.position = screenPos;
        }

        public void DropOnSlot(int targetIndex)
        {
            if (draggingIndex < 0 || inventorySystem == null) return;

            inventorySystem.MoveOrSwap(draggingIndex, targetIndex);
            selectedIndex = -1;
            UpdateDetails(inventorySystem.GetSlot(targetIndex));
            EndDrag();
            RefreshAllSlots();
        }

        public void EndDrag()
        {
            draggingIndex = -1;
            if (dragGhostImage != null)
                dragGhostImage.gameObject.SetActive(false);
        }

        public void RefreshAllSlots()
        {
            if (inventorySystem == null) return;

            for (int i = 0; i < slotUIs.Count; i++)
            {
                if (slotUIs[i] != null)
                {
                    slotUIs[i].Refresh(inventorySystem.GetSlot(i), i == selectedIndex);
                }
            }
        }

        private void UpdateDetails(InventorySlotData data)
        {
            if (data == null || data.IsEmpty)
            {
                if (itemNameText != null) itemNameText.text = "SELECT OR DRAG AN ITEM";
                if (itemDetailsText != null) itemDetailsText.text = "Click a slot then click another to move/swap, or drag & drop.";
                return;
            }

            if (itemNameText != null)
                itemNameText.text = $"{data.item.itemName}  (x{data.quantity})";

            if (itemDetailsText != null)
                itemDetailsText.text = $"{data.item.category}  •  {data.item.description}";
        }

        private void SetGameplayInputEnabled(bool enabled)
        {
            if (!enabled)
            {
                disabledGameplay.Clear();
                DisableAllOfType<CameraLook>();
                DisableAllOfType<WeaponController>();
                DisableAllOfType<BaseWeapon>();
            }
            else
            {
                for (int i = 0; i < disabledGameplay.Count; i++)
                {
                    if (disabledGameplay[i] != null)
                        disabledGameplay[i].enabled = true;
                }
                disabledGameplay.Clear();
            }
        }

        private void DisableAllOfType<T>() where T : MonoBehaviour
        {
            var found = FindObjectsByType<T>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].enabled)
                {
                    found[i].enabled = false;
                    disabledGameplay.Add(found[i]);
                }
            }
        }
    }
}
