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
    
    public void SetAmmo(int current)
    {
        ammoText.text = current.ToString();
    }
    
    public void ClearAmmo()
    {
        if (ammoText != null)
            ammoText.text = "";
    }

    public void UpdateAmmo(int current)
    {
        if (ammoText != null)
        {
                ammoText.text = current.ToString();
        }
    }
}
