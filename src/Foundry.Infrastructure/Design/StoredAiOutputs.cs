using System.Text;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The documents of the AI outputs as the databases keep them, the very JSON document the file mode writes
/// (<see cref="FileAiOutputs"/>), shared by the SQLite and PostgreSQL adapters so that every mode reads and bounds the same.
/// </summary>
internal static class StoredAiOutputs
{
    /// <summary>The next document, serialized; none, and told, when it is beyond the largest document kept.</summary>
    internal static string? Next(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, WrittenAiOutputs outputs, Action<string> skipped)
    {
        var next = JsonSerializer.Serialize(AiOutputsDocument.Of(provider, api, outputs), AiOutputsJson.Default.AiOutputsDocument);
        if (Encoding.UTF8.GetByteCount(next) <= FileAiOutputs.LargestDocument)
        {
            return next;
        }

        // Stryker disable once String : log text; outputs not kept are the tested contract
        skipped("Did not keep the AI outputs of " + teamSpaceId.Value + ": they are larger than " + FileAiOutputs.LargestDocument + " bytes");
        return null;
    }

    /// <summary>The outputs of a document; none, and told, when there is none, it cannot be read or was written for another provider, API or version.</summary>
    internal static WrittenAiOutputs Read(string? document, AiProvider provider, ApiIdentity api, Action<string> skipped)
    {
        if (document is null)
        {
            return WrittenAiOutputs.None();
        }

        try
        {
            var read = JsonSerializer.Deserialize(document, AiOutputsJson.Default.AiOutputsDocument);
            if (read is null || !read.IsFor(provider, api))
            {
                // Stryker disable once String : log text; no output is the tested contract
                skipped("Ignored AI outputs of the database written for another provider, API or version");
                return WrittenAiOutputs.None();
            }

            return read.Outputs();
        }
        catch (Exception unreadable) when (unreadable is JsonException or ArgumentException or FormatException or InvalidOperationException)
        {
            // Stryker disable once String : log text; no output is the tested contract
            skipped("Ignored unreadable AI outputs of the database: " + unreadable.GetType().Name);
            return WrittenAiOutputs.None();
        }
    }
}
