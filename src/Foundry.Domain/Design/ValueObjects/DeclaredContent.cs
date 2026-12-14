namespace Foundry.Domain.Design;

/// <summary>The content a response declares: its media type and its body.</summary>
public sealed record DeclaredContent(MediaType MediaType, BodySpecification Body)
{
    /// <summary>Whether its body leaves an error to Problem Details (<see cref="BodySpecification.LeavesToProblemDetails"/>).</summary>
    internal bool LeavesToProblemDetails(ExampleValue problem) => Body.LeavesToProblemDetails(problem, MediaType == MediaType.ProblemJson);

    internal Payload NominalPayload(ExampleValues values, string status) => new(MediaType, Body.NominalValue(values, status));
}
