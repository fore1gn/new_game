using UnityEngine;

// Ground item that refills the player's reserve of one ammo type on touch.
// If the reserve can't take it all, the rest stays on the ground for later.
// Needs a trigger collider; the player root's kinematic Rigidbody makes the trigger fire.
[RequireComponent(typeof(Collider))]
public class AmmoPickup : MonoBehaviour
{
    [SerializeField] private AmmoType ammoType;
    [SerializeField] private int amount = 5;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private float pickupVolume = 1f;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        AmmoInventory inventory = other.GetComponentInParent<AmmoInventory>();
        if (inventory == null) return;

        int added = inventory.Add(ammoType, amount);
        if (added == 0) return; // already full

        amount -= added;

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);

        if (amount <= 0)
            Destroy(gameObject);
    }
}
