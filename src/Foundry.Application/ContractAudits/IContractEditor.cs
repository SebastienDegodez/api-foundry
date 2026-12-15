using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Gateway: « Apply these edits to this contract text, changing nothing else. » (E1.15) The text is never
/// re-serialised: a reference is replaced inside its value, a response is inserted as new lines; every other line, its
/// comments, <c>$ref</c> and <c>x-*</c> extensions, and its line endings stay byte for byte. An edit whose place is not
/// written in block YAML is refused, the others are applied. Refuses with
/// <see cref="ContractNotReadableException"/> a text no audit could read.
/// </summary>
public interface IContractEditor
{
    EditedContract Edit(string content, IReadOnlyList<IContractEdit> edits);
}
