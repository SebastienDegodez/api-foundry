using System.Globalization;
using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IGeneratorProofs"/>: the record the job « Kiota proof » of the CI of API Foundry writes after each
/// success on main (EP-004-S03 Q3) and keeps on the branch <c>memory</c> (<c>kiota-proof/proof.json</c>), which the build of
/// the image puts in <c>Resources/kiota/proof/</c> and the build embeds as <c>kiota/proof.json</c>:
/// <c>{"version": "…", "provedAt": "…", "contract": "order-api-1.3", "examples": 12}</c>. A build made without it (a
/// developer's machine, before the first proof) carries no proof; a record it cannot read is no proof either.
/// </summary>
internal sealed class PublishedKiotaProof(Func<Stream?> source) : IGeneratorProofs
{
    public const string Resource = "kiota/proof.json";

    public PublishedKiotaProof()
        : this(() => typeof(PublishedKiotaProof).Assembly.GetManifestResourceStream(Resource))
    {
    }

    public GeneratorProof? Last()
    {
        using var stream = source();
        return stream is null ? null : Read(stream);
    }

    private static GeneratorProof? Read(Stream stream)
    {
        try
        {
            using var record = JsonDocument.Parse(stream);
            var root = record.RootElement;
            return new GeneratorProof(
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
