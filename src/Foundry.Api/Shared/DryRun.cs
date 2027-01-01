namespace Foundry.Api.Shared;

/// <summary>
/// A change its caller may try first (<c>dryRun=true</c> in the address): Foundry checks it and tells what it would do, and
/// does nothing of it. Only the routes that say so can be tried.
/// </summary>
internal sealed record DryRun
{
    private const string Parameter = "dryRun";

    /// <summary>Whether this call is only a try; refused when it is there and says neither <c>true</c> nor <c>false</c>, so that no change is made for who meant to try.</summary>
    public static bool IsAsked(HttpContext context) =>
        context.GetEndpoint()!.Metadata.GetMetadata<DryRun>() is not null && context.Request.Query.TryGetValue(Parameter, out var said)
        && (bool.TryParse(said, out var asked) ? asked : throw new MalformedRequestException(Parameter));
}

internal static class DryRunRoutes
{
    /// <summary>This route can be tried.</summary>
    public static TBuilder CanBeTried<TBuilder>(this TBuilder route)
        where TBuilder : IEndpointConventionBuilder => route.WithMetadata(new DryRun());
}
