using Android.App;
using AndroidX.Health.Connect.Client;
using AndroidX.Health.Connect.Client.Records;
using AndroidX.Health.Connect.Client.Request;
using AndroidX.Health.Connect.Client.Response;
using AndroidX.Health.Connect.Client.Time;
using Kotlin.Jvm;
using TeleTipMAUI.Health;

namespace TeleTipMAUI;

internal sealed class AndroidHealthDataService : IHealthDataService
{
    private const int SdkAvailable = 3;
    private const int DeduplicationEnabledDefault = 1;
    private static readonly string[] ReadPermissions =
    [
        "android.permission.health.READ_STEPS",
        "android.permission.health.READ_HEART_RATE",
        "android.permission.health.READ_BLOOD_PRESSURE",
        "android.permission.health.READ_SLEEP"
    ];

    public Task<bool> IsAvailableAsync() =>
        Task.FromResult(HealthConnectClient.GetSdkStatus(Android.App.Application.Context) == SdkAvailable);

    public async Task<bool> HasPermissionsAsync()
    {
        if (!await IsAvailableAsync())
            return false;

        var granted = await HealthConnectCoroutineBridge.InvokeAsync<ICollection<string>>(
            continuation => HealthConnectClient.GetOrCreate(Android.App.Application.Context)
                .PermissionController.GetGrantedPermissions(continuation));
        return ReadPermissions.All(granted.Contains);
    }

    public async Task RequestPermissionsAsync()
    {
        if (!await IsAvailableAsync())
            throw new InvalidOperationException("Health Connect is not installed or needs an update.");

        await TeleTipMAUI.MainActivity.RequestHealthPermissionsAsync(ReadPermissions);
    }

    public async Task<HealthDataSnapshot> ReadTodayAsync()
    {
        var client = HealthConnectClient.GetOrCreate(Android.App.Application.Context);
        var now = DateTimeOffset.Now;
        var startOfDay = new DateTimeOffset(now.Date, now.Offset);
        var timeRange = CreateTimeRange(
            Java.Time.Instant.OfEpochMilli(startOfDay.ToUnixTimeMilliseconds()),
            Java.Time.Instant.OfEpochMilli(now.ToUnixTimeMilliseconds()));

        var stepsRecords = await ReadRecordsAsync<StepsRecord>(client, timeRange);
        var heartRateRecords = await ReadRecordsAsync<HeartRateRecord>(client, timeRange);
        var bloodPressureRecords = await ReadRecordsAsync<BloodPressureRecord>(client, timeRange);
        var sleepRange = CreateTimeRange(
            Java.Time.Instant.OfEpochMilli(now.AddDays(-1).ToUnixTimeMilliseconds()),
            Java.Time.Instant.OfEpochMilli(now.ToUnixTimeMilliseconds()));
        var sleepRecords = await ReadRecordsAsync<SleepSessionRecord>(client, sleepRange);

        var steps = stepsRecords.Sum(record => record.Count);
        var latestHeartRate = heartRateRecords
            .SelectMany(record => record.Samples)
            .OrderByDescending(sample => sample.Time.ToEpochMilli())
            .FirstOrDefault();
        var latestBloodPressure = bloodPressureRecords
            .OrderByDescending(record => record.Time.ToEpochMilli())
            .FirstOrDefault();
        var latestSleep = sleepRecords
            .Where(record => record.EndTime.ToEpochMilli() <= now.ToUnixTimeMilliseconds())
            .OrderByDescending(record => record.EndTime.ToEpochMilli())
            .FirstOrDefault();

        var watchPreferences = Android.App.Application.Context.GetSharedPreferences(
            WearableHealthListenerService.PreferencesName,
            Android.Content.FileCreationMode.Private)!;
        var watchHeartRate = watchPreferences.Contains(WearableHealthListenerService.HeartRateKey)
            ? watchPreferences.GetLong(WearableHealthListenerService.HeartRateKey, 0)
            : (long?)null;
        var watchHeartRateAt = watchPreferences.GetLong(WearableHealthListenerService.HeartRateAtKey, 0);
        var watchExerciseActive = watchPreferences.GetBoolean(WearableHealthListenerService.ExerciseActiveKey, false);

        return new HealthDataSnapshot(
            steps,
            latestHeartRate?.BeatsPerMinute,
            latestHeartRate is null
                ? null
                : DateTimeOffset.FromUnixTimeMilliseconds(latestHeartRate.Time.ToEpochMilli()),
            latestBloodPressure?.Systolic.MillimetersOfMercury,
            latestBloodPressure?.Diastolic.MillimetersOfMercury,
            latestBloodPressure is null
                ? null
                : DateTimeOffset.FromUnixTimeMilliseconds(latestBloodPressure.Time.ToEpochMilli()),
            latestSleep is null ? null : ToSleepSummary(latestSleep),
            watchHeartRate,
            watchHeartRateAt > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(watchHeartRateAt) : null,
            watchExerciseActive && watchHeartRateAt > 0 &&
                DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(watchHeartRateAt) <= TimeSpan.FromSeconds(30));
    }

