using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One row of the inventory list. The InventoryMenu makes a copy of the slot for each item, plus empty
// copies to fill the list up to its Minimum Rows. Clicking a slot, or moving to it with a gamepad or
// the arrow keys, selects its item: the menu shows the item's details and turns on this slot's
// Selected Highlight, which stays on until another item is selected.
//
// Put this on the slot prefab (or a hidden template in the scene). Make the slot a Button so it can
// be clicked and moved to with a gamepad or the arrow keys. Every part below is optional.
public class InventorySlot : MonoBehaviour, ISelectHandler, IPointerClickHandler
{
	[Tooltip("Shows the item's icon. Hidden if the item has none.")]
	[SerializeField] Image icon;
	[Tooltip("Shows the item's name.")]
	[SerializeField] TMP_Text nameText;
	[Tooltip("Shows how many the player has, like \"x3\". Hidden when there is just one.")]
	[SerializeField] TMP_Text countText;
	[Tooltip("Shown while this slot's item is the selected one, for example a lighter background behind the icon and name.")]
	[SerializeField] GameObject selectedHighlight;

	InventoryMenu _menu;

	// The item in this slot, or null for an empty row.
	public ItemData Item { get; private set; }

	// Fills in the slot for the item, or leaves it empty for null.
	public void Show(InventoryMenu menu, ItemData item, int count)
	{
		_menu = menu;
		Item = item;

		if (icon != null)
		{
			icon.sprite = item != null ? item.Icon : null;
			icon.enabled = icon.sprite != null;
		}
		if (nameText != null)
			nameText.text = item != null ? item.DisplayName : "";
		if (countText != null)
		{
			countText.text = $"x{count}";
			countText.gameObject.SetActive(item != null && count > 1);
		}

		// An empty row can't be clicked or moved to.
		if (TryGetComponent(out Selectable selectable))
			selectable.enabled = item != null;

		SetSelected(false);
	}

	public void SetSelected(bool selected)
	{
		if (selectedHighlight != null)
			selectedHighlight.SetActive(selected);
	}

	// Moved to with a gamepad or the arrow keys, or clicked (a Button is selected when clicked).
	public void OnSelect(BaseEventData eventData)
	{
		SelectInMenu();
	}

	// Clicked, for a slot that isn't a Button.
	public void OnPointerClick(PointerEventData eventData)
	{
		SelectInMenu();
	}

	void SelectInMenu()
	{
		if (_menu != null && Item != null)
			_menu.Select(this);
	}
}
