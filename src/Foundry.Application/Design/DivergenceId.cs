namespace Foundry.Application.Design;

/// <summary>
/// The identifier of a divergence of a team space: the reference it is listed under, one divergence as
/// <see cref="FieldDivergenceListViewModel"/> lists it (E2.9, E2.10): its API, its operation, its part, location, field and rule.
/// </summary>
public sealed record DivergenceId(
    string ApiName, string ApiVersion, string Operation, string Part, string Location, string Field, string Rule);
