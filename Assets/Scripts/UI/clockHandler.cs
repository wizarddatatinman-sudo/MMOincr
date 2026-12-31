using TMPro;
using UnityEngine;

public class clockHandler : MonoBehaviour
{
    [SerializeField] private gameClock clockRef;
    [SerializeField] private TMP_Text clockText;
    [SerializeField] private TMP_Text clockStateText;

    private void OnEnable()
    {
        if (clockRef == null) clockRef = FindObjectOfType<gameClock>();
        if (clockRef == null) return;
        clockRef.onTimeChanged += RefreshTime;
        clockRef.onClockStateChanged += RefreshState;
        Refresh();
    }

    private void Start() => Refresh();

    private void OnDisable()
    {
        if (clockRef == null) return;
        clockRef.onTimeChanged -= RefreshTime;
        clockRef.onClockStateChanged -= RefreshState;
    }

    private void Refresh()
    {
        if (clockRef == null) return;
        RefreshTime(clockRef.Day, clockRef.Hour, clockRef.Minute);
        RefreshState();
    }

    private void RefreshTime(int day, int hour, int minute)
    {
        if (clockText != null) clockText.text = $"Jour {day} — {hour:00}:{minute:00}";
    }

    private void RefreshState()
    {
        if (clockStateText != null)
            clockStateText.text = clockRef.IsPaused ? "Pause" : $"×{clockRef.SpeedMultiplier}";
    }
}
