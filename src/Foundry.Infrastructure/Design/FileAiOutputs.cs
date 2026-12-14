using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI outputs of each team space, kept on disk so that they survive a restart and every replica sharing the directory takes
/// them again (E1.7, PRD §11 Scalability): one JSON document per provider and API version in <c>&lt;directory&gt;/&lt;team
/// space&gt;/ai-outputs/&lt;SHA-256 of provider, API and version&gt;.json</c> (the hash makes the file name safe for any API name).
/// A change reads the current document again and writes the next one beside it, then moves it in place, all under the lock of the
/// team space's outputs (a <see cref="Lock"/> in this process, an exclusive <c>ai-outputs.dotnet.lock</c> file for the other
/// replicas): two generations never lose each other's outputs, a reader sees the former or the next document whole, and a crash
/// while writing keeps the former. A document that is a link, larger than <see cref="LargestDocument"/> bytes, not JSON, or written
/// for another provider, API or version counts as no output, reported to <c>skipped</c>: the AI is asked again and the next output
/// replaces it; so does a next document beyond that size (it is not kept, the AI is asked again). A folder or a file that cannot be
/// read or written, or a lock not obtained in time, is an <see cref="IOException"/> from <see cref="Update"/>, and no output from
/// <see cref="Written"/>. A team space reads only its own documents (§11 Isolation).
/// </summary>
public sealed class FileAiOutputs : IAiOutputsGateway
{
    /// <summary>The largest document read or written, in bytes: a larger file is not one this store wrote.</summary>
    internal const int LargestDocument = 16 * 1024 * 1024;

    private const string Outputs = "ai-outputs";
    // Named ai-outputs.dotnet.lock: a file lock of .NET (flock) does not exclude an fcntl one, so no other runtime's lock may share the
    // directory; and a lock file here always holds a byte, published by a move, which tells it from a named pipe.
    private const string LockName = "ai-outputs.dotnet.lock";

    private readonly string directory;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document counts as no output; a warning on the standard error by default.</param>
    public FileAiOutputs(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.skipped = skipped ?? (message => Console.Error.WriteLine("WARNING " + message));
    }

