namespace Foundry.Api.Shared;

/// <summary>
/// A change its caller may try first (<c>dryRun=true</c> in the address): Foundry checks it and tells what it would do, and
/// does nothing of it. Only the routes that say so can be tried.
/// </summary>
internal sealed record DryRun
{
    private const string Parameter = "dryRun";

    /// <summary>Whether this call is only a try; refused when it says neither <c>true</c> nor <c>false</c>.</summary>
    public static bool IsAsked(HttpContext context) =>
        context.GetEndpoint()!.Metadata.GetMetadata<DryRun>() is not null && MalformedRequestException.Flag(context.Request.Query[Parameter], Parameter);
}

internal static class DryRunRoutes
{
    /// <summary>This route can be tried.</summary>
    public static TBuilder CanBeTried<TBuilder>(this TBuilder route)
        where TBuilder : IEndpointConventionBuilder => route.WithMetadata(new DryRun());
}
