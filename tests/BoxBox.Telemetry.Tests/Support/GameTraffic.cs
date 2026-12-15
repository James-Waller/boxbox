namespace BoxBox.Telemetry.Tests.Support;

internal static class GameTraffic
{
    private static readonly PacketRate[] s_rates =
    [
        new(PacketId: 0, SizeBytes: 1325, PerSecond: null),
        new(PacketId: 2, SizeBytes: 1399, PerSecond: null),
        new(PacketId: 6, SizeBytes: 1448, PerSecond: null),
        new(PacketId: 7, SizeBytes: 1445, PerSecond: null),
        new(PacketId: 13, SizeBytes: 273, PerSecond: null),
        new(PacketId: 16, SizeBytes: 269, PerSecond: null),
        new(PacketId: 11, SizeBytes: 1460, PerSecond: 20),
        new(PacketId: 12, SizeBytes: 231, PerSecond: 20),
        new(PacketId: 10, SizeBytes: 1133, PerSecond: 10),
        new(PacketId: 1, SizeBytes: 926, PerSecond: 2),
        new(PacketId: 5, SizeBytes: 1233, PerSecond: 2),
        new(PacketId: 15, SizeBytes: 1231, PerSecond: 1),
        new(PacketId: 4, SizeBytes: 1470, PerSecond: 0.2),
    ];

    public static IReadOnlyList<ScheduledPacket> CreateSchedule(int framesPerSecond, TimeSpan duration)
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

                schedule.Add(new(TimeSpan.FromSeconds(seconds), SpecPacketBuilder.BuildPacket(header, rate.SizeBytes)));
            }
        }

        return schedule;
    }

    private sealed record PacketRate(byte PacketId, int SizeBytes, double? PerSecond)
    {
        public bool IsDueOn(int frame, int framesPerSecond) =>
            PerSecond is not double perSecond
                || frame == 0
                || (int)(frame * perSecond / framesPerSecond) > (int)((frame - 1) * perSecond / framesPerSecond);
    }
}
