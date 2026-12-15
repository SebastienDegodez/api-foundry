using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>An APIExamples file as read: the API its metadata names, and the examples it names, in file order.</summary>
public sealed record NamedExamplesFile(ApiIdentity Api, ValueList<HeldExample> Examples);
