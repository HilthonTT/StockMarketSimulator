using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Web.Api.RateLimiting;

namespace Application.UnitTests.Web;

public sealed class GlobalLimiterFactoryTests
{
    [Fact]
    public void GetPartitionKey_Should_SeparateUsers()
    {
        string first = GlobalLimiterFactory.GetPartitionKey(ContextFor(Guid.CreateVersion7()));
        string second = GlobalLimiterFactory.GetPartitionKey(ContextFor(Guid.CreateVersion7()));

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void GetPartitionKey_Should_UseTheClientIp_ForAnonymousCallers()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.7");

        Assert.EndsWith(":ip:203.0.113.7", GlobalLimiterFactory.GetPartitionKey(context));
    }

    [Theory]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2:ffff::9", true)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:3::1", false)]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7", true)]
    public void GetPartitionKey_Should_CountAnIPv6NetworkAsOneCaller(string first, string second, bool same)
    {
        Assert.Equal(same, KeyFor(first) == KeyFor(second));

        static string KeyFor(string ip)
        {
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = IPAddress.Parse(ip);

            return GlobalLimiterFactory.GetPartitionKey(context);
        }
    }

    private static DefaultHttpContext ContextFor(Guid userId) => new()
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            authenticationType: "Bearer"))
    };
}