    private static SleepSummary ToSleepSummary(SleepSessionRecord record)
    {
        var sleepingStages = record.Stages.Where(stage => stage.GetStage() is
            SleepSessionRecord.StageTypeSleeping or
            SleepSessionRecord.StageTypeLight or
            SleepSessionRecord.StageTypeDeep or
            SleepSessionRecord.StageTypeRem);
        var asleep = TimeSpan.Zero;
        var deep = TimeSpan.Zero;
        var rem = TimeSpan.Zero;

        foreach (var stage in sleepingStages)
        {
            var duration = TimeSpan.FromMilliseconds(
                stage.EndTime.ToEpochMilli() - stage.StartTime.ToEpochMilli());
            asleep += duration;
            if (stage.GetStage() == SleepSessionRecord.StageTypeDeep)
                deep += duration;
            else if (stage.GetStage() == SleepSessionRecord.StageTypeRem)
                rem += duration;
        }

        if (asleep == TimeSpan.Zero)
            asleep = TimeSpan.FromMilliseconds(record.EndTime.ToEpochMilli() - record.StartTime.ToEpochMilli());

        return new SleepSummary(
            DateTimeOffset.FromUnixTimeMilliseconds(record.StartTime.ToEpochMilli()),
            DateTimeOffset.FromUnixTimeMilliseconds(record.EndTime.ToEpochMilli()),
            asleep,
            deep,
            rem);
    }

    private static TimeRangeFilter CreateTimeRange(Java.Time.Instant start, Java.Time.Instant end)
    {
        var rangeType = Java.Lang.Class.ForName("androidx.health.connect.client.time.TimeRangeFilter");
        var companion = rangeType.GetField("Companion")!.Get(null)!;
        var instantType = Java.Lang.Class.FromType(typeof(Java.Time.Instant));
        var between = companion.Class.GetMethod("between", [instantType, instantType]);
        return (TimeRangeFilter)between!.Invoke(companion, [start, end])!;
    }

    private static async Task<List<TRecord>> ReadRecordsAsync<TRecord>(
        IHealthConnectClient client,
        TimeRangeFilter timeRange)
        where TRecord : Java.Lang.Object
    {
        var recordType = JvmClassMappingKt.GetKotlinClass(Java.Lang.Class.FromType(typeof(TRecord)));
        var records = new List<TRecord>();
        string? pageToken = null;

        do
        {
            var request = new ReadRecordsRequest(
                recordType,
                timeRange,
                new List<AndroidX.Health.Connect.Client.Records.Metadata.DataOrigin>(),
                false,
                1000,
                pageToken,
                DeduplicationEnabledDefault);
            var response = await HealthConnectCoroutineBridge.InvokeAsync<ReadRecordsResponse>(
                continuation => client.ReadRecords(request, continuation));

            records.AddRange(response.Records.Cast<TRecord>());
            pageToken = response.PageToken;
        }
        while (!string.IsNullOrEmpty(pageToken));

        return records;
    }
}
