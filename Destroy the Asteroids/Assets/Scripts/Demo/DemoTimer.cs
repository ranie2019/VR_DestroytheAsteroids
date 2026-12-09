using TMPro;
using UnityEngine;

public class DemoTimer : MonoBehaviour
{
    [SerializeField, Min(1f)] private float demoDuration = 300f;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private GameOver resultadoDaRodada;

    private float timeRemaining;
    private int lastDisplayedTime = -1;

    private void OnValidate()
    {
        demoDuration = Mathf.Max(1f, demoDuration);
    }

    private void Awake()
    {
        StopTimer();
    }

    public void StartTimer()
    {
#if DESTROY_ASTEROIDS_DEMO
        timeRemaining = demoDuration;
        lastDisplayedTime = -1;
        UpdateTimerUI();
        enabled = true;
#endif
    }

    public void StopTimer()
    {
        enabled = false;
        if (timerText != null) timerText.text = string.Empty;
    }

    private void Update()
    {
        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        if (timeRemaining > 0f)
        {
            UpdateTimerUI();
            return;
        }

        StopTimer();
        if (resultadoDaRodada != null) resultadoDaRodada.EncerrarPorTempo();
    }

    private void UpdateTimerUI()
    {
        int seconds = Mathf.CeilToInt(timeRemaining);
        if (timerText == null || seconds == lastDisplayedTime) return;

        lastDisplayedTime = seconds;
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
