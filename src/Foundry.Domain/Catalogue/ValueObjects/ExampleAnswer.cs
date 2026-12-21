using System.Globalization;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What an example answers (FR-104): the technique that produced it (<c>declared-error</c>) and the status of its response
/// when known (<c>422</c>). An example is an error when its status is 4xx or 5xx or, without status, when its technique
/// designs an error response (<c>declared-error</c>, <c>constraint-negative</c>); nominal otherwise. An example observed in
/// the traffic (<c>traffic</c>) comes from the calls of the teams.
/// </summary>
public sealed record ExampleAnswer(string Technique, string? Status)
{
    private const int FirstErrorStatus = 400;

    private const string ObservedTechnique = "traffic";

    /// <summary>Whether the traffic observed gave it: its values come from the calls of the teams (principle 7).</summary>
    public bool Observed() => Technique == ObservedTechnique;

    /// <summary>Whether the example is nominal or an error.</summary>
    public ExampleKind Kind()
    {
        if (int.TryParse(Status, NumberStyles.None, CultureInfo.InvariantCulture, out var status))
        {
            return status >= FirstErrorStatus ? ExampleKind.Error : ExampleKind.Nominal;
        }

        return Technique is "declared-error" or "constraint-negative" ? ExampleKind.Error : ExampleKind.Nominal;
    }
}
