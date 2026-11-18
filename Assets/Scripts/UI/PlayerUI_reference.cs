using UnityEngine;

public class PlayerUIReference : MonoBehaviour
{
    public GameObject playerUI;
    
    private void Start()
    {
        if (ClassMenu.Instance != null)
        {
            ClassMenu.Instance.SetPlayerUI(playerUI);
        }
    }
}
