using BoxBox.Browser;

namespace BoxBox.Tests;

public sealed class RecordingBrowserLauncher : IBrowserLauncher
{
    private readonly List<Uri> _openedAddresses = new();

    public IReadOnlyList<Uri> OpenedAddresses => _openedAddresses;

    public void Open(Uri address) => _openedAddresses.Add(address);
}
