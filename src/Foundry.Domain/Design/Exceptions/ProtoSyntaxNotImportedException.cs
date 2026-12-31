namespace Foundry.Domain.Design;

/// <summary>Refusal of a <c>.proto</c> file Microcks does not import: it looks for a line that starts with <c>syntax = "proto3";</c>, written so.</summary>
public sealed class ProtoSyntaxNotImportedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ProtoSyntaxNotImported";
}
