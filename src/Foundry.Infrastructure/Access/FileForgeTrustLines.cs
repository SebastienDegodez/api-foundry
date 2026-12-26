namespace Foundry.Infrastructure.Access;

/// <summary>The lines of the journal of the trusted forges in the folder the replicas share (EP-007): <c>.access/trusted-forges.jsonl</c>.</summary>
internal sealed class FileForgeTrustLines(string directory) : FileJournalLines(directory, "trusted-forges"), IForgeTrustLines;
