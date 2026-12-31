using System;
using UnityEngine;

// Recovered API from the November prototype specs; implementation reconstructed.
public class gameClock : MonoBehaviour
{
    private const double SecondsPerDay = 86400d;
    [SerializeField, Min(0.1f)] private float realMinutesPerDay = 12f;
    [SerializeField, Range(0, 23)] private int startHour = 0;
    [SerializeField] private bool enableKeyboardShortcuts = true;
    [SerializeField] private bool isPaused;
    [SerializeField] private bool speedUp;
    private double totalSeconds;
    private bool initialized;

    // Legacy name/type retained for previous gathering/crafting scripts.
    public float TotalGameTime => (float)totalSeconds;
    public double TotalGameSeconds => totalSeconds;
    public long TotalGameMinutes => (long)Math.Floor(totalSeconds / 60d);
    public int Day => (int)(TotalGameMinutes / 1440L) + 1;
    public int Hour => (int)(TotalGameMinutes % 1440L / 60L);
    public int Minute => (int)(TotalGameMinutes % 60L);
    public bool IsPaused => isPaused;
    public int SpeedMultiplier => speedUp ? 2 : 1;

    public event Action<int> onHourChanged;
    public event Action<int> onDayChanged;
    public event Action<int, int, int> onTimeChanged;
    public event Action onClockStateChanged;

    private void Awake() => EnsureInitialized();

    private void EnsureInitialized()
    {
        if (initialized) return;
        totalSeconds = Mathf.Clamp(startHour, 0, 23) * 3600d;
        initialized = true;
    }

    private void Update()
    {
        if (enableKeyboardShortcuts)
        {
            if (Input.GetKeyDown(KeyCode.Space)) togglePause();
            if (Input.GetKeyDown(KeyCode.F)) toggleSpeed();
        }
        AdvanceRealSeconds(Time.unscaledDeltaTime);
    }

    // Public entry point permits deterministic stepping (and future automated tests).
    public void AdvanceRealSeconds(float seconds)
    {
        EnsureInitialized();
        if (isPaused || seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
        long beforeMinute = TotalGameMinutes;
        int beforeDay = Day;
        int beforeHour = Hour;
        double duration = Math.Max(0.1f, realMinutesPerDay) * 60d;
        totalSeconds += seconds * (SecondsPerDay / duration) * SpeedMultiplier;
        if (Day != beforeDay) onDayChanged?.Invoke(Day);
        if (Hour != beforeHour || Day != beforeDay) onHourChanged?.Invoke(Hour);
        if (beforeMinute != TotalGameMinutes) onTimeChanged?.Invoke(Day, Hour, Minute);
    }

    public void togglePause() => setPaused(!isPaused);
    public void toggleSpeed() => setSpeed(speedUp ? 1 : 2);
    public void setPaused(bool value)
    {
        if (isPaused == value) return;
        isPaused = value;
        onClockStateChanged?.Invoke();
    }

    public void setSpeed(int multiplier)
    {
        bool next = multiplier >= 2;
        if (next == speedUp) return;
        speedUp = next;
        onClockStateChanged?.Invoke();
    }
}
