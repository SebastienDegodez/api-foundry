using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using Foundry.Api.Traffic;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// An export its client aborts while the receiver holds it at its token (E2.1, NFR-004): the abort closes the exchange, it
/// is not an error. The receiver logs no error for it, and the slot the export took is freed, so that no later export waits
/// on a client that left.
/// </summary>
public sealed class OtlpAbortedExportTest
{
    private static readonly TimeSpan WaitAtMost = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task An_export_its_client_aborts_while_held_is_closed_without_an_error_and_frees_its_slot()
    {
        var token = TestContext.Current.CancellationToken;
        var levels = new ReceiverLevels();
        var held = new HeldTokens();
        await using var host = new HeldTokensHost(held, levels);
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();

        using var client = new HttpClient();
        using var export = new HttpRequestMessage(System.Net.Http.HttpMethod.Post, $"http://{Loopback}:{receiver.Port}/v1/traces")
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(Session()),
        };
        export.Content!.Headers.ContentType = new MediaTypeHeaderValue(Protobuf);
        export.Headers.Add("x-foundry-token", PaymentsToken);
        using var abort = new CancellationTokenSource();
        var sending = client.SendAsync(export, abort.Token);

        await held.Entered.WaitAsync(WaitAtMost, token);
        abort.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sending);

        var deadline = DateTimeOffset.UtcNow + WaitAtMost;
        while (receiver.Exporting() > 0 && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, token);
        }

        Assert.Equal(0, receiver.Exporting());
        // The slot is freed before the abort is logged: a short settle lets the log of a failing receiver show up.
        await Task.Delay(TimeSpan.FromMilliseconds(200), token);
        Assert.DoesNotContain(LogLevel.Error, levels.Written);
    }

    /// <summary>The log levels the receiver wrote, its category only.</summary>
    private sealed class ReceiverLevels : ILoggerProvider
    {
        public ConcurrentQueue<LogLevel> Written { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Sink(categoryName == typeof(OtlpReceiver).FullName ? this : null);

        public void Dispose()
        {
        }

        private sealed class Sink(ReceiverLevels? levels) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => levels is not null;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                levels?.Written.Enqueue(logLevel);
        }
    }

    /// <summary>The host whose token gateway holds every export at the token until its client aborts it.</summary>
    private sealed class HeldTokensHost(HeldTokens held, ReceiverLevels levels) : TrafficSourcesHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(levels));
            builder.ConfigureTestServices(services =>
            {
                var tokens = services.Last(service => service.ServiceType == typeof(ITrafficTokensGateway));
                services.AddSingleton<ITrafficTokensGateway>(provider => held.Over((ITrafficTokensGateway)tokens.ImplementationFactory!(provider)));
            });
        }
    }

    /// <summary>
    /// The token gateway that holds its async lookup until the export's cancellation (the client's abort) comes: it signals
    /// the hold first, so that the test aborts only once the receiver waits on it.
    /// </summary>
    private sealed class HeldTokens : ITrafficTokensGateway
    {
        private readonly TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ITrafficTokensGateway inner = null!;

        /// <summary>Completes when an export waits on its token.</summary>
        public Task Entered => entered.Task;

        public HeldTokens Over(ITrafficTokensGateway tokens)
        {
            inner = tokens;
            return this;
        }

        public TeamSpaceId? TeamSpaceOf(TrafficToken token) => inner.TeamSpaceOf(token);

        public TrafficToken? TokenOf(TeamSpaceId teamSpaceId) => inner.TokenOf(teamSpaceId);

        public async ValueTask<TeamSpaceId?> TeamSpaceOfAsync(TrafficToken token, CancellationToken cancellationToken)
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return await inner.TeamSpaceOfAsync(token, cancellationToken);
        }

        public ValueTask<TrafficToken?> TokenOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            inner.TokenOfAsync(teamSpaceId, cancellationToken);
    }
}
