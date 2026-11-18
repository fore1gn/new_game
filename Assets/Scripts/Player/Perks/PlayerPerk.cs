using UnityEngine;

public class PlayerPerk : MonoBehaviour
{
    [SerializeField] private Perk equippedPerk;

    public void EquipPerk(Perk ability)
    {
        equippedPerk?.ClearPerk();
        equippedPerk = ability;
    }

    public void ClearCurrentPerk() => equippedPerk?.ClearPerk();

    private void Update()
    {
        if (ClassMenu.IsMenuOpen || PauseMenu.isMenuOpen) return;
        equippedPerk?.HandleInput(transform);
    }
}