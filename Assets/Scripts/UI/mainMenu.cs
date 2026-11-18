using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Unity.VectorGraphics;
using UnityEngine.SceneManagement;

public class mainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void Settings() {
        
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
