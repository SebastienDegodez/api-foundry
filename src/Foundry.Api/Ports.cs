namespace Foundry.Api;

/// <summary>
/// The ports Foundry listens on when nothing else names them: HTTP on 8080, which the Helm chart probes, and HTTPS on
/// 8443 once a certificate is configured (<c>Kestrel:Certificates:Default:Path</c>, a PEM file, with its <c>KeyPath</c>).
/// <c>ASPNETCORE_URLS</c>, <c>--urls</c>, <c>ASPNETCORE_HTTP_PORTS</c> and <c>ASPNETCORE_HTTPS_PORTS</c> still win.
/// </summary>
internal static class Ports
{
    internal const string Http = "8080";
    internal const string Https = "8443";
    internal const string CertificatePathKey = "Kestrel:Certificates:Default:Path";

    public static WebApplicationBuilder ListenOnFoundryPorts(this WebApplicationBuilder builder)
    {
        // The slim builder leaves out the HTTPS settings of Kestrel (its certificates); Native AOT keeps them.
        builder.WebHost.UseKestrelHttpsConfiguration();
        builder.WebHost.ConfigureKestrel(server => server.AddServerHeader = false);
        var configuration = builder.Configuration;
        if (IsSet(configuration, WebHostDefaults.ServerUrlsKey))
        {
            return builder;
        }

        if (!IsSet(configuration, WebHostDefaults.HttpPortsKey))
        {
            builder.WebHost.UseSetting(WebHostDefaults.HttpPortsKey, Http);
        }

        if (!IsSet(configuration, WebHostDefaults.HttpsPortsKey) && IsSet(configuration, CertificatePathKey))
        {
            builder.WebHost.UseSetting(WebHostDefaults.HttpsPortsKey, Https);
        }

        return builder;
    }

    private static bool IsSet(ConfigurationManager configuration, string key) => !string.IsNullOrEmpty(configuration[key]);
}
