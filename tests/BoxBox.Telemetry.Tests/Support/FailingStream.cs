namespace BoxBox.Telemetry.Tests.Support;

internal sealed class FailingStream(int failAfterBytes) : MemoryStream
{
    public override void Write(byte[] buffer, int offset, int count)
    {
        if (Length + count > failAfterBytes)
        {
            throw new IOException("There is not enough space on the disk");
        }

        base.Write(buffer, offset, count);
    }

    public override void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);
}
