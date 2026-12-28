namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in Go (FR-410): « acme-payments » gives the package <c>acmepayments</c> and the class <c>AcmePaymentsClient</c>,
/// in <c>internal/generated/</c>, which the module of the project alone imports.
/// </summary>
internal sealed record GoClientNaming : PackageClientNaming
{
    public override string Root => "internal/generated";

    /// <summary>Go does not compile a package of such a name, or reads its folder otherwise; Kiota renames none.</summary>
    protected override string Reserved =>
        "break default func interface select case defer go map struct chan else goto package switch const fallthrough if range type " +
        "continue for import return var main internal vendor";

    /// <summary>The path of the package in its module, <c>internal/generated/acmepayments</c>.</summary>
    public override string NamespaceOf(string space) => Root + "/" + space;

    /// <summary>The path the code imports its own packages by: that of the module, then that of the package in it.</summary>
    public override string NamespaceIn(GoModule? module, string space) =>
        module is null ? throw new GoModuleMissingException() : module.Path + "/" + NamespaceOf(space);

    protected override string Joined(IReadOnlyList<string> words) => string.Concat(words);
}
