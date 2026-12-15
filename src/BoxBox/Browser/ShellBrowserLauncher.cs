using System.Diagnostics;

namespace BoxBox.Browser;

internal sealed class ShellBrowserLauncher : IBrowserLauncher
{
    public void Open(Uri address)
    {
        ProcessStartInfo startInfo = new(address.AbsoluteUri) { UseShellExecute = true };

        using Process? browser = Process.Start(startInfo);
    }
}
