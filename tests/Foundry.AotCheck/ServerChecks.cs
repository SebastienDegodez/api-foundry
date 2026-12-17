using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Proto.Collector.Trace.V1;
using OpenTelemetry.Proto.Trace.V1;

namespace Foundry.AotCheck;

internal static class ServerChecks
{
    private static readonly RSA Rsa = RSA.Create(2048);
    private const string KeyId = "check-key";

    /// <summary>HTTP/1.1 address: what real OTLP/HTTP exporters and OIDC metadata discovery use.</summary>
    private static string Http1Address = "";

    public static async Task Run(Func<string, Task> scenario)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        var http1Port = FreePort();
        Http1Address = $"http://127.0.0.1:{http1Port}";
        builder.WebHost.ConfigureKestrel(o =>
        {
            o.Listen(IPAddress.Loopback, 0, l => l.Protocols = HttpProtocols.Http2);
            o.Listen(IPAddress.Loopback, http1Port, l => l.Protocols = HttpProtocols.Http1);
        });
        builder.Services.AddGrpc();
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            // Keys come from OIDC metadata discovery (/.well-known/openid-configuration, then jwks_uri), as with Keycloak.
            o.MapInboundClaims = false;
            o.Authority = Http1Address;
            o.RequireHttpsMetadata = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = Http1Address,
                ValidAudience = "foundry",
            };
        });

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGrpcService<Collector>();
        app.MapPost("/v1/traces", async (HttpRequest request) =>
        {
            using var buffer = new MemoryStream();
            await request.Body.CopyToAsync(buffer);
            var export = ExportTraceServiceRequest.Parser.ParseFrom(buffer.ToArray());
            return Results.Text(export.ResourceSpans.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });
        app.MapGet("/.well-known/openid-configuration", () => Results.Text(
            $$"""{"issuer":"{{Http1Address}}","jwks_uri":"{{Http1Address}}/jwks","id_token_signing_alg_values_supported":["RS256"]}""",
            "application/json"));
        app.MapGet("/jwks", () =>
        {
            var key = Rsa.ExportParameters(false);
            return Results.Text(
                $$"""{"keys":[{"kty":"RSA","use":"sig","alg":"RS256","kid":"{{KeyId}}","n":"{{Base64UrlEncoder.Encode(key.Modulus)}}","e":"{{Base64UrlEncoder.Encode(key.Exponent)}}"}]}""",
                "application/json");
        });
        app.MapGet("/secure", (ClaimsPrincipal user) => Results.Text(user.FindFirstValue("sub") ?? "")).RequireAuthorization();

        await app.StartAsync();
        try
        {
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses
                .Select(a => a.Replace("[::1]", "127.0.0.1", StringComparison.Ordinal))
                .First(a => a != Http1Address);
            await scenario(address);
        }
        finally
        {
            await app.StopAsync();
        }
    }

    public static async Task Otlp(string address)
    {
        var request = new ExportTraceServiceRequest();
        var resourceSpans = new ResourceSpans();
        var scopeSpans = new ScopeSpans();
        scopeSpans.Spans.Add(new Span { Name = "GET /orders/{id}", TraceId = ByteString.CopyFrom(new byte[16]), SpanId = ByteString.CopyFrom(new byte[8]) });
        resourceSpans.ScopeSpans.Add(scopeSpans);
        request.ResourceSpans.Add(resourceSpans);

        using var channel = GrpcChannel.ForAddress(address);
        var client = new TraceService.TraceServiceClient(channel);
        await client.ExportAsync(request);
        Assert.That(Collector.Received.Contains("GET /orders/{id}"), "gRPC span not received");

        using var http = new HttpClient { DefaultRequestVersion = HttpVersion.Version20, DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact };
        using var content = new ByteArrayContent(request.ToByteArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("application/x-protobuf");
        var response = await http.PostAsync(new Uri(new Uri(address), "/v1/traces"), content);
        response.EnsureSuccessStatusCode();
        Assert.That(await response.Content.ReadAsStringAsync() == "1", "OTLP/HTTP body not decoded");

        using var http1 = new HttpClient();
        using var http1Content = new ByteArrayContent(request.ToByteArray());
        http1Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-protobuf");
        var http1Response = await http1.PostAsync(new Uri(new Uri(Http1Address), "/v1/traces"), http1Content);
        http1Response.EnsureSuccessStatusCode();
        Assert.That(http1Response.Version == HttpVersion.Version11, "OTLP/HTTP not served over HTTP/1.1");
        Assert.That(await http1Response.Content.ReadAsStringAsync() == "1", "OTLP/HTTP/1.1 body not decoded");
    }

    public static async Task Jwt(string http2Address)
    {
        _ = http2Address; // OIDC runs over HTTP/1.1, like a real identity provider.
        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Http1Address,
            Audience = "foundry",
            Subject = new ClaimsIdentity([new Claim("sub", "ines")]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(Rsa) { KeyId = KeyId }, SecurityAlgorithms.RsaSha256),
        });

        using var http = new HttpClient();
        var url = new Uri(new Uri(Http1Address), "/secure");
        var anonymous = await http.GetAsync(url);
        Assert.That(anonymous.StatusCode == HttpStatusCode.Unauthorized, "anonymous call accepted");

        using var authorized = new HttpRequestMessage(HttpMethod.Get, url);
        authorized.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await http.SendAsync(authorized);
        response.EnsureSuccessStatusCode();
        Assert.That(await response.Content.ReadAsStringAsync() == "ines", "subject not read from the JWT");
    }

    private static int FreePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private sealed class Collector : TraceService.TraceServiceBase
    {
        public static readonly List<string> Received = [];

        public override Task<ExportTraceServiceResponse> Export(ExportTraceServiceRequest request, ServerCallContext context)
        {
            foreach (var span in request.ResourceSpans.SelectMany(r => r.ScopeSpans).SelectMany(s => s.Spans))
            {
                Received.Add(span.Name);
            }

            return Task.FromResult(new ExportTraceServiceResponse());
        }
    }
}
