using System.Globalization;
using TeleTipMAUI.Health;

namespace TeleTipMAUI;

public partial class MainPage : ContentPage
{
    private HealthDataSnapshot? latestHealthData;
#if ANDROID
    private readonly IHealthDataService healthDataService = new AndroidHealthDataService();
#else
    private readonly IHealthDataService healthDataService = new UnavailableHealthDataService();
#endif

    public MainPage()
    {
        InitializeComponent();
        DateLabel.Text = DateTime.Now.ToString("dddd, d MMMM", CultureInfo.CurrentCulture);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
#if ANDROID
        WearableHealthListenerService.WatchDataChanged += OnWatchDataChanged;
#endif
        await RefreshConnectionStateAsync();
    }

    protected override void OnDisappearing()
    {
#if ANDROID
        WearableHealthListenerService.WatchDataChanged -= OnWatchDataChanged;
#endif
        base.OnDisappearing();
    }

    private async void OnRequestPermissionsClicked(object? sender, EventArgs e)
    {
        PermissionButton.IsEnabled = false;
        try
        {
            await healthDataService.RequestPermissionsAsync();
            await RefreshConnectionStateAsync();
        }
        catch (Exception exception)
        {
            StatusLabel.Text = $"İzin alınamadı: {exception.Message}";
        }
        finally
        {
            PermissionButton.IsEnabled = true;
        }
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        await LoadHealthDataAsync();
    }

    private async Task RefreshConnectionStateAsync()
    {
        try
        {
            if (!await healthDataService.IsAvailableAsync())
            {
                StatusLabel.Text = "Health Connect bu cihazda kullanılamıyor veya güncellenmesi gerekiyor.";
                ConnectionLabel.Text = "Çevrimdışı";
                PermissionButton.IsEnabled = false;
                RefreshButton.IsEnabled = false;
                return;
            }

            PermissionButton.IsEnabled = true;
            if (!await healthDataService.HasPermissionsAsync())
            {
                StatusLabel.Text = "Verileri görüntülemek için Health Connect izinlerini vermeniz gerekir.";
                ConnectionLabel.Text = "İzin gerekli";
                RefreshButton.IsEnabled = false;
                return;
            }

            ConnectionLabel.Text = "Bağlı";
            StatusLabel.Text = "Health Connect hazır. Veriler otomatik canlı akış değildir.";
            RefreshButton.IsEnabled = true;
            await LoadHealthDataAsync();
        }
        catch (Exception exception)
        {
            StatusLabel.Text = $"Sağlık verileri kontrol edilemedi: {exception.Message}";
            ConnectionLabel.Text = "Hata";
            RefreshButton.IsEnabled = false;
        }
    }

    private void OnWatchDataChanged()
    {
#if ANDROID
        var preferences = Android.App.Application.Context.GetSharedPreferences(
            WearableHealthListenerService.PreferencesName,
            Android.Content.FileCreationMode.Private)!;
        var heartRate = preferences.Contains(WearableHealthListenerService.HeartRateKey)
            ? preferences.GetLong(WearableHealthListenerService.HeartRateKey, 0)
            : (long?)null;
        var timestamp = preferences.GetLong(WearableHealthListenerService.HeartRateAtKey, 0);
        var active = preferences.GetBoolean(WearableHealthListenerService.ExerciseActiveKey, false);
        var measuredAt = timestamp > 0
            ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp)
            : (DateTimeOffset?)null;
        var isFresh = active && measuredAt is DateTimeOffset at &&
            DateTimeOffset.UtcNow - at <= TimeSpan.FromSeconds(30);

        UpdateHeartRateDisplay(latestHealthData, heartRate, measuredAt, isFresh);
        if (isFresh)
            ConnectionLabel.Text = "Saat canlı";
#endif
    }

    private void UpdateHeartRateDisplay(
        HealthDataSnapshot? data,
        long? watchHeartRate = null,
        DateTimeOffset? watchMeasuredAt = null,
        bool watchIsLive = false)
    {
        watchHeartRate ??= data?.LiveWatchHeartRateBpm;
        watchMeasuredAt ??= data?.LiveWatchHeartRateAt;
        watchIsLive |= data?.WatchExerciseActive == true;
        if (watchIsLive && watchHeartRate is long liveHeartRate)
        {
            HeartRateTitleLabel.Text = "NABIZ · SAATTEN CANLI";
            HeartRateLabel.Text = $"{liveHeartRate} bpm";
            HeartRateTimeLabel.Text = watchMeasuredAt is DateTimeOffset liveAt
                ? $"Galaxy Watch · {liveAt.ToLocalTime():HH:mm:ss}"
                : "Galaxy Watch · canlı egzersiz";
            return;
        }

        ConnectionLabel.Text = "Bağlı";
        if (data?.HeartRateBpm is long heartRate)
        {
            HeartRateTitleLabel.Text = "NABIZ · SON ÖLÇÜM";
            HeartRateLabel.Text = $"{heartRate} bpm";
            HeartRateTimeLabel.Text = data.HeartRateMeasuredAt is DateTimeOffset heartRateAt
                ? $"Health Connect · {heartRateAt.ToLocalTime():HH:mm}"
                : "Health Connect geçmişi";
        }
        else
        {
            HeartRateTitleLabel.Text = "NABIZ";
            HeartRateLabel.Text = "Ölçüm yok";
            HeartRateTimeLabel.Text = "Saatte canlı ölçümü başlatın";
        }
    }

    private async Task LoadHealthDataAsync()
    {
        RefreshButton.IsEnabled = false;
        try
        {
            var data = await healthDataService.ReadTodayAsync();
            latestHealthData = data;
            StepsLabel.Text = data.Steps.ToString("N0", CultureInfo.CurrentCulture);
            UpdateHeartRateDisplay(data);
            BloodPressureLabel.Text = data.SystolicMmHg is double systolic && data.DiastolicMmHg is double diastolic
                ? $"{systolic:0}/{diastolic:0}"
                : "Ölçüm yok";
            BloodPressureTimeLabel.Text = data.BloodPressureMeasuredAt is DateTimeOffset measuredAt
                ? $"mmHg · {measuredAt.ToLocalTime():dd.MM HH:mm}"
                : "Bugün ölçüm yok";
            if (data.LastSleep is SleepSummary sleep)
            {
                SleepDurationLabel.Text = $"{(int)sleep.Asleep.TotalHours}s {sleep.Asleep.Minutes}dk";
                SleepDetailsLabel.Text = $"Derin {(int)sleep.DeepSleep.TotalHours}s {sleep.DeepSleep.Minutes}dk  ·  REM {(int)sleep.RemSleep.TotalHours}s {sleep.RemSleep.Minutes}dk  ·  {sleep.StartedAt.ToLocalTime():HH:mm}–{sleep.EndedAt.ToLocalTime():HH:mm}";
            }
            else
            {
                SleepDurationLabel.Text = "Henüz uyku verisi yok";
                SleepDetailsLabel.Text = "Samsung Health ile uyku eşitlemesini kontrol edin.";
            }
            StatusLabel.Text = $"Son senkron kontrolü: {DateTime.Now:HH:mm} · Health Connect";
        }
        catch (Exception exception)
        {
            StatusLabel.Text = $"Veriler okunamadı: {exception.Message}";
            ConnectionLabel.Text = "Hata";
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }
}
