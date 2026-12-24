namespace Osrs.Web;

/// <summary>
/// Refuses requests sent by other websites. Browsers let any page open a WebSocket to localhost, so being reachable
/// only from this PC isn't enough. Browsers always say which site a WebSocket comes from in the Origin header.
/// </summary>
public static class SameOriginOnly
{
    public static IApplicationBuilder UseSameOriginOnly(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            if (IsAllowed(context.Request))
                return next(context);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        });

    /// <summary>Opening a page or following a link sends no Origin, so a missing one is fine.</summary>
    public static bool IsAllowed(HttpRequest request) =>
        request.Headers.Origin is not { Count: > 0 } origin
        || string.Equals(origin.ToString(), $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
}
