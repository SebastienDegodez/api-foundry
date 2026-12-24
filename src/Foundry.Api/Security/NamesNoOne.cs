namespace Foundry.Api.Security;

/// <summary>
/// A route that answers anyone the same, whoever asks (the labels of the page): it needs no partner company to be known, so that
/// the page still says what is wrong while the companies cannot be read (FR-603).
/// </summary>
internal sealed class NamesNoOne
{
    private static readonly NamesNoOne Instance = new();

    private NamesNoOne()
    {
    }

    public static bool Is(HttpContext context) => context.GetEndpoint()?.Metadata.GetMetadata<NamesNoOne>() is not null;

    /// <summary>Lets this route answer anyone, signed in or not, the same way.</summary>
    public static RouteHandlerBuilder On(RouteHandlerBuilder route) => route.AllowAnonymous().WithMetadata(Instance);
}
