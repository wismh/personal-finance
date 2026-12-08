using Microsoft.AspNetCore.HttpOverrides;

namespace Finance.Api.Infrastructure;

/// <summary>
/// The API runs behind nginx (and a platform load balancer when hosted), so the TCP peer is the proxy, not the
/// user. Without this every user would share one rate-limit partition. Only proxies from trusted networks may set
/// X-Forwarded-For; a header sent by anyone else is ignored, so a client cannot pick its own IP.
/// </summary>
public static class ForwardedHeadersSetup
{
    public const string Section = "ForwardedHeaders";

    // Private and loopback ranges: the compose network, container platforms' internal load balancers.
    private static readonly string[] DefaultTrustedNetworks =
        ["10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "::1/128", "fc00::/7"];

    public static IServiceCollection AddTrustedProxies(this IServiceCollection services, IConfiguration configuration)
    {
        var networks = configuration.GetSection($"{Section}:TrustedNetworks").Get<string[]>() ?? DefaultTrustedNetworks;
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Walk back through every trusted hop (nginx, then the platform balancer) to the first untrusted address.
            options.ForwardLimit = null;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var network in networks)
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });
        return services;
    }
}
