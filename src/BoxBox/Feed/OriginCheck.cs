using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace BoxBox.Feed;

internal static class OriginCheck
{
    public static Task RefuseOtherSitesAsync(HttpContext context, RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (IsSameSiteOrNone(context.Request))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private static bool IsSameSiteOrNone(HttpRequest request) =>
        !request.Headers.TryGetValue(HeaderNames.Origin, out StringValues origin)
        || (Uri.TryCreate(origin.ToString(), UriKind.Absolute, out Uri? originUri)
            && string.Equals(originUri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase));
}
