using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The recette of an API: an HTTPS server on the loopback, with a certificate of its own that only a process told of
/// <see cref="CertificateFile"/> trusts. It answers as told, and keeps every request it receives.
/// </summary>
internal sealed class RecetteServer : IAsyncDisposable
{
    private readonly ConcurrentQueue<Received> received = new();
    private readonly WebApplication server;

    private RecetteServer(Func<HttpContext, Task> answer)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var issued = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var certificate = X509CertificateLoader.LoadPkcs12(issued.Export(X509ContentType.Pfx), null);
        CertificateFile = Path.GetTempFileName();
        File.WriteAllText(CertificateFile, issued.ExportCertificatePem());

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrelHttpsConfiguration().ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(certificate)));
        server = builder.Build();
        server.Run(async context =>
        {
            using var body = new StreamReader(context.Request.Body);
            received.Enqueue(new Received(
                context.Request.Method + " " + context.Request.Path + context.Request.QueryString,
                context.Request.Headers.ToDictionary(header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase),
                await body.ReadToEndAsync()));
            await answer(context);
        });
    }

    /// <summary>The certificate to trust, in PEM.</summary>
    public string CertificateFile { get; }

    /// <summary>The address its team declares: <c>https://localhost:{port}/v2</c>.</summary>
    public string Address => "https://localhost:" + new Uri(server.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First()).Port + "/v2";

    public IReadOnlyList<Received> Requests => [.. received];

    public static async Task<RecetteServer> Answering(Func<HttpContext, Task> answer)
    {
        var recette = new RecetteServer(answer);
        await recette.server.StartAsync(TestContext.Current.CancellationToken);
        return recette;
    }

    public static Task<RecetteServer> Answering(int status, string body, string mediaType = "application/json") => Answering(context =>
    {
        (context.Response.StatusCode, context.Response.ContentType) = (status, mediaType);
        return context.Response.WriteAsync(body);
    });

    public async ValueTask DisposeAsync()
    {
        await server.DisposeAsync();
        File.Delete(CertificateFile);
    }

    /// <summary>A request the recette received.</summary>
    internal sealed record Received(string Line, IReadOnlyDictionary<string, string> Headers, string Body);
}
