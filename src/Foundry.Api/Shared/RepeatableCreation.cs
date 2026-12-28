namespace Foundry.Api.Shared;

/// <summary>
/// A route that creates something, which takes an idempotency key: asked again with the same key, it answers what it first answered and
/// creates nothing. <paramref name="ShowsASecret"/>: its answer holds a secret given that once, never kept to be given again.
/// </summary>
internal sealed record RepeatableCreation(bool ShowsASecret)
{
    /// <summary>The header that carries the key.</summary>
    public const string Header = "Idempotency-Key";
}

internal static class RepeatableCreationRoutes
{
    /// <summary>This route takes an idempotency key.</summary>
    public static TBuilder TakesAnIdempotencyKey<TBuilder>(this TBuilder route, bool showsASecret = false)
        where TBuilder : IEndpointConventionBuilder => route.WithMetadata(new RepeatableCreation(showsASecret));
}
