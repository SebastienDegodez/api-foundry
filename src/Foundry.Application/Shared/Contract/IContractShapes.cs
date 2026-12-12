using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Port of the shape of a contract text (E1.14): its version and the facts its consumers rely on, read in the text
/// alone, without fetching any reference; and what it names, its API and its operations (FR-301). Refuses with
/// <see cref="ContractNotReadableException"/> a text that is not an OpenAPI 3.x document.
/// </summary>
public interface IContractShapes
{
    ContractShape Shape(string content);

    ContractNames Names(string content);
}
