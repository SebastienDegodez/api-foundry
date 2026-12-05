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

namespace AotDependencies;

internal static class ServerChecks
{
    private static readonly RSA Rsa = RSA.Create(2048);

    public static async Task Run(Func<string, Task> scenario)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 0, l => l.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = "https://issuer.test",
                ValidAudience = "foundry",
                IssuerSigningKey = new RsaSecurityKey(Rsa),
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
        app.MapGet("/secure", (ClaimsPrincipal user) => Results.Text(user.FindFirstValue("sub") ?? "")).RequireAuthorization();

        await app.StartAsync();
        try
        {
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            await scenario(address.Replace("[::1]", "127.0.0.1", StringComparison.Ordinal));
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
    }

    public static async Task Jwt(string address)
    {
        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "https://issuer.test",
            Audience = "foundry",
            Subject = new ClaimsIdentity([new Claim("sub", "ines")]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(Rsa), SecurityAlgorithms.RsaSha256),
        });

        using var http = new HttpClient { DefaultRequestVersion = HttpVersion.Version20, DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact };
        var url = new Uri(new Uri(address), "/secure");
        var anonymous = await http.GetAsync(url);
        Assert.That(anonymous.StatusCode == HttpStatusCode.Unauthorized, "anonymous call accepted");

        using var authorized = new HttpRequestMessage(HttpMethod.Get, url) { Version = HttpVersion.Version20, VersionPolicy = HttpVersionPolicy.RequestVersionExact };
        authorized.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await http.SendAsync(authorized);
        response.EnsureSuccessStatusCode();
        Assert.That(await response.Content.ReadAsStringAsync() == "ines", "subject not read from the JWT");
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
