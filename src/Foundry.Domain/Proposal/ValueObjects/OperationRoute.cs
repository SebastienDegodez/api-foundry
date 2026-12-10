namespace Foundry.Domain.Proposal;

/// <summary>The method and the confirmed path pattern of an operation (<c>POST</c>, <c>/webhooks/settlements</c>, E2.12).</summary>
public sealed record OperationRoute(RouteMethod Method, RoutePath Path);
