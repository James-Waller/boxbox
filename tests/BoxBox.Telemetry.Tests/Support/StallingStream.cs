namespace BoxBox.Telemetry.Tests.Support;

internal sealed class StallingStream(ManualResetEventSlim gate) : MemoryStream
{
    public override void Write(byte[] buffer, int offset, int count)
    {
        gate.Wait();
        base.Write(buffer, offset, count);
    }

    public override void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);
}
