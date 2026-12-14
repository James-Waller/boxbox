namespace BoxBox.Telemetry.Tests.Support;

public static class GameTraffic
{
    private static readonly PacketRate[] s_rates =
    [
        new(PacketId: 0, Size: 1325, PerSecond: null),
        new(PacketId: 2, Size: 1399, PerSecond: null),
        new(PacketId: 6, Size: 1448, PerSecond: null),
        new(PacketId: 7, Size: 1445, PerSecond: null),
        new(PacketId: 13, Size: 273, PerSecond: null),
        new(PacketId: 16, Size: 269, PerSecond: null),
        new(PacketId: 11, Size: 1460, PerSecond: 20),
        new(PacketId: 12, Size: 231, PerSecond: 20),
        new(PacketId: 10, Size: 1133, PerSecond: 10),
        new(PacketId: 1, Size: 926, PerSecond: 2),
        new(PacketId: 5, Size: 1233, PerSecond: 2),
        new(PacketId: 15, Size: 1231, PerSecond: 1),
        new(PacketId: 4, Size: 1470, PerSecond: 0.2),
    ];

    public static IReadOnlyList<ScheduledPacket> AtSendRate(int framesPerSecond, TimeSpan duration)
    {
        List<ScheduledPacket> schedule = [];
        int frames = (int)(framesPerSecond * duration.TotalSeconds);

        for (int frame = 0; frame < frames; frame++)
        {
            double seconds = (double)frame / framesPerSecond;

            foreach (PacketRate rate in s_rates.Where(rate => rate.IsDueOn(frame, framesPerSecond)))
            {
                HeaderFields header = new()
                {
                    PacketId = rate.PacketId,
                    SessionTime = (float)seconds,
                    FrameIdentifier = (uint)frame,
                    OverallFrameIdentifier = (uint)frame,
                };

                schedule.Add(new(TimeSpan.FromSeconds(seconds), SpecPacketBuilder.Packet(header, rate.Size)));
            }
        }

        return schedule;
    }

    private sealed record PacketRate(byte PacketId, int Size, double? PerSecond)
    {
        public bool IsDueOn(int frame, int framesPerSecond) =>
            PerSecond is not double perSecond
                || frame == 0
                || (int)(frame * perSecond / framesPerSecond) > (int)((frame - 1) * perSecond / framesPerSecond);
    }
}
