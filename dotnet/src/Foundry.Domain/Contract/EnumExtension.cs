using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Values added at the end of a field's <c>enum</c> (E2.10, E1.15): the field the traffic departs at and the values it
/// gave, as JSON (<c>"SHIPPED"</c>).
/// </summary>
public sealed record EnumExtension : IContractEdit
{
    /// <summary>The reason given when an enumeration is extended by no value.</summary>
    public const string NeedsOneValue = "enumeration-extension-needs-a-value";

    public EnumExtension(DepartedField field, IEnumerable<string> values)
    {
        Field = field;
        Values = new ValueList<string>(values);
        _ = Values.Count > 0 ? 0 : throw new ArgumentException(NeedsOneValue, nameof(values));
    }

    public DepartedField Field { get; }

    public ValueList<string> Values { get; }
}
