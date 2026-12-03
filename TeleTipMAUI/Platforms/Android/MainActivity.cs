using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Health.Connect.Client.Contracts;

namespace TeleTipMAUI;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private const int HealthPermissionRequestCode = 8421;
    private static MainActivity? instance;
    private TaskCompletionSource<ICollection<string>>? permissionRequest;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        instance = this;
        base.OnCreate(savedInstanceState);
    }

    public static Task<ICollection<string>> RequestHealthPermissionsAsync(ICollection<string> permissions)
    {
        var activity = instance ?? throw new InvalidOperationException("The Android activity is not available.");
        if (activity.permissionRequest is not null)
            throw new InvalidOperationException("A Health Connect permission request is already in progress.");

        activity.permissionRequest = new TaskCompletionSource<ICollection<string>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var contract = new HealthPermissionsRequestContract();
        activity.StartActivityForResult(contract.CreateIntentImpl(activity, permissions), HealthPermissionRequestCode);
        return activity.permissionRequest.Task;
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != HealthPermissionRequestCode || permissionRequest is null)
            return;

        var contract = new HealthPermissionsRequestContract();
        var granted = contract.ParseResultImpl((int)resultCode, data);
        permissionRequest.TrySetResult(granted);
        permissionRequest = null;
    }

    protected override void OnDestroy()
    {
        if (ReferenceEquals(instance, this))
            instance = null;
        permissionRequest?.TrySetException(new InvalidOperationException("The activity was closed during the permission request."));
        permissionRequest = null;
        base.OnDestroy();
    }
}
