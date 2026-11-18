using UnityEngine;
using UnityEngine.UI;

public class ControlPoint : MonoBehaviour
{
    [Header("Settings")]
    public float captureTime = 10f; // seconds to go from 100% to 0%
    
    [Header("UI")]
    public Slider progressSlider;
    
    [Header("Audio")]
    public AudioClip enterSound;
    public AudioClip exitSound;

    private float progress = 100f;
    private bool playerInside = false;
    //private int playersInside = 0 //use this line in multiplayer

    void Update()
    {
        if (playerInside && progress > 0f)
        {
            progress -= (100f / captureTime) * Time.deltaTime;
            progress = Mathf.Clamp(progress, 0f, 100f);

            if (progress <= 0f)
                OnCaptured();
        }
        else if (!playerInside && progress < 100f)
        {
            progress += (100f / captureTime) * Time.deltaTime;
            progress = Mathf.Clamp(progress, 0f, 100f);
        }

        if (progressSlider != null)
            progressSlider.value = progress / 100f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            playerInside = true;
            //playersInside++; //use this in multiplayer
            other.GetComponent<AudioSource>()?.PlayOneShot(enterSound);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            playerInside = false;
            //playersInside--; //use this in multiplayer
            other.GetComponent<AudioSource>()?.PlayOneShot(exitSound);
        }
    }

    private void OnCaptured()
    {
        Debug.Log("Control point captured!");
        //capture logic here
    }
}