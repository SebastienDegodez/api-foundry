using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The parameters of a step fed by the outputs of earlier steps.</summary>
public sealed record ChainedInputs(ValueList<ChainedInput> Inputs);
