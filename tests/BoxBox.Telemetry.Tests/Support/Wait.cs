namespace BoxBox.Telemetry.Tests.Support;

internal static class Wait
{
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    public static async Task UntilAsync(Func<bool> condition)
    {
        DateTime giveUpAt = DateTime.UtcNow + Patience;

        while (!condition())
        {
            if (DateTime.UtcNow > giveUpAt)
            {
                throw new TimeoutException($"Condition not met within {Patience}");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(5));
        }
    }
}
