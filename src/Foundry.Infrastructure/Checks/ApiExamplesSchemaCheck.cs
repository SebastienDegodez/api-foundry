using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The APIExamples files against the v1alpha1 JSON schema of Microcks, its root closed: a root property the schema does not
/// declare is unknown (PRD glossary, extra properties forbidden), as the schema closes its examples. The APIMetadata files
/// (<c>*.metadata.yaml</c>, #626) against Foundry's schema of the v1alpha1 fields Microcks reads.
/// </summary>
internal static class ApiExamplesSchemaCheck
{
    private const string AdditionalProperties = "additionalProperties";

    private static readonly string[] MetadataSuffixes = [".metadata.yaml", ".metadata.yml"];

    /// <summary>
    /// The APIExamples and APIMetadata files against their schemas; any other delivered file fails but an Arazzo file, read
    /// by its own check: what no check can read does not leave Foundry.
    /// </summary>
    internal static CheckResult Check(ProposedFiles delivered)
    {
        var unrecognised = delivered
            .Where(file => !ApiExamplesFile.IsApiExamples(file) && !IsApiMetadata(file) && !ArazzoSchemaCheck.IsArazzo(file))
            .Select(file => new CheckFinding(FindingReason.UnrecognisedFile, file.Path, string.Empty));
        return new CheckResult(
            DeliveryCheck.ApiExamplesValid,
            [.. ApiExamplesFile.Of(delivered).SelectMany(Findings), .. delivered.Where(IsApiMetadata).SelectMany(MetadataFindings), .. unrecognised]);
    }

    private static bool IsApiMetadata(ProposedFile file) => MetadataSuffixes.Any(suffix => file.Path.EndsWith(suffix, StringComparison.Ordinal));

    private static IEnumerable<CheckFinding> MetadataFindings(ProposedFile file)
    {
        var document = YamlDocument.Read(file.Content);
        if (document.Tree is null)
        {
            return [new CheckFinding(FindingReason.SchemaViolation, file.Path, "/ : " + (document.Unreadable ?? "not YAML"))];
        }

        return SchemaErrors.Explained(Schemas.ApiMetadata.Value, document.Tree)
            .Select(error => new CheckFinding(FindingReason.SchemaViolation, file.Path, error.InstanceLocation + " : " + error.Message));
    }

    private static IEnumerable<CheckFinding> Findings(ApiExamplesFile file)
    {
        if (file.Tree is null)
        {
            return [new CheckFinding(FindingReason.SchemaViolation, file.Path, "/ : " + (file.Unreadable ?? "not YAML"))];
        }

        var root = Schemas.ApiExamplesRootProperties.Value;
        var unknownRoot = file.Tree.Select(member => member.Key).Where(name => !root.Contains(name))
            .Select(name => new CheckFinding(FindingReason.UnknownProperty, file.Path, name));
        return [.. unknownRoot, .. SchemaFindings(file)];
    }

    private static IEnumerable<CheckFinding> SchemaFindings(ApiExamplesFile file)
    {
        var errors = SchemaErrors.Explained(Schemas.ApiExamples.Value, file.Tree);
        var unknown = errors.Where(IsUnknownProperty)
            .Select(error => new CheckFinding(FindingReason.UnknownProperty, file.Path, error.Property()));
        var violations = errors.Where(error => !IsUnknownProperty(error))
            .Select(error => new CheckFinding(FindingReason.SchemaViolation, file.Path, error.InstanceLocation + " : " + error.Message));
        return [.. unknown, .. violations];
    }

    private static bool IsUnknownProperty(SchemaError error) =>
        error.EvaluationPath.EndsWith("/" + AdditionalProperties, StringComparison.Ordinal) && error.Keyword.Length == 0;
}
