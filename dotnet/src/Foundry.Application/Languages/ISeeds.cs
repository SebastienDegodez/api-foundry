using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>Port: the seed of a team space's generations, read from its configuration (E1.7).</summary>
public interface ISeeds
{
    Seed SeedOf(TeamSpaceId teamSpaceId);
}
