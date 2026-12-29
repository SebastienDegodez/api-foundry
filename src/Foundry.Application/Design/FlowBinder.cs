using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Binds the exchanges of a team space by its <see cref="CorrespondenceTable"/> (E2.4), each distinct service, host and
/// version once: the calls of one <c>service.name</c> may go to several contracts. Holds no port.
/// </summary>
internal sealed class FlowBinder(CorrespondenceTable table)
{
    private readonly Dictionary<(string? Service, string? Host, string? Version), FlowBinding?> bindings = [];

    /// <summary>The binding of the flow of that exchange, none when it is unmatched.</summary>
    internal FlowBinding? Of(ObservedExchange exchange)
    {
        var flow = (exchange.Service, exchange.Host, exchange.Version);
        if (!bindings.TryGetValue(flow, out var binding))
        {
            bindings[flow] = binding = table.Bind(FlowIdentity.Of(exchange.Service, exchange.Host, exchange.Version));
        }
        return binding;
    }
}
