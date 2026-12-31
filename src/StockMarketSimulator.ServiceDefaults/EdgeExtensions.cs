using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace StockMarketSimulator.ServiceDefaults;

/// <summary>
/// Protection shared by everything that accepts connections. It keeps one server standing under abuse; a flood
/// that fills the network link has to be absorbed in front of it (see <c>deploy/edge</c>).
/// </summary>
public static class EdgeExtensions
{
    /// <summary>
    /// Bounds what connections can hold on to: their number, slow headers, slow bodies and body size.
    /// <c>Connections:Max</c> and <c>Connections:MaxWebSockets</c> size it for the machine.
    /// </summary>
    public static WebApplicationBuilder AddConnectionLimits(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;

            // WebSockets stop counting as connections once upgraded, so they need their own limit.
            options.Limits.MaxConcurrentConnections = builder.Configuration.GetValue("Connections:Max", 5_000);
            options.Limits.MaxConcurrentUpgradedConnections = builder.Configuration.GetValue("Connections:MaxWebSockets", 5_000);

            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
            options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(60);
            options.Limits.MaxRequestBodySize = 6 * 1024 * 1024; // The largest legitimate request is a 5 MB picture.
        });

        return builder;
    }

    /// <summary>
    /// Uses the client's address from X-Forwarded-For, but only from proxies listed under
    /// <c>ForwardedHeaders:KnownProxies</c> (IPs) or <c>ForwardedHeaders:KnownNetworks</c> (CIDR ranges).
    /// Headers from any other peer are ignored, so clients can't spoof their IP.
    /// </summary>
    public static IServiceCollection AddTrustedProxies(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            foreach (string proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }

            foreach (string network in configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }
        });

    /// <summary>
    /// The address to count requests by. One IPv6 subscriber owns a whole /64, so counting single addresses
    /// would hand them billions of separate allowances.
    /// </summary>
    public static string ToRateLimitKey(this IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        byte[] bytes = address.GetAddressBytes();
        bytes.AsSpan(8).Clear();

        return $"{new IPAddress(bytes)}/64";
    }
}
