namespace Foundry.Domain.Design;

/// <summary>A top-level field of the success body and the enumerated value it must hold.</summary>
public sealed record FieldCriterion(string Field, string Value)
{
    /// <summary><c>$response.body#/status == 'PAID'</c>.</summary>
    public string Condition() => "$response.body#/" + Field + " == '" + Value + "'";

    internal string Pointer() => "/" + Field;

    /// <summary>Whether the text answers the value: equal, or the same number.</summary>
    internal bool AnsweredBy(string? answered) => ScalarText.Same(Value, answered);
}
