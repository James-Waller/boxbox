using BoxBox.Domain;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Tests.Support;

internal delegate SessionUpdate? ParsePacket(ReportReadFailure report);
