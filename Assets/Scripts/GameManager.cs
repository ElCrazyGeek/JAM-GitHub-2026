using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Configuración del Turno")]
    public float shiftDurationSeconds = 300f; // 5 minutos
    public int startingScore = 20;
    public int targetScore = 150; // Meta para ganar el turno

    [Header("Reglas de Puntuación")]
    public int pointsPerSafeExit = 5;
    public int crashPenalty = 10;

    [Header("Interfaz (UI)")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI scoreText;
    public GameObject endShiftPanel;
    public TextMeshProUGUI finalSummaryText;

    private float remainingTime;
    private int currentScore;
    private int carsCleared;
    private int totalCrashes;
    private bool isShiftOver = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        remainingTime = shiftDurationSeconds;
        currentScore = startingScore;

        if (endShiftPanel != null)
            endShiftPanel.SetActive(false);

        UpdateUI();
    }

    private void Update()
    {
        if (isShiftOver) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            bool won = currentScore >= targetScore;
            EndShift(won, won ? "¡TURNO COMPLETADO!" : "¡SE ACABÓ EL TIEMPO! NO ALCANZASTE LA META");
        }

        UpdateTimerUI();
    }

    public void RegisterSafeExit()
    {
        if (isShiftOver) return;

        carsCleared++;
        currentScore += pointsPerSafeExit;
        UpdateUI();
    }

    public void RegisterCrash()
    {
        if (isShiftOver) return;

        totalCrashes++;
        currentScore -= crashPenalty;

        if (currentScore <= 0)
        {
            currentScore = 0;
            UpdateUI();
            EndShift(false, "¡DESPEDIDO! DEMASIADOS CHOQUES EN EL CRUCE");
            return;
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (scoreText != null)
        {
            bool goalReached = currentScore >= targetScore;
            scoreText.color = goalReached ? Color.green : Color.white;
            scoreText.text = goalReached
                ? $"PUNTOS: {currentScore} / {targetScore} (¡META LISTA!)"
                : $"PUNTOS: {currentScore} / {targetScore}";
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

    private void EndShift(bool victory, string headline)
    {
        isShiftOver = true;
        Time.timeScale = 0f;

        if (endShiftPanel != null)
            endShiftPanel.SetActive(true);

        if (finalSummaryText != null)
        {
            string statusColor = victory ? "#4CAF50" : "#F44336";
            finalSummaryText.text = $"<color={statusColor}><b>{headline}</b></color>\n\n" +
                                    $"Puntaje Final: {currentScore} / {targetScore}\n" +
                                    $"Autos cruzados: {carsCleared}\n" +
                                    $"Choques ocurridos: {totalCrashes}";
        }
    }

    public void RestartShift()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}