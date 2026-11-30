using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FirstTimeTutorialSlides : MonoBehaviour
{
    [System.Serializable]
    public class TutorialPage
    {
        public string title;
        [TextArea(3, 8)]
        public string bodyText;
        public Sprite illustration; // Opcional: imagen o ícono de ejemplo para esta página
    }

    [Header("Páginas del Tutorial")]
    public List<TutorialPage> pages = new List<TutorialPage>();

    [Header("Elementos de UI")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;
    public TextMeshProUGUI pageCounterText;
    public Image illustrationImage;

    [Header("Botones de Navegación")]
    public Button prevButton;
    public Button nextButton;
    public Button startGameButton; // El botón final "¡Empezar Turno!"

    private int currentPageIndex = 0;

    private void OnEnable()
    {
        currentPageIndex = 0;
        RefreshPage();
    }

    public void NextPage()
    {
        if (currentPageIndex < pages.Count - 1)
        {
            currentPageIndex++;
            RefreshPage();
        }
    }

    public void PreviousPage()
    {
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            RefreshPage();
        }
    }

    private void RefreshPage()
    {
        if (pages == null || pages.Count == 0) return;

        TutorialPage page = pages[currentPageIndex];

        if (titleText != null)
            titleText.text = page.title;

        if (bodyText != null)
            bodyText.text = page.bodyText;

        if (pageCounterText != null)
            pageCounterText.text = $"{currentPageIndex + 1} / {pages.Count}";

        if (illustrationImage != null)
        {
            if (page.illustration != null)
            {
                illustrationImage.gameObject.SetActive(true);
                illustrationImage.sprite = page.illustration;
            }
            else
            {
                illustrationImage.gameObject.SetActive(false);
            }
        }

        // Control de visibilidad de botones según la página actual
        bool isFirst = currentPageIndex == 0;
        bool isLast = currentPageIndex == pages.Count - 1;

        if (prevButton != null)
            prevButton.gameObject.SetActive(!isFirst);

        if (nextButton != null)
            nextButton.gameObject.SetActive(!isLast);

        if (startGameButton != null)
            startGameButton.gameObject.SetActive(isLast);
    }
}