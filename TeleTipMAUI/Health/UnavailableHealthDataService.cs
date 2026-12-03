namespace TeleTipMAUI.Health;

public sealed class UnavailableHealthDataService : IHealthDataService
{
    public Task<bool> IsAvailableAsync() => Task.FromResult(false);

    public Task<bool> HasPermissionsAsync() => Task.FromResult(false);

    public Task RequestPermissionsAsync() =>
        Task.FromException(new PlatformNotSupportedException("Health Connect is available only on Android."));

    public Task<HealthDataSnapshot> ReadTodayAsync() =>
        Task.FromException<HealthDataSnapshot>(new PlatformNotSupportedException("Health Connect is available only on Android."));
}