    public WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            return Read(FileOf(teamSpaceId, provider, api), provider, api);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            skipped($"Cannot read the AI outputs of {teamSpaceId.Value}: {unreadable.GetType().Name}");
            return WrittenAiOutputs.None();
        }
    }

    public async ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        try
        {
            return await ReadAsync(FileOf(teamSpaceId, provider, api), provider, api, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            skipped($"Cannot read the AI outputs of {teamSpaceId.Value}: {unreadable.GetType().Name}");
            return WrittenAiOutputs.None();
        }
    }

    public async ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(change);
        var file = FileOf(teamSpaceId, provider, api);
        var guard = Path.Combine(directory, teamSpaceId.Value, LockName);
        PrepareFolder(file);
        var gate = StoreFiles.InProcess(guard);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var exclusive = await HoldLockAsync(guard, cancellationToken).ConfigureAwait(false);
            var next = change(await ReadAsync(file, provider, api, cancellationToken).ConfigureAwait(false));
            var content = Serialized(provider, api, next);
            if (content.Length > LargestDocument)
            {
                skipped($"Did not keep the AI outputs {file}: they are larger than {LargestDocument} bytes");
                return;
            }

            RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, content, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(change);
        var file = FileOf(teamSpaceId, provider, api);
        var guard = Path.Combine(directory, teamSpaceId.Value, LockName);
        PrepareFolder(file);
        var gate = StoreFiles.InProcess(guard);
        gate.Wait();
        try
        {
            using var exclusive = HoldLock(guard);
            var next = change(Read(file, provider, api));
            var content = Serialized(provider, api, next);
            if (content.Length > LargestDocument)
            {
                skipped($"Did not keep the AI outputs {file}: they are larger than {LargestDocument} bytes");
                return;
            }

            RefuseLinks(file);
            StoreFiles.Replace(file, content);
        }
        finally
        {
            gate.Release();
        }
    }

    private static void PrepareFolder(string file)
    {
        RefuseLinks(file);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        RefuseLinks(file);
    }

    private static byte[] Serialized(AiProvider provider, ApiIdentity api, WrittenAiOutputs next) =>
        JsonSerializer.SerializeToUtf8Bytes(AiOutputsDocument.Of(provider, api, next), AiOutputsJson.Default.AiOutputsDocument);

    /// <summary>
    /// The exclusive lock the other replicas honour. The lock file is published whole, one byte long, by a move: nobody
    /// ever sees it empty, and an empty one (left by an older crash) or a named pipe planted in its place is told from it
    /// by its length and replaced by a move too, which never opens it (opening a pipe waits for a writer, holding the lock
    /// of this process for ever).
    /// </summary>
    private static FileStream HoldLock(string guard)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (!StoreFiles.IsRegularFile(guard))
            {
                Publish(guard, overwrite: File.Exists(guard));
            }

            try
            {
                return StoreFiles.Open(guard, FileMode.Open, FileAccess.Write, FileShare.None);
            }
            catch (FileNotFoundException)
            {
                // It vanished meanwhile: published again.
            }
        }

        // The last attempt lets the failure through.
        if (!StoreFiles.IsRegularFile(guard))
        {
            Publish(guard, overwrite: File.Exists(guard));
        }
        return StoreFiles.Open(guard, FileMode.Open, FileAccess.Write, FileShare.None);
    }

    /// <summary>The asynchronous form of <see cref="HoldLock"/>: the wait for another replica honours the token.</summary>
    private static async Task<FileStream> HoldLockAsync(string guard, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (!StoreFiles.IsRegularFile(guard))
            {
                Publish(guard, overwrite: File.Exists(guard));
            }

            try
            {
                return await StoreFiles.OpenAsync(guard, FileMode.Open, FileAccess.Write, FileShare.None, cancellationToken).ConfigureAwait(false);
            }
            catch (FileNotFoundException)
            {
                // It vanished meanwhile: published again.
            }
        }

        // The last attempt lets the failure through.
        if (!StoreFiles.IsRegularFile(guard))
        {
            Publish(guard, overwrite: File.Exists(guard));
        }
        return await StoreFiles.OpenAsync(guard, FileMode.Open, FileAccess.Write, FileShare.None, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>A lock file of one byte, written beside the guard and moved in place; kept as it is when another replica published it first.</summary>
    private static void Publish(string guard, bool overwrite)
    {
        var written = guard + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(written, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.WriteByte(0);
                stream.Flush(flushToDisk: true);
            }

            try
            {
                File.Move(written, guard, overwrite);
            }
            catch (IOException) when (File.Exists(guard))
            {
                // Another replica published it first.
            }
        }
        finally
        {
            File.Delete(written);
        }
    }

    private string FileOf(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) =>
        Path.Combine(directory, teamSpaceId.Value, Outputs, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            provider.Identifier + '\n' + api.Name.Value + '\n' + api.Version.Value))) + ".json");

    /// <summary>The document, its folder or its team folder is a link: reading or writing through it could leave the store.</summary>
    private static bool Linked(string file)
    {
        var outputs = Path.GetDirectoryName(file)!;
        return StoreFiles.IsLink(file) || StoreFiles.IsLink(outputs) || StoreFiles.IsLink(Path.GetDirectoryName(outputs)!);
    }

    private static void RefuseLinks(string file)
    {
        if (Linked(file))
        {
            throw new IOException("The AI outputs store refuses a link: " + file);
        }
    }

    /// <summary>Whether there is a document to read: a link, a missing file or one with no content counts as no output, reported when it is not simply missing.</summary>
    private bool Readable(string file)
    {
        if (Linked(file))
        {
            skipped($"Ignored the AI outputs {file}: a link");
            return false;
        }

        if (!File.Exists(file))
        {
            return false;
        }

        if (!StoreFiles.IsRegularFile(file))
        {
            skipped($"Ignored the AI outputs {file}: no regular file with content");
            return false;
        }

        return true;
    }

    private bool TooLarge(FileStream stream, string file)
    {
        if (stream.Length <= LargestDocument)
        {
            return false;
        }

        skipped($"Ignored the AI outputs {file}: larger than {LargestDocument} bytes");
        return true;
    }

    private WrittenAiOutputs Kept(AiOutputsDocument? document, string file, AiProvider provider, ApiIdentity api)
    {
        if (document is null || !document.IsFor(provider, api))
        {
            skipped($"Ignored the AI outputs {file}, written for another provider, API or version");
            return WrittenAiOutputs.None();
        }

        return document.Outputs();
    }

    private WrittenAiOutputs Unreadable(Exception unreadable, string file)
    {
        skipped($"Ignored the unreadable AI outputs {file}: {unreadable.GetType().Name}");
        return WrittenAiOutputs.None();
    }

    private static bool IsUnreadable(Exception unreadable) =>
        unreadable is JsonException or ArgumentException or FormatException or InvalidOperationException;

    private WrittenAiOutputs Read(string file, AiProvider provider, ApiIdentity api)
    {
        if (!Readable(file))
        {
            return WrittenAiOutputs.None();
        }

        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return TooLarge(stream, file)
                ? WrittenAiOutputs.None()
                : Kept(JsonSerializer.Deserialize(stream, AiOutputsJson.Default.AiOutputsDocument), file, provider, api);
        }
        catch (FileNotFoundException)
        {
            return WrittenAiOutputs.None();
        }
        catch (Exception unreadable) when (IsUnreadable(unreadable))
        {
            return Unreadable(unreadable, file);
        }
    }

    private async ValueTask<WrittenAiOutputs> ReadAsync(string file, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken)
    {
        if (!Readable(file))
        {
            return WrittenAiOutputs.None();
        }

        try
        {
            await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 4096, useAsync: true);
            return TooLarge(stream, file)
                ? WrittenAiOutputs.None()
                : Kept(await JsonSerializer.DeserializeAsync(stream, AiOutputsJson.Default.AiOutputsDocument, cancellationToken).ConfigureAwait(false), file, provider, api);
        }
        catch (FileNotFoundException)
        {
            return WrittenAiOutputs.None();
        }
        catch (Exception unreadable) when (IsUnreadable(unreadable))
        {
            return Unreadable(unreadable, file);
        }
    }
}

