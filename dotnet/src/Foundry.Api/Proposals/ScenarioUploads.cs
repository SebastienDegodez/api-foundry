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

        List<FeatureDocument> documents = [];
        foreach (var (upload, path) in named)
        {
            if (await ContentAsync(upload, cancellation) is { } content && !string.IsNullOrWhiteSpace(content))
            {
                documents.Add(new FeatureDocument(path, content));
            }
        }

        return documents;
    }

    private static string PathOf(IFormFile upload, IReadOnlyList<string> paths, int rank) =>
        new[] { rank < paths.Count ? paths[rank] : null, upload.FileName }.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path)) ?? "feature-" + (rank + 1);

    private static async Task<string?> ContentAsync(IFormFile upload, CancellationToken cancellation)
    {
        try
        {
            var content = await ContractUpload.TextAsync(upload, cancellation);
            return content.StartsWith(ByteOrderMark) ? content[1..] : content;
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }
}
