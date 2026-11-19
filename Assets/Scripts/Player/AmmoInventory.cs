using UnityEngine;

// Saved by number in prefabs/scenes: add new types at the end, don't reorder.
public enum AmmoType
{
    Rocket,
    Grenade,
    Shell,
}

// Reserve ammo the player carries, per type. Rounds loaded in a weapon's magazine aren't counted here.
// Weapons reload from this; AmmoPickup adds to it. Lives on the player root so it stays reachable
// while weapon objects are disabled.
public class AmmoInventory : MonoBehaviour
{
    [System.Serializable]
    public class AmmoSlot
    {
        public AmmoType type;
        [Tooltip("Starting amount. Changes at runtime.")]
        public int amount;
        [Tooltip("Most the player can carry.")]
        public int max;
    }

    // A type with no slot here can't be carried: pickups of it are left on the ground.
    [SerializeField] private AmmoSlot[] ammo;

    public int Get(AmmoType type)
    {
        AmmoSlot slot = Find(type);
        return slot != null ? slot.amount : 0;
    }

    // Adds up to the type's max. Returns how many were added.
    public int Add(AmmoType type, int count)
    {
        AmmoSlot slot = Find(type);
        if (slot == null) return 0;

        int added = Mathf.Clamp(slot.max - slot.amount, 0, count);
        slot.amount += added;
        return added;
    }

    // Removes up to count. Returns how many were removed.
    public int Take(AmmoType type, int count)
    {
        AmmoSlot slot = Find(type);
        if (slot == null) return 0;

        int taken = Mathf.Clamp(slot.amount, 0, count);
        slot.amount -= taken;
        return taken;
    }

    private AmmoSlot Find(AmmoType type)
    {
        foreach (AmmoSlot slot in ammo)
        {
            if (slot.type == type)
                return slot;
        }
        return null;
    }
}
