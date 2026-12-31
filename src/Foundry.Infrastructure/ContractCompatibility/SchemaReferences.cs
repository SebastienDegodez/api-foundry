using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// How a contract refers to its schemas: the reference a schema is, none for one written in place; the schema a reference
/// names, none when the contract does not hold it; and what its shape then says of it, if anything.
/// </summary>
internal sealed record SchemaReferences(Func<YamlNode, string?> Of, Func<string, YamlNode?> Target, Func<string, Facet?> Unresolved);
