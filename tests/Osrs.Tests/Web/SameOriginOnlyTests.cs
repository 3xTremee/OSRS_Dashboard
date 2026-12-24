using Microsoft.AspNetCore.Http;
using Osrs.Web;

namespace Osrs.Tests.Web;

public class SameOriginOnlyTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("http://localhost:5121", true)]
    [InlineData("https://evil.example", false)]
    [InlineData("http://localhost:3000", false)]          // Another local app.
    [InlineData("https://localhost:5121", false)]
    [InlineData("http://localhost:5121.evil.example", false)]
    [InlineData("null", false)]                           // Sandboxed frames and local files.
    [InlineData("", false)]
    public void Only_our_own_pages_may_connect(string? origin, bool allowed)
    {
        var request = new DefaultHttpContext().Request;
        (request.Scheme, request.Host) = ("http", new HostString("localhost", 5121));
        if (origin is not null)
            request.Headers["Origin"] = origin;
        Assert.Equal(allowed, SameOriginOnly.IsAllowed(request));
    }
}
