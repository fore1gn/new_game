using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The inventory window: lists what the player carries (their Inventory). The Inventory action (I on
// the keyboard, View/Select on a gamepad) opens and closes it. Toggle, Open and Close can also be
// hooked up to UI buttons.
//
// Setup: put this on a canvas, or on any object that stays active (not on the window itself, which
// it hides). Assign the window, the container the item slots go in, and the slot to copy for each
// item (see InventorySlot). Items are listed newest at the top. The details fields are optional:
// they show the selected item, which is the one last clicked or moved to with a gamepad or the arrow
// keys. The top item starts selected.
//
// While the inventory is open the player can't move, look around or shoot (see GameState), but time
// keeps running, as in conversations. It doesn't open while paused or during a conversation.
public class InventoryMenu : MonoBehaviour
{
	public static InventoryMenu Instance { get; private set; }

	// True while the inventory is open, and for the rest of the frame it closes in, so a click on a
	// Close button doesn't also make the player shoot.
	public static bool IsOpen => Instance != null && (Instance._isOpen || Instance._closedFrame == Time.frameCount);

	[Header("Window")]
	[Tooltip("The inventory window. Shown while the inventory is open, hidden otherwise. Can't be the object this component is on.")]
	[SerializeField] GameObject window;

	[Header("Items")]
	[Tooltip("Where the item slots go. A Grid or Vertical Layout Group on it lines them up.")]
	[SerializeField] Transform slotsContainer;
	[Tooltip("A slot with an InventorySlot on it: a prefab, or a hidden template in the scene. One copy is made per item.")]
	[SerializeField] InventorySlot slotPrefab;
	[Tooltip("How many rows the list always shows. Empty rows fill it up while the player carries fewer items than this. 0 shows only the items.")]
	[SerializeField, Min(0)] int minimumRows = 0;
	[Tooltip("Optional. Shown when the player isn't carrying anything, for example a \"Nothing here\" text.")]
	[SerializeField] GameObject emptyMessage;

	[Header("Details")]
	[Tooltip("Optional. Shows the name of the selected item.")]
	[SerializeField] TMP_Text detailsName;
	[Tooltip("Optional. Shows that item's description.")]
	[SerializeField] TMP_Text detailsDescription;
	[Tooltip("Optional. Shows that item's icon. Hidden when it has none.")]
	[SerializeField] Image detailsIcon;

	readonly List<InventorySlot> _slots = new List<InventorySlot>(); // item slots first, then empty rows
	InputAction _toggle;
	Inventory _inventory;   // the inventory being shown, while open
	InventorySlot _selected;
	bool _isOpen;
	int _closedFrame = -1;

	// The item selected in the list, or null if there is none.
	public ItemData SelectedItem => _selected != null ? _selected.Item : null;

	void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogError("InventoryMenu: there is already one in the scene, so this one does nothing.", this);
			enabled = false;
			return;
		}
		Instance = this;

		if (window == null || slotsContainer == null || slotPrefab == null)
		{
			Debug.LogError("InventoryMenu: assign the Window, the Slots Container and the Slot Prefab.", this);
			enabled = false;
			return;
		}
		if (window == gameObject)
			Debug.LogError("InventoryMenu: put this component on a parent of the window, not on the window itself. Hiding the window would stop this component too.", this);

		_toggle = InputSystem.actions.FindAction("Inventory");
		if (_toggle == null)
			Debug.LogError("InventoryMenu: there is no \"Inventory\" action in the input actions, so nothing opens the inventory.", this);

		// A template slot kept in the scene stays hidden; only its copies show.
		if (slotPrefab.gameObject.scene.IsValid())
			slotPrefab.gameObject.SetActive(false);

		window.SetActive(false);
		ShowDetails(null);
	}

	void OnDestroy()
	{
		if (_inventory != null)
			_inventory.Changed -= Refresh;
		if (Instance == this)
			Instance = null;
	}

	void Update()
	{
		// While paused the pause menu has the cursor and the input.
		if (PauseMenu.isMenuOpen)
			return;

		if (_isOpen && Player._isRespawning)
		{
			Close();
			return;
		}

		if (_toggle != null && _toggle.WasPressedThisFrame())
		{
			Toggle();
			return;
		}

		// The cursor is free while the inventory is open. This runs every frame because closing the
		// pause menu locks the cursor again.
		if (_isOpen && (Cursor.lockState != CursorLockMode.None || !Cursor.visible))
			SetCursorFree(true);
	}

	public void Toggle()
	{
		if (_isOpen)
			Close();
		else
			Open();
	}

	public void Open()
	{
		if (_isOpen || !enabled || GameState.InputBlocked || Player._isRespawning)
			return;

		_isOpen = true;
		_inventory = Inventory.Instance;
		if (_inventory != null)
			_inventory.Changed += Refresh;
		else
			Debug.LogWarning("InventoryMenu: the player has no Inventory, so there is nothing to show.", this);

		window.SetActive(true);
		Refresh();
		SetCursorFree(true);
	}

	public void Close()
	{
		if (!_isOpen)
			return;

		_isOpen = false;
		_closedFrame = Time.frameCount;
		if (_inventory != null)
			_inventory.Changed -= Refresh;
		_inventory = null;

		ClearSlots();
		window.SetActive(false);
		SetCursorFree(false); // back to play: the camera follows the mouse again
	}

	// Shows the item's name, description and icon in the details, or clears them for null.
	public void ShowDetails(ItemData item)
	{
		if (detailsName != null)
			detailsName.text = item != null ? item.DisplayName : "";
		if (detailsDescription != null)
			detailsDescription.text = item != null ? item.Description : "";
		if (detailsIcon != null)
		{
			Sprite sprite = item != null ? item.Icon : null;
			detailsIcon.sprite = sprite;
			detailsIcon.enabled = sprite != null;
		}
	}

	// Selects the slot's item: turns on the slot's highlight and shows the item in the details.
	public void Select(InventorySlot slot)
	{
		if (slot == null || slot == _selected || slot.Item == null || !_slots.Contains(slot))
			return;

		if (_selected != null)
			_selected.SetSelected(false);
		_selected = slot;
		slot.SetSelected(true);
		ShowDetails(slot.Item);
	}

	// Makes one slot per item the player carries, newest at the top, then empty rows up to Minimum
	// Rows. The item that was selected stays selected if the player still has it; otherwise the top
	// one is.
	void Refresh()
	{
		ItemData wasSelected = SelectedItem;
		ClearSlots();

		InventorySlot toSelect = null;
		if (_inventory != null)
		{
			// The inventory keeps items in the order the player got them, so go through it backwards.
			IReadOnlyList<Inventory.Entry> items = _inventory.Items;
			for (int i = items.Count - 1; i >= 0; i--)
			{
				InventorySlot slot = AddSlot(items[i].Item, items[i].Count);
				if (toSelect == null || items[i].Item == wasSelected)
					toSelect = slot;
			}
		}

		if (emptyMessage != null)
			emptyMessage.SetActive(_slots.Count == 0);
		while (_slots.Count < minimumRows)
			AddSlot(null, 0);

		if (toSelect == null)
		{
			ShowDetails(null);
			return;
		}
		Select(toSelect);
		// Give it the focus too, so a gamepad or the arrow keys can move through the list from there.
		if (EventSystem.current != null)
			EventSystem.current.SetSelectedGameObject(toSelect.gameObject);
	}

	InventorySlot AddSlot(ItemData item, int count)
	{
		InventorySlot slot = Instantiate(slotPrefab, slotsContainer);
		slot.gameObject.SetActive(true);
		slot.Show(this, item, count);
		_slots.Add(slot);
		return slot;
	}

	void ClearSlots()
	{
		EventSystem eventSystem = EventSystem.current;
		foreach (InventorySlot slot in _slots)
		{
			if (slot == null)
				continue;
			if (eventSystem != null && eventSystem.currentSelectedGameObject == slot.gameObject)
				eventSystem.SetSelectedGameObject(null);
			// Hide it now so the layout ignores it; Destroy only happens at the end of the frame.
			slot.gameObject.SetActive(false);
			Destroy(slot.gameObject);
		}
		_slots.Clear();
		_selected = null;
	}

	static void SetCursorFree(bool free)
	{
		Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
		Cursor.visible = free;
	}
}
