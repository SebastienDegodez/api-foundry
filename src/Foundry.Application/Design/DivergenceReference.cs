namespace Foundry.Application.Design;

/// <summary>
/// One divergence as <see cref="FieldDivergenceListViewModel"/> lists it (E2.9): its API, its operation, its part,
/// location and field, and its rule.
/// </summary>
public sealed record DivergenceReference(
    string ApiName, string ApiVersion, string Operation, string Part, string Location, string Field, string Rule);
