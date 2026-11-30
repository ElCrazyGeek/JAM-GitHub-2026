using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio; // <--- Asegúrate de tener esta línea arriba
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Configuración del Turno")]
    public float shiftDurationSeconds = 180f;
    public int startingScore = 20;
    public int targetScore = 80;

    [Header("Reglas de Puntuación")]
    public int pointsPerSafeExit = 5;
    public int crashPenalty = 10;

    [Header("HUD en Partida")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI scoreText;

    [Header("Paneles de Menú")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;
    public GameObject pausePanel;
    public GameObject firstTimeRulesPanel; // <--- Arrastra aquí tu panel de reglas iniciales

    private bool isShowingRules = false;
    private const string RulesSeenKey = "ReglasVistas_v1";

    [Header("Escenas")]
    [Tooltip("Nombre exacto de tu escena del menú principal")]
    public string mainMenuSceneName = "MenuPrincipal";

    [Header("Audio de Interfaz (UI)")]
    public AudioClip buttonClickClip;
    public AudioMixerGroup uiAudioGroup; // Arrastra 'UI_Ambient' de MainMixer
    [Range(0f, 1f)] public float buttonVolume = 0.8f;

    private AudioSource uiAudioSource;

    private float remainingTime;
    private int currentScore;
    private bool isShiftOver = false;
    private bool isPaused = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Crear un AudioSource 2D que ignore la pausa global
        uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.playOnAwake = false;
        uiAudioSource.spatialBlend = 0f; // 0 = 2D puro (se escucha igual en todas las cámaras)
        uiAudioSource.ignoreListenerPause = true; // <--- CLAVE: suena aunque AudioListener.pause sea true
        uiAudioSource.outputAudioMixerGroup = uiAudioGroup;
    }

    private void Start()
    {
        isShiftOver = false;
        isPaused = false;
        remainingTime = shiftDurationSeconds;
        currentScore = startingScore;

        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);

        UpdateUI();

        // Revisar si es la primera vez que entra a jugar (0 = no lo ha visto, 1 = ya lo vio)
        bool hasSeenRules = PlayerPrefs.GetInt(RulesSeenKey, 0) == 1;

        if (!hasSeenRules && firstTimeRulesPanel != null)
        {
            isShowingRules = true;
            firstTimeRulesPanel.SetActive(true);
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        else
        {
            if (firstTimeRulesPanel != null) firstTimeRulesPanel.SetActive(false);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }

    private void Update()
    {
        // No permitir pausar ni avanzar el reloj mientras lee las reglas iniciales
        if (isShowingRules) return;

        if (!isShiftOver && Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }

        if (isShiftOver || isPaused) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateTimerUI();
            TriggerEndGame(currentScore >= targetScore);
            return;
        }

        UpdateTimerUI();
    }

    // ---------------------------------------------------------
    // Puntuación y Condiciones de Fin
    // ---------------------------------------------------------

    public void RegisterSafeExit()
    {
        if (isShiftOver) return;
        currentScore += pointsPerSafeExit;
        UpdateUI();
    }

    public void RegisterCrash()
    {
        if (isShiftOver) return;
        currentScore -= crashPenalty;

        if (currentScore <= 0)
        {
            currentScore = 0;
            UpdateUI();
            TriggerEndGame(false); // Derrota inmediata al llegar a 0
            return;
        }

        UpdateUI();
    }

    private void TriggerEndGame(bool victory)
    {
        isShiftOver = true;
        Time.timeScale = 0f;
        AudioListener.pause = true; // Pausa toda la música y motores al ganar o perder

        if (pausePanel != null) pausePanel.SetActive(false);

        if (victory && victoryPanel != null)
            victoryPanel.SetActive(true);
        else if (!victory && defeatPanel != null)
            defeatPanel.SetActive(true);
    }

    // ---------------------------------------------------------
    // Funciones Públicas para los Botones (OnClick)
    // ---------------------------------------------------------

    public void TogglePause()
    {
        if (isShiftOver) return;

        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        AudioListener.pause = isPaused; // Pausa o reanuda todos los AudioSources 3D

        if (pausePanel != null)
            pausePanel.SetActive(isPaused);
    }

    public void ResumeGame()
    {
        if (isShiftOver) return;

        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Obligatorio restaurar antes de recargar escena
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ---------------------------------------------------------
    // Actualización de Textos
    // ---------------------------------------------------------

    private void UpdateUI()
    {
        if (scoreText != null)
        {
            bool goalReached = currentScore >= targetScore;
            scoreText.color = goalReached ? Color.green : Color.white;
            scoreText.text = $"PUNTOS: {currentScore} / {targetScore}";
        }
        UpdateTimerUI();
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;
        int minutes = Mathf.FloorToInt(remainingTime / 60f);
        int seconds = Mathf.FloorToInt(remainingTime % 60f);
        timerText.text = $"TURNO: {minutes:00}:{seconds:00}";
    }

    public void PlayButtonClick()
    {
        if (uiAudioSource != null && buttonClickClip != null)
        {
            uiAudioSource.PlayOneShot(buttonClickClip, buttonVolume);
        }
    }

    public void CloseFirstTimeRules()
    {
        isShowingRules = false;
        PlayerPrefs.SetInt(RulesSeenKey, 1);
        PlayerPrefs.Save(); // Guarda el registro permanentemente

        if (firstTimeRulesPanel != null)
            firstTimeRulesPanel.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}