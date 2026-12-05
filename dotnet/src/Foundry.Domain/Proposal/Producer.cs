using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

public sealed record Producer(string Technique, AlgorithmReference? Algorithm);
