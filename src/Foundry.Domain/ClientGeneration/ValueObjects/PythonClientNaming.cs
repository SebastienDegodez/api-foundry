namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in Python (FR-410): « acme-payments » gives the package <c>acme_payments</c> and the class
/// <c>AcmePaymentsClient</c>, in <c>src/generated/</c>.
/// </summary>
internal sealed record PythonClientNaming : PackageClientNaming
{
    public override string Root => "src/generated";

    protected override string Separator => "_";

    /// <summary>Kiota writes the code of such a package in a folder <c>_</c> of it.</summary>
    protected override IReadOnlySet<string> Reserved { get; } = new HashSet<string>
    {
        "and", "as", "assert", "async", "await", "break", "class", "continue", "def", "del", "dict", "elif", "else", "except", "false", "finally", "for", "from",
        "global", "if", "import", "in", "is", "lambda", "list", "none", "nonlocal", "not", "or", "pass", "property", "raise", "return", "true", "try", "while", "with", "yield",
    };

    /// <summary>
    /// The path of the package, <c>src.generated.acme_payments</c>: Kiota removes the namespace it is given wherever it finds it in
    /// that of a module, so that the package alone, <c>orders</c>, would misplace the code of <c>/orders</c> or of
    /// <c>/customers/{id}/orders</c>, and no call would find it. The code imports its own modules relatively: it is read from
    /// <c>src</c> as from <c>src/generated</c>.
    /// </summary>
    public override string NamespaceOf(string space) => Root.Replace('/', '.') + "." + space;
}
