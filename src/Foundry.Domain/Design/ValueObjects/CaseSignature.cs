namespace Foundry.Domain.Design;

/// <summary>
/// What makes a class of observed calls of one operation (E2.16): the shape of their response and the partition of each
/// field the contract declares.
/// </summary>
internal sealed record CaseSignature(ResponseShape Response, FieldPartitions Partitions);
