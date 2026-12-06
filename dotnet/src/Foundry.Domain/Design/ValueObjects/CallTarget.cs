namespace Foundry.Domain.Design;

/// <summary>What an observed call names: its method and its concrete path (<c>GET /pastry/Millefeuille</c>) (E2.3).</summary>
public sealed record CallTarget(string Method, string Path);
