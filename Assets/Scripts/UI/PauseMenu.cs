using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PauseMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject optionsPanel;

    [Header("Sliders")]
    public Slider sensitivitySlider;
    public Slider volumeSlider;
    public Toggle autoReloadToggle;
    public TMP_Text sensitivityLabel;
    public TMP_Text volumeLabel;

    public static bool isAutoReloadEnabled = true;

    private const string AutoReloadPrefsKey = "AutoReloadPartial";
    private bool isOpen = false;
    public static bool isMenuOpen = false;

    private void Start()
    {
        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);

        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        volumeSlider.onValueChanged.AddListener(SetVolume);

        float savedSensitivity = PlayerPrefs.GetFloat("Sensitivity", 0.15f);
        float savedVolume = PlayerPrefs.GetFloat("Volume", 1f);

        sensitivitySlider.value = savedSensitivity;
        volumeSlider.value = savedVolume;
        AudioListener.volume = savedVolume;

        isAutoReloadEnabled = PlayerPrefs.GetInt(AutoReloadPrefsKey, 1) == 1;
        if (autoReloadToggle != null)
        {
            autoReloadToggle.isOn = isAutoReloadEnabled;
            autoReloadToggle.onValueChanged.AddListener(SetAutoReloadPartial);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (optionsPanel.activeSelf)
                CloseOptions();
            else
                ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        SetPaused(!isOpen);
    }

    private void SetPaused(bool paused)
    {
        isOpen = paused;
        isMenuOpen = paused;
        pausePanel.SetActive(paused);
        if (!paused)
            optionsPanel.SetActive(false);

        // A time scale of 0 stops everything that runs on scaled time: physics, the KCC player,
        // elevators and ziplines, NavMesh agents, Invoke and WaitForSeconds timers, animators,
        // particles and VFX. Update still runs, so scripts that read input still need to check
        // isMenuOpen.
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;

        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    // Covers leaving the scene while paused (Exit to Main Menu, scene reloads, stopping Play Mode).
    // Without this the time scale stays at 0 and the static flag stays set in the next scene.
    private void OnDestroy()
    {
        if (!isOpen)
            return;
        isMenuOpen = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    public void OpenOptions()
    {
        pausePanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void SetSensitivity(float value)
    {
        sensitivityLabel.text = value.ToString("F2");
        PlayerPrefs.SetFloat("Sensitivity", value);
        PlayerPrefs.Save();

        PlayerCamera cam = FindFirstObjectByType<PlayerCamera>();
        if (cam != null)
            cam.SetSensitivity(value);
    }

    public void SetVolume(float value)
    {
        PlayerPrefs.SetFloat("Volume", value);
        PlayerPrefs.Save();
        AudioListener.volume = value;
        volumeLabel.text = value.ToString("F2");
    }

    public void SetAutoReloadPartial(bool enabled)
    {
        isAutoReloadEnabled = enabled;
        PlayerPrefs.SetInt(AutoReloadPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void ClosePauseMenu()
    {
        SetPaused(false);
    }

    public void ExitToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}


