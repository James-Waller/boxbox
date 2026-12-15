namespace BoxBox.Browser;

internal static class BrowserAddress
{
    private static readonly string[] s_wildcardHosts = ["0.0.0.0", "[::]", "+", "*"];

    public static Uri? Choose(IEnumerable<string> serverAddresses)
    {
        List<BindingAddress> addresses = serverAddresses
            .Select(BindingAddress.Parse)
            .ToList();

        BindingAddress? chosen = addresses.Find(address => address.Scheme == Uri.UriSchemeHttp)
            ?? addresses.FirstOrDefault();

        if (chosen is null)
        {
            return null;
        }

        string host = s_wildcardHosts.Contains(chosen.Host) ? "localhost" : chosen.Host;

        return new UriBuilder(chosen.Scheme, host, chosen.Port).Uri;
    }
}
