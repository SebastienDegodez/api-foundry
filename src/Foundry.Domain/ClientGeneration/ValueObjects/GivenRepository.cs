using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>A repository given to Foundry, with who gave it and when, none for one given before Foundry kept it (EP-007).</summary>
public sealed record GivenRepository(RepositoryName Name, SdkGift? Gift);
