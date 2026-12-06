using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of zone 2 of the Administration screen (E4.5): every engine the instance enables, its connection and the
/// team spaces it serves (Java <c>AiProviders</c>).
/// </summary>
public sealed record AiProvidersViewModel(ValueList<EnabledEngine> Engines);
