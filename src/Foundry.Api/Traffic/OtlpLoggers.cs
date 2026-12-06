namespace Foundry.Api.Traffic;

/// <summary>
/// The receiver's loggers, the host's, but for Kestrel's startup warning that HTTP/2 is not enabled on a cleartext
/// <c>Http1AndHttp2</c> endpoint (<c>Http2DisabledWithHttp1AndNoTls</c>): on the gRPC port it is wrong, HTTP/2 is served by
/// prior knowledge (<see cref="Http2PriorKnowledge"/>). Every other log passes.
/// </summary>
internal sealed class OtlpLoggers(ILoggerFactory loggers) : ILoggerFactory
{
    private const string Kestrel = "Microsoft.AspNetCore.Server.Kestrel";
    private const string Http2Disabled = "Http2DisabledWithHttp1AndNoTls";

    public ILogger CreateLogger(string categoryName)
    {
        var logger = loggers.CreateLogger(categoryName);
        return categoryName.StartsWith(Kestrel, StringComparison.Ordinal) ? new WithoutHttp2Disabled(logger) : logger;
    }

    public void AddProvider(ILoggerProvider provider) => loggers.AddProvider(provider);

    /// <summary>The host's loggers belong to the host, which disposes them.</summary>
    public void Dispose()
    {
    }

    private sealed class WithoutHttp2Disabled(ILogger logger) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => logger.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => logger.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!string.Equals(Http2Disabled, eventId.Name, StringComparison.Ordinal))
            {
                logger.Log(logLevel, eventId, state, exception, formatter);
            }
        }
    }
}
