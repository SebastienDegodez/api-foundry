using System.Text;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Api.Proposals;

/// <summary>
/// Uploaded <c>.feature</c> files as feature documents named by their repository path: the path sent at the same rank,
/// else the file name (a browser sends no directory), else <c>feature-&lt;rank&gt;</c>. At most 20 files
/// (<c>TooManyScenarioFiles</c>, 413), none over four times the longest file in bytes (<c>ScenarioFileTooLong</c>, 413). A
/// UTF-8 byte order mark is dropped; a blank file holds no scenario and an unreadable one (not UTF-8) is left out, never an
/// error of the whole request.
/// </summary>
internal static class ScenarioUploads
{
    private const long MostBytes = 4L * ScenarioFileBounds.LongestFile;
    private const char ByteOrderMark = '﻿';

    /// <summary>The repository paths a form sends with its feature files, field <c>featurePaths</c>, at the rank of each file.</summary>
    public static IReadOnlyList<string> Paths(IFormCollection form) => [.. form["featurePaths"].OfType<string>()];

    public static async Task<IReadOnlyList<FeatureDocument>> DocumentsAsync(IReadOnlyList<IFormFile> uploads, IReadOnlyList<string> paths, CancellationToken cancellation)
    {
        if (uploads.Count > ScenarioFileBounds.MostFiles)
        {
            throw new TooManyScenarioFilesException(ScenarioFileBounds.MostFiles);
        }

        var named = uploads.Select((upload, rank) => (Upload: upload, Path: PathOf(upload, paths, rank))).ToList();
        foreach (var (upload, path) in named.Where(file => file.Upload.Length > MostBytes))
        {
            throw new ScenarioFileTooLongException(path, ScenarioFileBounds.LongestFile);
        }

        return (await ReadAsync(uploads, paths, cancellation)).Documents;
    }

    /// <summary>
    /// The one feature document of a check (step 2 of Generate), named by <c>featurePath</c> else its file name: refused when
    /// missing (<c>ScenarioFileMissing</c>, 400), too large (<c>ScenarioFileTooLong</c>, 413), not UTF-8 text
    /// (<c>ScenarioFileNotText</c>, 422) or blank (<c>ScenarioFileWithoutScenario</c>, 422).
    /// </summary>
    public static async Task<FeatureDocument> DocumentAsync(IFormFile? upload, string? featurePath, CancellationToken cancellation)
    {
        if (upload is null)
        {
            throw new ScenarioFileMissingException();
        }

        var path = PathOf(upload, [featurePath], 0);
        if (upload.Length > MostBytes)
        {
            throw new ScenarioFileTooLongException(path, ScenarioFileBounds.LongestFile);
        }

        var read = await ReadAsync([upload], [path], cancellation);
        return read.Unread > 0 ? throw new ScenarioFileNotTextException(path)
            : read.Documents.Count > 0 ? read.Documents[0] : throw new ScenarioFileWithoutScenarioException(path);
    }

    /// <summary>
    /// The feature documents of uploads not bounded here (the workflows bound them in Test design), and how many files could
    /// not be read as UTF-8 text: those are left out and counted, never an error of the whole request. A blank file is left
    /// out uncounted.
    /// </summary>
    public static async Task<FeatureUploads> ReadAsync(IReadOnlyList<IFormFile> uploads, IReadOnlyList<string> paths, CancellationToken cancellation)
    {
        List<FeatureDocument> documents = [];
        var unread = 0;
        for (var rank = 0; rank < uploads.Count; rank++)
        {
            if (await ContentAsync(uploads[rank], cancellation) is not { } content)
            {
                unread++;
            }
            else if (!string.IsNullOrWhiteSpace(content))
            {
                documents.Add(new FeatureDocument(PathOf(uploads[rank], paths, rank), content));
            }
        }

        return new FeatureUploads(documents, unread);
    }

    private static string PathOf(IFormFile upload, IReadOnlyList<string?> paths, int rank) =>
        new[] { rank < paths.Count ? paths[rank] : null, upload.FileName }.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path)) ?? "feature-" + (rank + 1);

    private static async Task<string?> ContentAsync(IFormFile upload, CancellationToken cancellation)
    {
        try
        {
            var content = await ContractUpload.TextAsync(upload, cancellation);
            return content.StartsWith(ByteOrderMark) ? content[1..] : content;
        }
        catch (DecoderFallbackException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }
}

/// <summary>The feature documents read from uploads, and how many files could not be read.</summary>
internal sealed record FeatureUploads(IReadOnlyList<FeatureDocument> Documents, int Unread);

/// <summary>Refusal of a check that carries no feature file in its multipart field <c>feature</c>: a bad request.</summary>
internal sealed class ScenarioFileMissingException() : Exception(Reason)
{
    public const string Reason = "ScenarioFileMissing";
}

/// <summary>Refusal of a feature file that is not UTF-8 text, naming it in its parameters.</summary>
internal sealed class ScenarioFileNotTextException(string path) : Exception(Reason)
{
    public const string Reason = "ScenarioFileNotText";

    public string Path { get; } = path;
}
