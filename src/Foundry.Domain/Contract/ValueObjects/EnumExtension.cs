using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Values added at the end of a field's <c>enum</c> (E2.10, E1.15): the field the traffic departs at and the values it
/// gave, as JSON (<c>"SHIPPED"</c>). <see cref="TrafficCorrector"/> extends an enumeration only with the values a
/// departure names, at least one.
/// </summary>
public sealed record EnumExtension : IContractEdit
{
    public EnumExtension(DepartedField field, IEnumerable<string> values)
    {
        Field = field;
        Values = new ValueList<string>(values);
    }

    public DepartedField Field { get; }

    public ValueList<string> Values { get; }
}
