using UnityEngine;

// An item the player can carry, such as a key, a letter or a part. Make one with
// Assets > Create > Game > Item, then put it in an ItemPickup in the world.
//
// The asset is the item: two pickups with the same asset stack in the inventory, and other scripts
// can check for it with Inventory.Instance.Has(item).
[CreateAssetMenu(fileName = "New Item", menuName = "Game/Item")]
public class ItemData : ScriptableObject
{
	[Tooltip("The name shown in the inventory and in the pickup prompt. If empty, the asset's name.")]
	[SerializeField] string displayName;
	[Tooltip("Shown in the inventory when the item is selected.")]
	[SerializeField, TextArea(2, 6)] string description;
	[Tooltip("Optional. Shown in the inventory.")]
	[SerializeField] Sprite icon;
	[Tooltip("Once the player has it, it never leaves the inventory: Inventory.Remove refuses to take it away.")]
	[SerializeField] bool permanent;

	public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
	public string Description => description;
	public Sprite Icon => icon;
	public bool Permanent => permanent;
}
