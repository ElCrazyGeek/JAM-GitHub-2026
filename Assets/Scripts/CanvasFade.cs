using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CanvasFade : MonoBehaviour
{
    [Header("Imagen Negra del Canvas")]
    public Image blackPanel;
    public float fadeDuration = 0.45f;

    private bool isFading = false;

    private void Start()
    {
        // Al iniciar cualquier escena, empieza en negro y se aclara solo
        if (blackPanel != null)
        {
            blackPanel.gameObject.SetActive(true);
            blackPanel.raycastTarget = false;
            StartCoroutine(Fade(1f, 0f));
        }
    }

    public void FadeToSceneByName(string sceneName)
    {
        if (isFading) return;
        StartCoroutine(FadeAndLoadName(sceneName));
    }

    public void FadeToSceneByIndex(int buildIndex)
    {
        if (isFading) return;
        StartCoroutine(FadeAndLoadIndex(buildIndex));
    }

    private IEnumerator FadeAndLoadName(string sceneName)
    {
        isFading = true;
        yield return StartCoroutine(Fade(0f, 1f));

        Time.timeScale = 1f;
        AudioListener.pause = false;

        // Si el nombre existe en Build Settings lo carga; si no, carga el índice 0 (Menú)
        if (Application.CanStreamedLevelBeLoaded(sceneName))
            SceneManager.LoadScene(sceneName);
        else
            SceneManager.LoadScene(0);
    }

    private IEnumerator FadeAndLoadIndex(int buildIndex)
    {
        isFading = true;
        yield return StartCoroutine(Fade(0f, 1f));

        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(buildIndex);
    }

    private IEnumerator Fade(float startAlpha, float endAlpha)
    {
        if (blackPanel == null) yield break;

        blackPanel.raycastTarget = true;
        float elapsed = 0f;
        Color c = blackPanel.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(elapsed / fadeDuration));
            blackPanel.color = c;
            yield return null;
        }

        c.a = endAlpha;
        blackPanel.color = c;

        if (endAlpha <= 0.01f)
            blackPanel.raycastTarget = false;
    }
}