/// <summary>The AI outputs of one provider for one API version, as a file. Additions only.</summary>
internal sealed record AiOutputsDocument(string Provider, string Api, string Version, List<AiOutputsOperation> Operations)
{
    internal static AiOutputsDocument Of(AiProvider provider, ApiIdentity api, WrittenAiOutputs outputs) =>
        new(provider.Identifier, api.Name.Value, api.Version.Value, [.. outputs.Operations.Select(AiOutputsOperation.Of)]);

    internal bool IsFor(AiProvider asked, ApiIdentity named) =>
        asked.Identifier == Provider && named.Name.Value == Api && named.Version.Value == Version;

    /// <summary>The outputs; a null operation (a collection's elements are not checked by the deserializer) is an unreadable document.</summary>
    internal WrittenAiOutputs Outputs() =>
        Operations.Contains(null!) ? throw new FormatException("A null operation") : new(Operations.Select(operation => operation.Answered()));
}

/// <summary>What the AI answered about one operation, and the print of what it was asked.</summary>
internal sealed record AiOutputsOperation(string Operation, string Digest, List<AiOutputsAnswer> Answers)
{
    internal static AiOutputsOperation Of(AnsweredOperation answered) =>
        new(
            answered.Print.Operation.Value,
            answered.Print.Digest,
            [.. answered.Answers.Select(entry => new AiOutputsAnswer(entry.Key.Text, entry.Value.Json, entry.Value.Origin.Source)).OrderBy(answer => answer.Path, StringComparer.Ordinal)]);

    internal AnsweredOperation Answered() =>
        Answers.Contains(null!) ? throw new FormatException("A null answer") : new(
            new OperationPrint(new OperationKey(Operation), Digest),
            Answers.GroupBy(answer => answer.Path, StringComparer.Ordinal)
                .ToDictionary(group => new ValuePath(group.Key), group => group.Last().Answer()));
}

/// <summary>The AI's answer for one gap, and its origin.</summary>
internal sealed record AiOutputsAnswer(string Path, string Json, string Origin)
{
    internal GapAnswer Answer() => new(Json, new ValueOrigin(ValueRank.Ai, Origin));
}

/// <summary>The JSON of an outputs document, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(AiOutputsDocument))]
internal sealed partial class AiOutputsJson : JsonSerializerContext;
