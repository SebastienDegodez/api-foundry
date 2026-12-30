using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ChannelContexts;

/// <summary>Each label as its key, its parameters between parentheses; the announcement of a block is « T ».</summary>
internal sealed class WordingKeys : IOperationContextWording
{
    public string Label(Language language, string key, params string[] parameters) => key switch
    {
        "operation.context.contract" => "T",
        "ui.operations.number.group" => ",",
        "ui.operations.separator" => " · ",
        _ when parameters.Length == 0 => key,
        _ => key + "(" + string.Join("; ", parameters) + ")",
    };

    public string LabelOr(Language language, string key, string fallback) => key;

    public bool Has(Language language, string key) => true;
}
