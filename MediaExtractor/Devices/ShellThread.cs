using System.Collections.Concurrent;
using System.Runtime.Versioning;

namespace MediaExtractor.Devices;

/// <summary>
/// A dedicated single-threaded-apartment (STA) thread for all Windows Shell calls. The shell
/// components for portable devices are apartment-threaded: creating or calling them from the
/// thread pool (MTA) requires marshalling that fails with "Interface not registered". Every shell
/// object is therefore created, used and released on this one thread.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class ShellThread
{
    private readonly BlockingCollection<Action> queue = new();
    private readonly Thread thread;

    public ShellThread()
    {
        thread = new Thread(ProcessQueue) { IsBackground = true, Name = "Windows Shell (STA)" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    /// <summary>Runs <paramref name="function"/> on the shell thread and returns its result or rethrows its exception.</summary>
    public T Invoke<T>(Func<T> function)
    {
        if (Thread.CurrentThread == thread)
        {
            return function();
        }

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Add(() =>
        {
            try
            {
                completion.SetResult(function());
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });

        return completion.Task.GetAwaiter().GetResult();
    }

    public void Invoke(Action action) => Invoke(() =>
    {
        action();
        return true;
    });

    private void ProcessQueue()
    {
        // Waiting on an STA thread pumps COM messages, as the shell components expect.
        foreach (Action work in queue.GetConsumingEnumerable())
        {
            work();
        }
    }
}
