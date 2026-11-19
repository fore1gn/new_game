using UnityEngine;
using TMPro;
    
public class PlayerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text maxSpeedText;
    [SerializeField] private TMP_Text ammoText;
    
    private float maxSpeed = -1;
    
    public void SetSpeed(float speed) 
    {
        speedText.text = speed.ToString("0.0");
        if (speed > maxSpeed) 
        {
            maxSpeed = speed;
            maxSpeedText.text = speed.ToString("0.0");
        }
    }
    public float GetMaxSpeed() 
    {
        return maxSpeed;
    }
    
    // Magazine weapons: rounds loaded / rounds carried in reserve.
    public void SetAmmo(int loaded, int reserve)
    {
        if (ammoText != null)
            ammoText.text = $"{loaded} / {reserve}";
    }

    // Weapons with no reserve.
    public void SetAmmo(int count)
    {
        if (ammoText != null)
            ammoText.text = count.ToString();
    }

    public void ClearAmmo()
    {
        if (ammoText != null)
            ammoText.text = "";
    }
}
