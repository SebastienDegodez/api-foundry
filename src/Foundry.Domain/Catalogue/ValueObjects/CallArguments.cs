using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a person types after the operation they call (FR-501): the values of its path, in order (<c>pay_31Fz9c</c>), then
/// its named fields (<c>--amount 2500</c>), each as text: the contract gives them their type.
/// </summary>
public sealed record CallArguments(ValueList<string> Values, ValueList<CallOption> Options)
{
    /// <summary>Every text given to this field, in the order typed.</summary>
    internal ValueList<string> TextsOf(string field) => [.. Options.Where(option => option.Name == field).Select(option => option.Value)];

    /// <summary>Whether a field under this one is given (<c>billing</c> for <c>--billing.city</c>).</summary>
    internal bool ReachUnder(string field) => Options.Any(option => option.Name.StartsWith(field + ".", StringComparison.Ordinal));
}

/// <summary>A named field a person types: <c>--currency EUR</c>.</summary>
public sealed record CallOption(string Name, string Value);
