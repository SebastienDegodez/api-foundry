namespace Foundry.Infrastructure.Access;

/// <summary>The lines of the journal of the trusted pipelines in the folder the replicas share (EP-007): <c>.access/trusted-pipelines.jsonl</c>.</summary>
internal sealed class FilePipelineTrustLines(string directory) : FileJournalLines(directory, "trusted-pipelines"), IPipelineTrustLines;
