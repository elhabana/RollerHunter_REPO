using TMPro;
using UnityEngine;

public partial class ScoreManager : MonoBehaviour
{
    private const int KillScore = 10;
    private const int WaveScore = 100;

    public static ScoreManager instance;

    public TextMeshProUGUI scoreText;
    [SerializeField] private bool showScoreDuringGameplay = true;
    [SerializeField] private TextMeshProUGUI addedScoreText;
    [SerializeField] private float addedScoreVisibleDuration = 0.85f;
    [SerializeField] private float addedScoreRiseDistance = 35f;
    [SerializeField] private Color addedScoreColor = new Color(1f, 0.82f, 0.18f, 1f);

    public int enemiesKilled;
    public int wavesCompleted;

    private float survivalTime;
    private int currentScore;
    private int displayedScore = int.MinValue;
    private bool finalScoreSaved;
    private bool hasAppliedScoreTextVisibility;
    private bool scoreTextForcedHidden;
    private bool scoreSuppressedByWavePanel;
    private int lastScoredSurvivalSecond = int.MinValue;
    private CanvasGroup addedScoreCanvasGroup;
    private RectTransform addedScoreRectTransform;
    private Vector2 addedScoreStartPosition;
    private Coroutine addedScoreCoroutine;

    private void Awake()
    {
        instance = this;
        showScoreDuringGameplay = true;
        scoreSuppressedByWavePanel = UIWave.IsAnyWaveVisible;
        EnsureGameplayBinder();
        EnsureAddedScoreText();
        UpdateScoreTextVisibility();
    }

    private void OnEnable()
    {
        UIWave.WaveVisibilityChanged -= HandleWaveVisibilityChanged;
        UIWave.WaveVisibilityChanged += HandleWaveVisibilityChanged;
        HandleWaveVisibilityChanged(UIWave.IsAnyWaveVisible);
    }

    private void OnDisable()
    {
        UIWave.WaveVisibilityChanged -= HandleWaveVisibilityChanged;
    }

    private void Update()
    {
        if (finalScoreSaved)
            return;

        survivalTime += Time.deltaTime;
        RefreshScoreForCurrentState(false);
    }

    private void EnsureGameplayBinder()
    {
        if (GetComponent<ScoreGameplayBinder>() == null)
        {
            gameObject.AddComponent<ScoreGameplayBinder>();
        }
    }

    private void RefreshScoreForCurrentState(bool force)
    {
        int survivalSecond = Mathf.RoundToInt(survivalTime);

        if (!force && survivalSecond == lastScoredSurvivalSecond)
            return;

        lastScoredSurvivalSecond = survivalSecond;
        CalculateScore();
        RefreshScoreText();
    }
}
