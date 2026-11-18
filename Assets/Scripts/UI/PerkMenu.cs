using UnityEngine;

public class PerkMenu : MonoBehaviour
{
    public static PerkMenu Instance;
    
    public void SelectPerk0() => ClassMenu.Instance.SelectPerk(0);
    public void SelectPerk1() => ClassMenu.Instance.SelectPerk(1);
    public void SelectPerk2() => ClassMenu.Instance.SelectPerk(2);
    public void SelectPerk3() => ClassMenu.Instance.SelectPerk(3);
    public void SelectPerk4() => ClassMenu.Instance.SelectPerk(4);
    public void Back() => ClassMenu.Instance.Back();

    private void Awake() => Instance = this;

    private void Update()
    {
        if (!gameObject.activeSelf) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) ClassMenu.Instance.SelectPerk(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) ClassMenu.Instance.SelectPerk(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) ClassMenu.Instance.SelectPerk(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) ClassMenu.Instance.SelectPerk(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) ClassMenu.Instance.SelectPerk(4);

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Comma))
            ClassMenu.Instance.Back();
    }
}