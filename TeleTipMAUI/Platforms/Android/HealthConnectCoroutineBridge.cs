using Kotlin.Coroutines;
using System.Reflection;

namespace TeleTipMAUI;

internal static class HealthConnectCoroutineBridge
{
    public static async Task<T> InvokeAsync<T>(Func<IContinuation, Java.Lang.Object?> invoke)
    {
        var completion = new TaskCompletionSource<Java.Lang.Object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var continuation = new CompletionContinuation(completion);
        var immediateResult = invoke(continuation);

        if (!ReferenceEquals(immediateResult, GetSuspendedMarker()))
            continuation.ResumeWith(immediateResult!);

        var result = await completion.Task.ConfigureAwait(false);
        return (T)(object)result!;
    }

    private static Java.Lang.Object? GetSuspendedMarker()
    {
        var intrinsics = Java.Lang.Class.ForName("kotlin.coroutines.intrinsics.IntrinsicsKt");
        return intrinsics.GetMethod("getCOROUTINE_SUSPENDED")!.Invoke(null, null) as Java.Lang.Object;
    }

    private sealed class CompletionContinuation(TaskCompletionSource<Java.Lang.Object?> completion)
        : Java.Lang.Object, IContinuation
    {
        public ICoroutineContext Context => EmptyCoroutineContext.Instance!;

        public void ResumeWith(Java.Lang.Object result)
        {
            try
            {
                var resultHelpers = Java.Lang.Class.ForName("kotlin.ResultKt");
                var throwOnFailure = resultHelpers.GetMethod(
                    "throwOnFailure",
                    Java.Lang.Class.FromType(typeof(Java.Lang.Object)));
                throwOnFailure!.Invoke(null, [result]);
                completion.TrySetResult(result);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                completion.TrySetException(exception.InnerException);
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        }
    }
}
