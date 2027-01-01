using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Read model: the API, the version in force of its contract, and the part of its text asked.</summary>
public sealed record ContractTextViewModel(ApiIdentity Api, ContractExcerpt Excerpt);
