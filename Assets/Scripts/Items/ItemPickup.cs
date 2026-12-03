using UnityEngine;

// An item lying in the world. Looking at it from close by shows the interaction prompt (for example
// "[E] Pick up"), and pressing Interact puts it in the player's Inventory and removes it from the
// world. How close is the PlayerInteractor's Reach, on the player.
//
// Put this on the item's object, which needs a collider (on it or a child) for the player to aim at,
// and assign the item it gives.
public class ItemPickup : MonoBehaviour, IInteractable
{
	[Tooltip("The item the player gets. Make one with Assets > Create > Game > Item.")]
	[SerializeField] ItemData item;
	[Tooltip("How many of the item the player gets.")]
	[SerializeField, Min(1)] int count = 1;
	[Tooltip("What the interaction prompt says pressing Interact does.")]
	[SerializeField] string prompt = "Pick up";

	[Header("Sound")]
	[Tooltip("Optional. Played where the item was when it's picked up.")]
	[SerializeField] AudioClip pickupSound;
	[SerializeField, Range(0f, 1f)] float pickupVolume = 1f;

	public string InteractionPrompt => prompt;

	void Awake()
	{
		if (item == null)
			Debug.LogError("ItemPickup: no item assigned, so there is nothing to pick up.", this);
		if (GetComponentInChildren<Collider>() == null)
			Debug.LogError("ItemPickup: no collider on the item or its children, so the player can't aim at it.", this);
	}

	public void Interact()
	{
		if (item == null)
			return;
		if (Inventory.Instance == null)
		{
			Debug.LogError("ItemPickup: the player has no Inventory to put the item in.", this);
			return;
		}

		Inventory.Instance.Add(item, count);
		if (pickupSound != null)
			AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);
		Destroy(gameObject);
	}
}
