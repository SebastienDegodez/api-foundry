using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The candidate examples observed traffic gives each API of a team space, and the contract sources that did not answer
/// (<c>microcks</c>, <c>git</c>) (E2.3, §11 Innocuité).
/// </summary>
public sealed record TrafficCandidateList(ValueList<ApiTrafficCandidates> Apis, ValueList<string> Unreached);
