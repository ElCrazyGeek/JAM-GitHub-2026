using UnityEngine;
using UnityEngine.SceneManagement;

public class ScripDeMAINMenu : MonoBehaviour
{
    [Header("Configuración de Escena")]
    [Tooltip("Nombre exacto de la escena del cruce (deja vacío para usar buildIndex + 1)")]
    public string gameSceneName = "";
    public CanvasFade canvasFade;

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
        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;

        if (canvasFade != null)
        {
            if (!string.IsNullOrEmpty(gameSceneName))
                canvasFade.FadeToSceneByName(gameSceneName);
            else
                canvasFade.FadeToSceneByIndex(nextIndex);
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(nextIndex);
        }
    }

    public void Salir()
    {
        Debug.Log("Salir del juego");
        Application.Quit();
    }
}