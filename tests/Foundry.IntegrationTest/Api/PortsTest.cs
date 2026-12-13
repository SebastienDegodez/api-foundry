using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Foundry.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The ports of the host: HTTP 8080 by default, HTTPS 8443 as soon as a certificate is configured, and the operator's
/// own URLs or ports untouched.
/// </summary>
public sealed class PortsTest : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-tls-").FullName;

    [Fact]
    public void Without_a_certificate_the_host_listens_on_http_only()
    {
        var builder = Builder();

        builder.ListenOnFoundryPorts();

        Assert.Equal(Ports.Http, builder.Configuration[WebHostDefaults.HttpPortsKey]);
        Assert.Null(builder.Configuration[WebHostDefaults.HttpsPortsKey]);
    }

    [Fact]
    public void A_certificate_opens_https_beside_http()
    {
        var builder = Builder(new() { [Ports.CertificatePathKey] = "/tls/tls.crt" });

        builder.ListenOnFoundryPorts();

        Assert.Equal(Ports.Http, builder.Configuration[WebHostDefaults.HttpPortsKey]);
        Assert.Equal(Ports.Https, builder.Configuration[WebHostDefaults.HttpsPortsKey]);
    }

    [Fact]
    public void The_ports_or_urls_of_the_operator_win()
    {
        var ports = Builder(new()
        {
            [Ports.CertificatePathKey] = "/tls/tls.crt",
            [WebHostDefaults.HttpPortsKey] = "9080",
            [WebHostDefaults.HttpsPortsKey] = "9443",
        });
        var urls = Builder(new() { [Ports.CertificatePathKey] = "/tls/tls.crt", [WebHostDefaults.ServerUrlsKey] = "https://+:9443" });

        ports.ListenOnFoundryPorts();
        urls.ListenOnFoundryPorts();

        Assert.Equal("9080", ports.Configuration[WebHostDefaults.HttpPortsKey]);
        Assert.Equal("9443", ports.Configuration[WebHostDefaults.HttpsPortsKey]);
        Assert.Null(urls.Configuration[WebHostDefaults.HttpPortsKey]);
        Assert.Null(urls.Configuration[WebHostDefaults.HttpsPortsKey]);
    }

    [Fact]
    public async Task The_host_answers_over_https_with_the_pem_certificate_it_is_given()
    {
        var (certificate, key) = PemCertificate();
        var builder = Builder(new()
        {
            [Ports.CertificatePathKey] = certificate,
            ["Kestrel:Certificates:Default:KeyPath"] = key,
            [WebHostDefaults.ServerUrlsKey] = "https://127.0.0.1:0",
        });
        builder.ListenOnFoundryPorts();
        await using var application = builder.Build();
        application.MapGet("/", () => "ok");
        await application.StartAsync(TestContext.Current.CancellationToken);
        var address = application.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.Single();
        using var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, served, _, _) => served?.Subject == "CN=localhost" };
        using var client = new HttpClient(handler);

        using var answer = await client.GetAsync(new Uri(address), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.StartsWith("https://", address, StringComparison.Ordinal);
        await application.StopAsync(TestContext.Current.CancellationToken);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static WebApplicationBuilder Builder(Dictionary<string, string?>? settings = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(settings ?? []);
        return builder;
    }

    /// <summary>A self-signed certificate for localhost and its key, as the PEM files of a Kubernetes TLS Secret.</summary>
    private (string Certificate, string Key) PemCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1));
        var certificatePath = Path.Combine(folder, "tls.crt");
        var keyPath = Path.Combine(folder, "tls.key");
        File.WriteAllText(certificatePath, certificate.ExportCertificatePem());
        File.WriteAllText(keyPath, rsa.ExportPkcs8PrivateKeyPem());
        return (certificatePath, keyPath);
    }
}
