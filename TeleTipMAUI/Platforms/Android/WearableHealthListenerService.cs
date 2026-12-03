using Android.Gms.Wearable;

namespace TeleTipMAUI;

[Android.App.Service(Exported = true, Permission = "com.google.android.gms.permission.BIND_LISTENER")]
public sealed class WearableHealthListenerService : WearableListenerService
{
    public const string PreferencesName = "teletip_watch_health";
    public const string HeartRateKey = "heart_rate_bpm";
    public const string HeartRateAtKey = "heart_rate_at";
    public const string ExerciseActiveKey = "exercise_active";
    public static event Action? WatchDataChanged;

    public override void OnDataChanged(DataEventBuffer dataEvents)
    {
        var preferences = GetSharedPreferences(PreferencesName, Android.Content.FileCreationMode.Private)!.Edit();
        var changed = false;

        foreach (var dataEvent in dataEvents)
        {
            if (dataEvent.Type != DataEvent.TypeChanged || dataEvent.DataItem.Uri?.Path != "/teletip/live")
                continue;

            var data = DataMapItem.FromDataItem(dataEvent.DataItem).DataMap;
            if (data.ContainsKey(HeartRateKey))
                preferences.PutLong(HeartRateKey, data.GetLong(HeartRateKey));
            if (data.ContainsKey(HeartRateAtKey))
                preferences.PutLong(HeartRateAtKey, data.GetLong(HeartRateAtKey));
            if (data.ContainsKey(ExerciseActiveKey))
                preferences.PutBoolean(ExerciseActiveKey, data.GetBoolean(ExerciseActiveKey));
            changed = true;
        }

        if (changed)
        {
            preferences.Apply();
            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(
                () => WatchDataChanged?.Invoke());
        }
    }
}
