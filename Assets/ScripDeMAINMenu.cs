using UnityEngine;
using UnityEngine.SceneManagement;

public class ScripDeMAINMenu : MonoBehaviour
{
    [Header("Configuración de Escena")]
    [Tooltip("Nombre exacto de la escena del cruce (deja vacío para usar buildIndex + 1)")]
    public string gameSceneName = "";

    private void Start()
    {
        // Asegura que el tiempo y el audio estén activos al entrar al menú
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void Jugar()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (!string.IsNullOrEmpty(gameSceneName))
        {
            SceneManager.LoadScene(gameSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
    }

    public void Salir()
    {
        Debug.Log("Salir del juego");
        Application.Quit();
    }
}