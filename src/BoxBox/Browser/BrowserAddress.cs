namespace BoxBox.Browser;

internal static class BrowserAddress
{
    private static readonly string[] s_wildcardHosts = ["0.0.0.0", "[::]", "+", "*"];

    public static Uri? Choose(IEnumerable<string> serverAddresses)
    {
        List<BindingAddress> tcpAddresses = serverAddresses
            .Select(BindingAddress.Parse)
            .Where(address => !address.IsUnixPipe && !address.IsNamedPipe)
            .ToList();

        BindingAddress? chosen = tcpAddresses.Find(address => address.Scheme == Uri.UriSchemeHttp)
            ?? tcpAddresses.FirstOrDefault();

        if (chosen is null)
        {
            return null;
        }

        string host = s_wildcardHosts.Contains(chosen.Host) ? "localhost" : chosen.Host;

        return new UriBuilder(chosen.Scheme, host, chosen.Port).Uri;
    }
}
