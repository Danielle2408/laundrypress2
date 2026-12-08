namespace Laundrypress.App.Helpers;

/// <summary>Exécute un travail WPF sur un thread STA dédié sans monopoliser le thread appelant.</summary>
public static class ThreadSta
{
    public static Task<T> ExecuterEnSta<T>(Func<T> travail)
    {
        ArgumentNullException.ThrowIfNull(travail);
        var source = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { source.TrySetResult(travail()); }
            catch (Exception ex) { source.TrySetException(ex); }
        }) { IsBackground = true, Name = "Laundrypress STA" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return source.Task;
    }

    public static T ExecuterEnStaSynchrone<T>(Func<T> travail)
    {
        ArgumentNullException.ThrowIfNull(travail);
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA) return travail();
        return ExecuterEnSta(travail).GetAwaiter().GetResult();
    }
}
