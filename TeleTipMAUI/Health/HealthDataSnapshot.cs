namespace TeleTipMAUI.Health;

public sealed record SleepSummary(
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    TimeSpan Asleep,
    TimeSpan DeepSleep,
    TimeSpan RemSleep);

public sealed record HealthDataSnapshot(
    long Steps,
    long? HeartRateBpm,
    DateTimeOffset? HeartRateMeasuredAt,
    double? SystolicMmHg,
    double? DiastolicMmHg,
    DateTimeOffset? BloodPressureMeasuredAt,
    SleepSummary? LastSleep,
    long? LiveWatchHeartRateBpm,
    DateTimeOffset? LiveWatchHeartRateAt,
    bool WatchExerciseActive);

public interface IHealthDataService
{
    Task<bool> IsAvailableAsync();
    Task<bool> HasPermissionsAsync();
    Task RequestPermissionsAsync();
    Task<HealthDataSnapshot> ReadTodayAsync();
}
