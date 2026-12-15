using System.Collections.Concurrent;
using BoxBox.Browser;

namespace BoxBox.Tests.Support;

internal sealed class RecordingBrowserLauncher : IBrowserLauncher
{
    private readonly ConcurrentQueue<Uri> _openedAddresses = new();

    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IReadOnlyCollection<Uri> OpenedAddresses => _openedAddresses;

    public Task Opened => _opened.Task;

    public void Open(Uri address)
    {
        _openedAddresses.Enqueue(address);
        _opened.TrySetResult();
    }
}
