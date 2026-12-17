using BoxBox.Telemetry.Testing;

namespace BoxBox.Telemetry.Tests.Support;

internal static class GameTraffic
{
    private static readonly PacketRate[] s_rates =
    [
        new(PacketId: 0, SizeBytes: 1325, PacketsPerSecond: null),
        new(PacketId: 2, SizeBytes: 1399, PacketsPerSecond: null),
        new(PacketId: 6, SizeBytes: 1448, PacketsPerSecond: null),
        new(PacketId: 7, SizeBytes: 1445, PacketsPerSecond: null),
        new(PacketId: 13, SizeBytes: 273, PacketsPerSecond: null),
        new(PacketId: 16, SizeBytes: 269, PacketsPerSecond: null),
        new(PacketId: 11, SizeBytes: 1460, PacketsPerSecond: 20),
        new(PacketId: 12, SizeBytes: 231, PacketsPerSecond: 20),
        new(PacketId: 10, SizeBytes: 1133, PacketsPerSecond: 10),
        new(PacketId: 1, SizeBytes: 926, PacketsPerSecond: 2),
        new(PacketId: 5, SizeBytes: 1233, PacketsPerSecond: 2),
        new(PacketId: 15, SizeBytes: 1231, PacketsPerSecond: 1),
        new(PacketId: 4, SizeBytes: 1470, PacketsPerSecond: 0.2),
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

    private sealed record PacketRate(byte PacketId, int SizeBytes, double? PacketsPerSecond)
    {
        public bool IsDueOn(int frame, int framesPerSecond) =>
            PacketsPerSecond is not double packetsPerSecond
                || frame == 0
                || (int)(frame * packetsPerSecond / framesPerSecond) > (int)((frame - 1) * packetsPerSecond / framesPerSecond);
    }
}
