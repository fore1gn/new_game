using UnityEngine;

public class ClassMenu : MonoBehaviour
{
    [Header("UI")]
    public GameObject classMenu;
    public GameObject perkMenu; // new
    private GameObject playerUI;
    public static ClassMenu Instance;

    [Header("Characters")]
    public GameObject rocketCharacter;
    public GameObject grenadeCharacter;
    public GameObject revolverCharacter;
    public GameObject shotgunCharacter;
    public GameObject manoCharacter;

    [Header("Perk Prefabs")]
    public GameObject[] PerkPrefabs;

    public static bool IsMenuOpen = false;
    private GameObject pendingCharacter;

    private void Awake() => Instance = this;

    private void Start()
    {
        classMenu.SetActive(false);
        perkMenu.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Comma))
            ToggleClassMenu();

        if (IsMenuOpen && !perkMenu.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectClass(rocketCharacter);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectClass(grenadeCharacter);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectClass(revolverCharacter);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectClass(shotgunCharacter);
            if (Input.GetKeyDown(KeyCode.Alpha5)) SelectClass(manoCharacter);
        }
    }

    private void ToggleClassMenu()
    {
        classMenu.SetActive(!classMenu.activeSelf);
        IsMenuOpen = classMenu.activeSelf;
        if (playerUI != null) playerUI.SetActive(!classMenu.activeSelf);
        Cursor.lockState = IsMenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = IsMenuOpen;
    }

    private void SelectClass(GameObject character)
    {
        pendingCharacter = character;
        classMenu.SetActive(false);
        perkMenu.SetActive(true);
    }

    public void SelectPerk(int index)
    {
        CleanupCurrentPlayer();

        if (PlayerSpawner.Instance != null && pendingCharacter != null)
            PlayerSpawner.Instance.SpawnPlayer(pendingCharacter);

        PlayerPerk PlayerPerk = FindFirstObjectByType<PlayerPerk>();
        if (PlayerPerk != null && index >= 0 && index < PerkPrefabs.Length)
        {
            Perk instance = Instantiate(PerkPrefabs[index], PlayerPerk.transform).GetComponent<Perk>();
            PlayerPerk.EquipPerk(instance);
        }

        CloseMenu();
    }

    private void CleanupCurrentPlayer()
    {
        PlayerPerk PlayerPerk = FindFirstObjectByType<PlayerPerk>();
        PlayerPerk?.ClearCurrentPerk();
    }

    private void CloseMenu()
    {
        classMenu.SetActive(false);
        perkMenu.SetActive(false);
        IsMenuOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (playerUI != null) playerUI.SetActive(true);
    }

    public void Back()
    {
        perkMenu.SetActive(false);
        classMenu.SetActive(true);
    }

    public void SetPlayerUI(GameObject ui) => playerUI = ui;
}