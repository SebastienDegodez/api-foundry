using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The named examples of an operation's success response, in contract order.</summary>
public sealed record NamedExamples(ValueList<NamedExample> Examples);
