namespace Foundry.Application.Catalogue;

/// <summary>A public API and the date of the pass the public view was written from.</summary>
public sealed record PublicApiContextViewModel(PublicApiView Api, DateTimeOffset? VerifiedAt);
