using System.Globalization;
using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IGeneratorProofs"/>: the record the job « Kiota proof » of the CI of API Foundry writes in each language
/// after each success on main (EP-004-S03 Q3) and keeps on the branch <c>memory</c> (<c>kiota-proof/python/proof.json</c>), which the
/// build of the image puts in <c>Resources/kiota/proof/</c> and the build embeds as <c>kiota/proof/python/proof.json</c>:
/// <c>{"language": "python", "version": "…", "provedAt": "…", "contract": "order-api-1.3", "examples": 12}</c>. A build made
/// without it (a developer's machine, before the first proof) carries no proof in that language; a record it cannot read, or
/// that says another language, is no proof either, and changes nothing for the others.
/// </summary>
internal sealed class PublishedKiotaProof(Func<ClientLanguage, Stream?> source) : IGeneratorProofs
{
    public PublishedKiotaProof()
        : this(language => typeof(PublishedKiotaProof).Assembly.GetManifestResourceStream("kiota/proof/" + language.Value + "/proof.json"))
    {
    }

    public GeneratorProof? LastOf(ClientLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        using var stream = source(language);
        return stream is null ? null : Read(stream, language);
    }

    private static GeneratorProof? Read(Stream stream, ClientLanguage language)
    {
        try
        {
            using var record = JsonDocument.Parse(stream);
            var root = record.RootElement;
            return root.GetProperty("language").GetString() != language.Value ? null : new GeneratorProof(
                GeneratorVersion.Of(root.GetProperty("version").GetString()!),
                new ProofRun(
                    DateTimeOffset.Parse(root.GetProperty("provedAt").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
                    new ReferenceContract(root.GetProperty("contract").GetString()!, root.GetProperty("examples").GetInt32())));
        }
        catch (Exception unreadable) when (unreadable is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException)
        {
            return null;
        }
    }
}
