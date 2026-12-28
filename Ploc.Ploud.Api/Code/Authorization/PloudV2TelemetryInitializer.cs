using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using System;

namespace Ploc.Ploud.Api
{
    public sealed class PloudV2TelemetryInitializer : ITelemetryInitializer
    {
        private static readonly string PathSegment = string.Concat("/", PloudV2.RoutePrefix, "/");

        public void Initialize(ITelemetry telemetry)
        {
            if (telemetry is RequestTelemetry { Url.IsAbsoluteUri: true } request
                && request.Url.AbsolutePath.Contains(PathSegment, StringComparison.OrdinalIgnoreCase))
            {
                request.Url = new Uri(request.Url.GetLeftPart(UriPartial.Path));
            }
        }
    }
}
