using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Traffic;

namespace Foundry.Api.Traffic;

/// <summary>
/// The HAR import of the caller's team space (E2.17; zone 3 of the Sources screen, <c>POST /api/traffic/har</c>): the file
/// posted as the request body, whatever its media type, read up to its bound, inflated within its bounds when it starts
/// with the gzip signature (as the OTLP receiver inflates), at most <c>concurrent-imports</c> at once, then
/// <see cref="ImportHarFileUseCase"/>. Every refusal answers its reason and a message in the person's language, never the
/// file's content, and never a 500 (§11 Innocuité, §11 Données).
/// </summary>
internal static class HarImportEndpoints
{
    private const int Mebibyte = 1 << 20;

    public static RouteGroupBuilder MapHarImport(this RouteGroupBuilder api)
    {
        api.MapPost("/traffic/har", async (HttpContext context, CallerTeamSpace caller, ImportHarFileUseCase import, HarUploadLimits limits, HarImports imports, IHostApplicationLifetime lifetime) =>
        {
            if (!imports.TryEnter())
            {
                throw new HarImportsBusyException();
            }

            try
            {
                var teamSpace = caller.Of(context);
                var file = await ReadAsync(context, limits.MaxFileSize + 1);
                if (file.Length == 0)
                {
                    throw new HarFileMissingException();
                }

                if (file.Length > limits.MaxFileSize)
                {
                    throw TooLarge(limits);
                }

                return HarImportView.Of(await import.ImportAsync(teamSpace, Content(file, limits), lifetime.ApplicationStopping));
            }
            finally
            {
                imports.Leave();
            }
        });
        return api;
    }

    /// <summary>The file, inflated when it starts with the gzip signature; unreadable when its gzip is broken.</summary>
    private static ReadOnlyMemory<byte> Content(byte[] file, HarUploadLimits limits)
    {
        try
        {
            return OtlpRequest.Payload(file, Gzip(file), limits.InflationLimit(file.Length))();
        }
        catch (PayloadTooLargeException)
        {
            throw TooLarge(limits);
        }
        catch (Exception broken) when (broken is IOException or InvalidDataException)
        {
            throw new HarNotReadableException(broken);
        }
    }

    private static HarTooLargeException TooLarge(HarUploadLimits limits) => new(limits.MaxFileSize / Mebibyte, limits.MaxInflatedSize / Mebibyte);

    private static bool Gzip(byte[] file) => file.Length > 1 && file[0] == 0x1f && file[1] == 0x8b;

    /// <summary>The body, at most this many bytes of it.</summary>
    private static async Task<byte[]> ReadAsync(HttpContext context, int most)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while (buffer.Length < most
            && (read = await context.Request.Body.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, most - buffer.Length)), context.RequestAborted)) > 0)
        {
            await buffer.WriteAsync(chunk.AsMemory(0, read), context.RequestAborted);
        }

        return buffer.ToArray();
    }
}

/// <summary>How many HAR imports run at once on this replica: at most <c>concurrent-imports</c>, the others refused.</summary>
internal sealed class HarImports(HarUploadLimits limits) : IDisposable
{
    private readonly SemaphoreSlim running = new(limits.ConcurrentImports, limits.ConcurrentImports);

    public bool TryEnter() => running.Wait(0);

    public void Leave() => running.Release();

    public void Dispose() => running.Dispose();
}

/// <summary>The report of one HAR import (E2.17): the exchanges added, the entries ignored, the exchanges without their response body.</summary>
internal sealed record HarImportView(int Exchanges, int Ignored, long Incomplete)
{
    public static HarImportView Of(HarImportReport report) => new(report.Exchanges, report.Ignored, report.Incomplete);
}

/// <summary>No file in the request: 400 <c>HarFileMissing</c>.</summary>
internal sealed class HarFileMissingException() : Exception(Reason)
{
    public const string Reason = "HarFileMissing";
}

/// <summary>More imports at once than the replica runs: 429 <c>HarImportsBusy</c>, retried after a second.</summary>
internal sealed class HarImportsBusyException() : Exception(Reason)
{
    public const string Reason = "HarImportsBusy";
}

/// <summary>A file, or its inflated content, past its bound: 413 <c>HarTooLarge</c>, naming both bounds in MiB.</summary>
internal sealed class HarTooLargeException(int fileMebibytes, int inflatedMebibytes) : Exception(Reason)
{
    public const string Reason = "HarTooLarge";

    public int FileMebibytes { get; } = fileMebibytes;

    public int InflatedMebibytes { get; } = inflatedMebibytes;
}

/// <summary>A gzip file that cannot be inflated: 400 <c>HarNotReadable</c>.</summary>
internal sealed class HarNotReadableException(Exception cause) : Exception(Reason, cause)
{
    public const string Reason = "HarNotReadable";
}
