using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What an example answers and the kinds of origin of its values (<c>dictionary</c>), never a value (NFR-02).</summary>
public sealed record ExampleMaking(ExampleAnswer Answer, ValueList<string> Origins);
