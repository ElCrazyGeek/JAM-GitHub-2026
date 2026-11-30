using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Configuración del Turno")]
    public float shiftDurationSeconds = 180f;
    public int startingScore = 20;
    public int targetScore = 80;

    [Header("Reglas de Puntuación y Racha")]
    public int pointsPerSafeExit = 5;
    public int crashPenalty = 10;
    [Tooltip("Segundos máximos entre choques para que cuenten como choque en cadena (potencia x2)")]
    public float crashChainWindow = 10f;
    public int waitPenalty = 2;
    public int carsPerMultiplierStep = 3;
    public int maxMultiplier = 5;

    private int crashChainCount = 0;
    private float lastCrashTime = -999f;

    [Header("HUD en Partida")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI scoreText;
    [Tooltip("Texto extra debajo para mostrar el multiplicador (x2) o alerta de ¡CHOQUE!")]
    public TextMeshProUGUI comboStatusText;

    [Header("Efecto Visual (Brillo y Salto)")]
    public Color normalScoreColor = Color.white;
    public Color goalReachedColor = new Color(0.3f, 1f, 0.4f);
    public Color scoreGlowColor = new Color(1f, 0.92f, 0.25f); // Amarillo dorado brillante
    public Color crashGlowColor = new Color(1f, 0.2f, 0.2f);  // Rojo intenso
    public float popScaleMultiplier = 1.28f;
    public float feedbackDuration = 0.45f;

    [Header("Audio de Puntos y Choques")]
    public AudioClip buttonClickClip;
    public AudioClip pointEarnedClip; // Sonido tipo moneda / campanita
    public AudioClip crashAlertClip;  // Sonido grave / bocina de error
    public AudioMixerGroup uiAudioGroup;
    [Range(0f, 1f)] public float buttonVolume = 0.8f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;

    [Header("Paneles de Menú")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;
    public GameObject pausePanel;
    public GameObject firstTimeRulesPanel;

    [Header("Escenas")]
    public string mainMenuSceneName = "MenuMain";

    [Header("Transición")]
    public CanvasFade canvasFade;

    private float remainingTime;
    private int currentScore;
    private int currentStreak = 0;
    private int currentMultiplier = 1;
    private bool isShiftOver = false;
    private bool isPaused = false;
    private bool isShowingRules = false;
    private const string RulesSeenKey = "ReglasVistas_v1";

    private AudioSource uiAudioSource;
    private Coroutine scoreFeedbackRoutine;
    private Coroutine statusTextRoutine;
    private Vector3 baseScoreScale = Vector3.one;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.playOnAwake = false;
        uiAudioSource.spatialBlend = 0f;
        uiAudioSource.ignoreListenerPause = true;
        uiAudioSource.outputAudioMixerGroup = uiAudioGroup;

        if (scoreText != null)
            baseScoreScale = scoreText.transform.localScale;
    }

    private void Start()
    {
        isShiftOver = false;
        isPaused = false;
        remainingTime = shiftDurationSeconds;
        currentScore = startingScore;
        currentStreak = 0;
        currentMultiplier = 1;

        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);

        UpdateUI();
        UpdateComboText(false);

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
        if (isShowingRules) return;

        if (!isShiftOver && Input.GetKeyDown(KeyCode.Escape))
            TogglePause();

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
    // Puntos, Racha y Efectos de Dopamina
    // ---------------------------------------------------------

    public int RegisterSafeExit()
    {
        if (isShiftOver) return 0;

        currentStreak++;
        int previousMultiplier = currentMultiplier;
        currentMultiplier = Mathf.Clamp(1 + (currentStreak / Mathf.Max(1, carsPerMultiplierStep)), 1, maxMultiplier);

        int pointsGained = pointsPerSafeExit * currentMultiplier;
        currentScore += pointsGained;

        UpdateUI();

        if (uiAudioSource != null && pointEarnedClip != null)
        {
            uiAudioSource.pitch = Mathf.Min(1.6f, 0.95f + (currentMultiplier - 1) * 0.12f + (currentStreak % carsPerMultiplierStep) * 0.04f);
            uiAudioSource.PlayOneShot(pointEarnedClip, sfxVolume);
        }

        TriggerScoreFeedback(scoreGlowColor);

        string bonusMsg = currentMultiplier > previousMultiplier
            ? $"¡RACHA x{currentMultiplier}! (+{pointsGained})"
            : $"+{pointsGained} PTS" + (currentMultiplier > 1 ? $"  [x{currentMultiplier}]" : "");
        ShowTemporaryStatus(bonusMsg, scoreGlowColor);

        return pointsGained;
    }

    public int RegisterCrash()
    {
        if (isShiftOver) return 0;

        // Reiniciar racha positiva de aciertos
        currentStreak = 0;
        currentMultiplier = 1;

        // Calcular potencia si hubo otro choque reciente dentro de la ventana de cadena
        if (Time.time - lastCrashTime <= crashChainWindow)
            crashChainCount++;
        else
            crashChainCount = 1;

        lastCrashTime = Time.time;

        // Potencia: 10 * 2^(n-1) -> 1er choque = 10, 2do = 20 (30 total), 3ro = 40 (70 total)...
        int penalty = crashPenalty * (1 << (crashChainCount - 1));
        currentScore -= penalty;

        if (uiAudioSource != null && crashAlertClip != null)
        {
            uiAudioSource.pitch = Mathf.Max(0.65f, 0.95f - (crashChainCount - 1) * 0.1f);
            uiAudioSource.PlayOneShot(crashAlertClip, sfxVolume);
        }

        if (currentScore <= 0)
        {
            currentScore = 0;
            UpdateUI();
            TriggerEndGame(false);
            return penalty;
        }

        UpdateUI();
        TriggerScoreFeedback(crashGlowColor);

        string alertMsg = crashChainCount > 1
            ? $"¡CHOQUE EN CADENA x{crashChainCount}! -{penalty} PTS"
            : $"¡CHOQUE! -{penalty} PTS";
        ShowTemporaryStatus(alertMsg, crashGlowColor);

        return penalty;
    }

    public void RegisterWaitPenalty(Vector3 carPosition, int penaltyAmount, bool snapped)
    {
        if (isShiftOver) return;

        currentScore -= penaltyAmount;

        if (currentScore <= 0)
        {
            currentScore = 0;
            UpdateUI();
            TriggerEndGame(false);
            return;
        }

        UpdateUI();
        TriggerScoreFeedback(crashGlowColor);

        string label = snapped
            ? $"¡SIN PACIENCIA! -{penaltyAmount}"
            : $"-{penaltyAmount} ESPERA";
        Color tagColor = snapped ? crashGlowColor : new Color(1f, 0.55f, 0.15f);

        SpawnFloatingText(carPosition, label, tagColor);
    }
    private void TriggerScoreFeedback(Color flashColor)
    {
        if (scoreText == null) return;
        if (scoreFeedbackRoutine != null) StopCoroutine(scoreFeedbackRoutine);
        scoreFeedbackRoutine = StartCoroutine(AnimateScoreGlowAndPop(flashColor));
    }

    private IEnumerator AnimateScoreGlowAndPop(Color flashColor)
    {
        Color restingColor = currentScore >= targetScore ? goalReachedColor : normalScoreColor;
        float elapsed = 0f;

        while (elapsed < feedbackDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / feedbackDuration;
            float pulse = Mathf.Sin(t * Mathf.PI); // Sube rápido y regresa suave

            scoreText.color = Color.Lerp(restingColor, flashColor, pulse);
            scoreText.transform.localScale = Vector3.Lerp(baseScoreScale, baseScoreScale * popScaleMultiplier, pulse);
            yield return null;
        }

        scoreText.color = restingColor;
        scoreText.transform.localScale = baseScoreScale;
        scoreFeedbackRoutine = null;
    }

    private void ShowTemporaryStatus(string message, Color color)
    {
        if (comboStatusText == null) return;
        if (statusTextRoutine != null) StopCoroutine(statusTextRoutine);
        statusTextRoutine = StartCoroutine(AnimateStatusBanner(message, color));
    }

    private IEnumerator AnimateStatusBanner(string message, Color color)
    {
        comboStatusText.gameObject.SetActive(true);
        comboStatusText.text = message;
        comboStatusText.color = color;

        yield return new WaitForSecondsRealtime(1.6f);

        // Al terminar el aviso temporal, vuelve a mostrar el multiplicador activo si es > 1
        UpdateComboText(false);
        statusTextRoutine = null;
    }

    private void UpdateComboText(bool forceHide)
    {
        if (comboStatusText == null) return;

        if (forceHide || currentMultiplier <= 1)
        {
            comboStatusText.text = "";
        }
        else
        {
            comboStatusText.color = scoreGlowColor;
            comboStatusText.text = $"RACHA x{currentMultiplier}";
        }
    }

    // ---------------------------------------------------------
    // Control de Menús y Flujo
    // ---------------------------------------------------------

    private void TriggerEndGame(bool victory)
    {
        isShiftOver = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (pausePanel != null) pausePanel.SetActive(false);

        if (victory && victoryPanel != null)
            victoryPanel.SetActive(true);
        else if (!victory && defeatPanel != null)
            defeatPanel.SetActive(true);
    }

    public void TogglePause()
    {
        if (isShiftOver) return;
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        AudioListener.pause = isPaused;
        if (pausePanel != null) pausePanel.SetActive(isPaused);
    }

    public void ResumeGame()
    {
        if (isShiftOver) return;
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void RestartGame()
    {
        if (canvasFade != null)
            canvasFade.FadeToSceneByIndex(SceneManager.GetActiveScene().buildIndex);
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void GoToMainMenu()
    {
        if (canvasFade != null)
            canvasFade.FadeToSceneByName(mainMenuSceneName);
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    public void CloseFirstTimeRules()
    {
        isShowingRules = false;
        PlayerPrefs.SetInt(RulesSeenKey, 1);
        PlayerPrefs.Save();
        if (firstTimeRulesPanel != null) firstTimeRulesPanel.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    public void PlayButtonClick()
    {
        if (uiAudioSource != null && buttonClickClip != null)
        {
            uiAudioSource.pitch = 1f;
            uiAudioSource.PlayOneShot(buttonClickClip, buttonVolume);
        }
    }

    private void UpdateUI()
    {
        if (scoreText != null)
        {
            scoreText.color = currentScore >= targetScore ? goalReachedColor : normalScoreColor;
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

    public void SpawnFloatingText(Vector3 worldPosition, string text, Color color)
    {
        GameObject floatObj = new GameObject("FloatingScoreText");
        floatObj.transform.position = worldPosition + Vector3.up * 3.2f;

        TextMeshPro tmp = floatObj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.color = color;
        tmp.fontSize = 8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = Color.black;

        StartCoroutine(AnimateFloatingText(floatObj, tmp));
    }

    private IEnumerator AnimateFloatingText(GameObject obj, TextMeshPro tmp)
    {
        float duration = 1.1f;
        float elapsed = 0f;
        Vector3 startPos = obj.transform.position;
        Color startColor = tmp.color;

        while (elapsed < duration && obj != null)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Sube suavemente en Y y mira siempre a la cámara activa
            obj.transform.position = startPos + Vector3.up * (t * 2.5f);
            if (Camera.main != null)
                obj.transform.rotation = Camera.main.transform.rotation;

            // Se desvanece en la segunda mitad del recorrido
            Color c = startColor;
            c.a = Mathf.Lerp(1f, 0f, Mathf.Clamp01((t - 0.3f) / 0.7f));
            tmp.color = c;

            yield return null;
        }

        if (obj != null)
            Destroy(obj);
    }
}