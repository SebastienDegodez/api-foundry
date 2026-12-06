namespace Foundry.Domain.Design;

/// <summary>A parameter an operation declares: its name and where it goes.</summary>
public sealed record DeclaredParameter(string Name, ParameterPlace Place);
