using System;
using System.Collections.Generic;
using UnityEngine;

// What the player carries. ItemPickup adds to it and the InventoryMenu shows it. Other scripts reach
// it through Inventory.Instance, for example to check Has(item) or to take an item away with Remove.
//
// Put this on the player. Items listed in the player prefab are what the player starts with, and in
// Play Mode the list shows what they are carrying. Like the player, it lasts until the scene reloads.
public class Inventory : MonoBehaviour
{
	// The player's inventory, or null before the player has spawned.
	public static Inventory Instance { get; private set; }

	// Called whenever items are added or taken away.
	public event Action Changed;

	[Tooltip("What the player carries, in the order they got it. Items listed here in the prefab are what the player starts with.")]
	[SerializeField] List<Entry> items = new List<Entry>();

	public IReadOnlyList<Entry> Items => items;

	void Awake()
	{
		// The newest player wins: a new player can be spawned before the old one is gone.
		Instance = this;
		items.RemoveAll(entry => entry == null || entry.Item == null || entry.Count < 1);
	}

	void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	public void Add(ItemData item, int count = 1)
	{
		if (item == null || count < 1)
			return;

		Entry entry = Find(item);
		if (entry != null)
			entry.Count += count;
		else
			items.Add(new Entry(item, count));
		Changed?.Invoke();
	}

	// Takes count of the item away. Returns false, and takes nothing, if the player has fewer than that
	// or the item is permanent.
	public bool Remove(ItemData item, int count = 1)
	{
		Entry entry = Find(item);
		if (entry == null || count < 1 || entry.Count < count || item.Permanent)
			return false;

		entry.Count -= count;
		if (entry.Count == 0)
			items.Remove(entry);
		Changed?.Invoke();
		return true;
	}

	public int CountOf(ItemData item)
	{
		Entry entry = Find(item);
		return entry != null ? entry.Count : 0;
	}

	public bool Has(ItemData item, int count = 1)
	{
		return item != null && CountOf(item) >= count;
	}

	Entry Find(ItemData item)
	{
		return item != null ? items.Find(entry => entry.Item == item) : null;
	}

	// One kind of item and how many of it the player has.
	[Serializable]
	public class Entry
	{
		[SerializeField] ItemData item;
		[SerializeField, Min(1)] int count = 1;

		public Entry(ItemData item, int count)
		{
			this.item = item;
			this.count = count;
		}

		public ItemData Item => item;
		public int Count { get => count; internal set => count = value; }
	}
}
