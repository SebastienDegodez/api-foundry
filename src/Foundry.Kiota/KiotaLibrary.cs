using System.Globalization;
using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using global::Kiota.Builder;
using global::Kiota.Builder.Configuration;
using Microsoft.Extensions.Logging;

namespace Foundry.Kiota;

/// <summary>
/// The library of Kiota inside the command line: nothing to install, and always the version Foundry pins. It reads the
/// contract the person chose, on their machine, and reaches no network: a contract that leaves its file fails. The code
/// is the binary's, byte for byte, as long as the process runs without ICU (<c>InvariantGlobalization</c>): Kiota sorts in
/// the culture it runs in.
/// </summary>
public sealed class KiotaLibrary(TimeSpan timeout) : IClientGeneratorGateway
{
    private const int Failed = 1;

    public KiotaLibrary()
        : this(ClientGeneratorSettings.Timeout)
    {
    }

    public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) =>
        Task.FromResult<GeneratorVersion?>(GeneratorVersion.Of(typeof(KiotaBuilder).Assembly.GetName().Version!.ToString(3)));

    /// <summary>
    /// Kiota reads the interruption between two files, not while it builds its model of a large contract: it is no longer
    /// waited for once interrupted, and writes no file afterwards.
    /// </summary>
    public async Task<ClientGeneratorRun> RunAsync(ClientGeneratorSettings settings, string repository, CancellationToken cancellationToken)
    {
        var said = new Said();
        using var offline = new HttpClient(new Offline());
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(timeout);
        try
        {
            var kiota = new KiotaBuilder(said, ConfigurationOf(settings, repository), offline);
            await Task.Run(() => kiota.GenerateClientAsync(bounded.Token), bounded.Token).WaitAsync(bounded.Token).ConfigureAwait(false);
            return new ClientGeneratorRun(0, said.ToString());
        }
        catch (OperationCanceledException) when (bounded.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new ClientGenerationFailedException(ClientGenerationFailedException.NotEnded, said + "kiota did not end within " + timeout);
        }
        catch (Exception failed) when (!cancellationToken.IsCancellationRequested)
        {
            return new ClientGeneratorRun(Failed, said + failed.Message);
        }
    }

    private static GenerationConfiguration ConfigurationOf(ClientGeneratorSettings settings, string repository) => new()
    {
        Language = Enum.Parse<GenerationLanguage>(settings.Language, ignoreCase: true),
        OpenAPIFilePath = Path.GetFullPath(settings.Contract, repository),
        OutputPath = Path.GetFullPath(settings.Folder, repository),
        ClientClassName = settings.ClassName,
        ClientNamespaceName = settings.Namespace,
        CleanOutput = ClientGeneratorSettings.CleanOutput,
        ExcludeBackwardCompatible = ClientGeneratorSettings.ExcludeBackwardCompatible,
        IncludePatterns = [.. settings.IncludePaths],
        ExcludePatterns = [.. settings.ExcludePaths],
    };

    /// <summary>What Kiota says from a warning up, as its binary prints it.</summary>
    private sealed class Said : ILogger<KiotaBuilder>
    {
        private readonly StringBuilder lines = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                lock (lines)
                {
                    lines.Append(CultureInfo.InvariantCulture, $"{logLevel}: {formatter(state, exception)}").Append('\n');
                }
            }
        }

        public override string ToString()
        {
            lock (lines)
            {
                return lines.ToString();
            }
        }
    }

    /// <summary>No network, whatever the contract names.</summary>
    private sealed class Offline : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Kiota runs offline");
    }
}
