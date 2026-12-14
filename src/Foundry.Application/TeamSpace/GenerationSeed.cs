using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Published read model: the seed of a team space's generations.</summary>
public sealed record GenerationSeed(Seed Seed);
