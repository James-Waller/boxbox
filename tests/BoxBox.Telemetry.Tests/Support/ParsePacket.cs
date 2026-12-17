using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Tests.Support;

internal delegate SessionUpdate? ParsePacket(ReportReadFailure report);
