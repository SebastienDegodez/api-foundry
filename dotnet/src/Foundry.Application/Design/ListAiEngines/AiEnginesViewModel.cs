using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of zone 6 of the Context screen (E4.5): the engines the instance enables, and the one the team space chose
/// when the instance enables it (Java <c>AiEngines</c>).
/// </summary>
public sealed record AiEnginesViewModel(ValueList<EnabledEngine> Engines, AiProvider? Chosen);
