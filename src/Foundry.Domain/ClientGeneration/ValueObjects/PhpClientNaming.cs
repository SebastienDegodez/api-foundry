namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client in PHP (FR-410): « acme-payments » gives the namespace <c>Generated\AcmePayments</c> and the class
/// <c>AcmePaymentsClient</c>, in <c>generated/</c>, which Composer loads as the folder of <c>Generated\</c>.
/// </summary>
internal sealed record PhpClientNaming : PackageClientNaming
{
    public override string Root => "generated";

    /// <summary>None: PHP takes any word inside a namespace, and so does Kiota.</summary>
    protected override string Reserved => string.Empty;

    public override string NamespaceOf(string space) => "Generated\\" + space;

    protected override string Joined(IReadOnlyList<string> words) => string.Concat(words.Select(Capitalised));
}
