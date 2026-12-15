using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// An example as the APIExamples files of an API know it: its operation and its name. Two examples with the same are the
/// same mock for Microcks, whatever their content (E1.6, #624).
/// </summary>
public sealed record NamedExample(OperationKey Operation, string Name);
