using UnityEngine;

// Keys 1..N equip the matching weapon. Only the equipped weapon object is active,
// so each weapon script only reads input while it's held.
public class WeaponSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class WeaponSlot
    {
        public GameObject weapon;
        public float viewmodelFov = 70f;
        public float groundAccel = 100f;
        public float airAccel = 40f;
    }

    [SerializeField] private WeaponSlot[] weapons;
    [SerializeField] private Camera viewmodelCamera;

    private Player player;
    private PlayerUI playerUI;
    private int current = -1;
    private Mano_Character currentMelee; // the equipped weapon's melee script, if it has one

    private void Awake()
    {
        player = GetComponent<Player>();
        playerUI = GetComponentInChildren<PlayerUI>(true);

        foreach (WeaponSlot slot in weapons)
            slot.weapon.SetActive(false);

        Equip(0);
    }

    private void Update()
    {
        if (GameState.InputBlocked || Player._isRespawning) return;
        if (currentMelee != null && currentMelee.IsAttacking) return; // no switching mid-swing

        for (int i = 0; i < weapons.Length; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                Equip(i);
        }
    }

    private void Equip(int index)
    {
        if (index == current) return;

        if (current >= 0)
            weapons[current].weapon.SetActive(false);
        current = index;

        WeaponSlot slot = weapons[index];
        playerUI.ClearAmmo(); // weapons with ammo write it back themselves
        slot.weapon.SetActive(true);
        currentMelee = slot.weapon.GetComponent<Mano_Character>();

        viewmodelCamera.fieldOfView = slot.viewmodelFov;
        player.groundAccel = slot.groundAccel;
        player.airAccel = slot.airAccel;
    }
}
